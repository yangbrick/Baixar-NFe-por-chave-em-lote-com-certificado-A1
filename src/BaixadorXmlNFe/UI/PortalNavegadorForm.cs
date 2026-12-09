using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace BaixadorXmlNFe.UI;

/// <summary>
/// Navegador embutido (Edge WebView2) com o portal da NF-e, para consultar chave por chave.
/// O programa só abre a página e preenche o campo da chave; o captcha (ou login) é resolvido pelo usuário.
/// Apenas visualização: downloads são bloqueados.
/// </summary>
internal sealed class PortalNavegadorForm : Form
{
    private readonly string _url;
    private readonly IReadOnlyList<ItemConsulta> _fila;
    private readonly Action<ItemConsulta> _aoConsultar;
    private int _posicao;
    private bool _pronto;

    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private readonly Label _lblPosicao = new() { AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Padding = new Padding(0, 6, 10, 0) };
    private readonly TextBox _txtChave = new() { ReadOnly = true, Width = 340, Font = new Font("Consolas", 10F), Margin = new Padding(3, 5, 3, 3) };
    private readonly Button _btnAnterior = new() { Text = "◀ Anterior", AutoSize = true };
    private readonly Button _btnProxima = new() { Text = "Próxima chave ▶", AutoSize = true };
    private readonly Button _btnRecarregar = new() { Text = "Recarregar", AutoSize = true };
    private readonly Button _btnCopiar = new() { Text = "Copiar chave", AutoSize = true };
    private readonly Label _lblAjuda = new()
    {
        AutoSize = true,
        Padding = new Padding(8, 7, 0, 0),
        ForeColor = SystemColors.GrayText,
        Text = "Resolva o captcha (ou faça o login) e clique em Consultar no portal. Depois, \"Próxima chave\".",
    };
    private readonly ToolStripStatusLabel _lblStatus = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    public PortalNavegadorForm(string url, IReadOnlyList<ItemConsulta> fila, Action<ItemConsulta> aoConsultar)
    {
        _url = url;
        _fila = fila;
        _aoConsultar = aoConsultar;

        Text = "Consulta no portal da NF-e";
        Icon = IconeApp.Obter() ?? Icon;
        Font = new Font("Segoe UI", 9F);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1150, 850);
        MinimumSize = new Size(800, 600);

        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(6) };
        barra.Controls.AddRange(new Control[] { _lblPosicao, _txtChave, _btnCopiar, _btnAnterior, _btnProxima, _btnRecarregar, _lblAjuda });
        var status = new StatusStrip();
        status.Items.Add(_lblStatus);

        Controls.Add(_web);
        Controls.Add(barra);
        Controls.Add(status);

        _btnAnterior.Click += (_, _) => IrPara(_posicao - 1);
        _btnProxima.Click += (_, _) => Avancar();
        _btnRecarregar.Click += (_, _) => AbrirAtual();
        _btnCopiar.Click += (_, _) => CopiarChave();
        Load += async (_, _) => await IniciarAsync();
    }

    /// <summary>Indica se o WebView2 Runtime está instalado (vem com o Windows 10/11 atualizado).</summary>
    public static bool RuntimeDisponivel()
    {
        try
        {
            return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString());
        }
        catch (Exception)
        {
            return false;
        }
    }

    private async Task IniciarAsync()
    {
        try
        {
            var dados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BaixadorXmlNFe", "WebView2");
            var ambiente = await CoreWebView2Environment.CreateAsync(null, dados);
            await _web.EnsureCoreWebView2Async(ambiente);

            var core = _web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = true;
            core.Settings.AreDefaultContextMenusEnabled = true;

            // Somente visualização: nenhum arquivo é baixado.
            core.DownloadStarting += (_, e) =>
            {
                e.Cancel = true;
                e.Handled = true;
                DefinirStatus("Download bloqueado: esta janela é só para visualização.");
            };
            // Janelas novas (ex.: "imprimir") abrem nesta mesma janela.
            core.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                core.Navigate(e.Uri);
            };
            core.NavigationCompleted += async (_, e) =>
            {
                DefinirStatus(e.IsSuccess ? core.Source : $"Falha ao carregar a página ({e.WebErrorStatus}).");
                if (e.IsSuccess) await PreencherChaveAsync();
            };

            _pronto = true;
            IrPara(0);
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao iniciar o navegador embutido", ex);
            MessageBox.Show(this,
                "Não foi possível abrir o navegador embutido (Microsoft Edge WebView2).\n\n" + ex.Message +
                "\n\nInstale o \"Microsoft Edge WebView2 Runtime\" e tente de novo.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    private void IrPara(int posicao)
    {
        if (!_pronto || _fila.Count == 0) return;
        _posicao = Math.Clamp(posicao, 0, _fila.Count - 1);
        var item = _fila[_posicao];
        _lblPosicao.Text = _fila.Count > 1 ? $"Chave {_posicao + 1} de {_fila.Count}" : "Chave";
        _txtChave.Text = item.Chave;
        _btnAnterior.Enabled = _posicao > 0;
        _btnProxima.Visible = _fila.Count > 1;
        _btnProxima.Text = _posicao < _fila.Count - 1 ? "Próxima chave ▶" : "Concluir ✓";
        CopiarChave();
        AbrirAtual();
    }

    private void Avancar()
    {
        if (_fila.Count == 0) return;
        _aoConsultar(_fila[_posicao]);
        if (_posicao >= _fila.Count - 1)
        {
            Close();
            return;
        }
        IrPara(_posicao + 1);
    }

    private void AbrirAtual()
    {
        if (!_pronto) return;
        try
        {
            _web.CoreWebView2.Navigate(_url);
            DefinirStatus("Abrindo o portal...");
        }
        catch (ArgumentException ex)
        {
            DefinirStatus("URL do portal inválida: " + ex.Message);
        }
    }

    /// <summary>
    /// Preenche o campo da chave de acesso na página (apenas o campo de texto; nada é feito no captcha).
    /// </summary>
    private async Task PreencherChaveAsync()
    {
        if (_fila.Count == 0) return;
        var chave = _fila[_posicao].Chave;
        if (chave.Length != 44 || !chave.All(char.IsAsciiDigit)) return;

        var script = $$"""
            (function () {
              var campos = Array.from(document.querySelectorAll('input[type=text], input:not([type])'));
              var alvo = campos.find(function (c) {
                var n = ((c.id || '') + ' ' + (c.name || '')).toLowerCase();
                return n.indexOf('chave') >= 0;
              });
              if (!alvo) return 'nao-encontrado';
              alvo.value = '{{chave}}';
              alvo.dispatchEvent(new Event('input', { bubbles: true }));
              alvo.dispatchEvent(new Event('change', { bubbles: true }));
              return 'ok';
            })();
            """;
        try
        {
            var r = await _web.CoreWebView2.ExecuteScriptAsync(script);
            DefinirStatus(r.Contains("ok")
                ? "Chave preenchida. Resolva o captcha e clique em Consultar."
                : "Campo da chave não encontrado nesta página. A chave está copiada: cole com Ctrl+V.");
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao preencher a chave no portal", ex);
        }
    }

    private void CopiarChave()
    {
        try
        {
            if (_fila.Count > 0) Clipboard.SetText(_fila[_posicao].Chave);
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao copiar a chave", ex);
        }
    }

    private void DefinirStatus(string texto) => _lblStatus.Text = texto;
}

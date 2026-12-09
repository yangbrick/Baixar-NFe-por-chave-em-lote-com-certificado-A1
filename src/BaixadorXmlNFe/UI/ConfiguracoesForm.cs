using System.Security.Cryptography;
using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.UI;

/// <summary>Tela de Configurações.</summary>
internal sealed class ConfiguracoesForm : Form
{
    private readonly Configuracoes _original;

    // Pasta
    private readonly TextBox _txtPasta = new() { Dock = DockStyle.Fill };
    private readonly Button _btnPasta = new() { Text = "Procurar...", AutoSize = true };
    private readonly ComboBox _cmbSubpastas = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };

    // Certificado
    private readonly RadioButton _rbPfx = new() { Text = "Arquivo .pfx/.p12", AutoSize = true };
    private readonly RadioButton _rbInstalado = new() { Text = "Instalado no Windows", AutoSize = true };
    private readonly TextBox _txtPfx = new() { Dock = DockStyle.Fill };
    private readonly Button _btnPfx = new() { Text = "Procurar...", AutoSize = true };
    private readonly TextBox _txtSenha = new() { UseSystemPasswordChar = true, Width = 220 };
    private readonly CheckBox _chkLembrar = new() { Text = "Lembrar senha (criptografada para este usuário do Windows)", AutoSize = true };
    private readonly Button _btnTestar = new() { Text = "Testar certificado", AutoSize = true };
    private readonly Label _lblInfoPfx = new() { AutoSize = true, MaximumSize = new Size(700, 0) };
    private readonly ListView _lvCertificados = new()
    {
        View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, Height = 150, Dock = DockStyle.Fill,
    };
    private readonly Button _btnAtualizarLista = new() { Text = "Atualizar lista", AutoSize = true };
    private readonly Label _lblInfoInstalado = new() { AutoSize = true, MaximumSize = new Size(700, 0) };
    private readonly TableLayoutPanel _painelPfx = Tabela(3);
    private readonly TableLayoutPanel _painelInstalado = Tabela(1);

    // Consulta
    private readonly TextBox _txtCnpj = new() { Width = 160 };
    private readonly Label _lblCnpjInfo = new() { AutoSize = true, ForeColor = SystemColors.GrayText };
    private readonly TextBox _txtFiliais = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 70, Dock = DockStyle.Fill };
    private readonly CheckBox _chkTentarCada = new() { Text = "Se não houver CNPJ na linha, tentar cada CNPJ da lista até encontrar", AutoSize = true };
    private readonly ComboBox _cmbUf = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly ComboBox _cmbAmbiente = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly NumericUpDown _numIntervalo = new() { Minimum = 1, Maximum = 600, Width = 70 };
    private readonly TextBox _txtUrl = new() { Dock = DockStyle.Fill };

    private string? _cnpjCertificado;
    private string _thumbprintSelecionado;
    private bool _senhaAlterada;

    public ConfiguracoesForm(Configuracoes atual, string? senhaSessao)
    {
        _original = atual;
        _thumbprintSelecionado = atual.Thumbprint;

        Text = "Configurações";

        Icon = IconeApp.Obter() ?? Icon;
        Font = new Font("Segoe UI", 9F);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(860, 860);
        MinimumSize = new Size(760, 600);
        MinimizeBox = false;
        ShowInTaskbar = false;

        MontarLayout();
        Preencher(atual, senhaSessao);
        LigarEventos();
    }

    /// <summary>Configurações resultantes (válidas após DialogResult.OK).</summary>
    public Configuracoes Configuracoes { get; private set; } = new();

    /// <summary>Senha digitada, mantida só na memória durante a sessão.</summary>
    public string? SenhaSessao { get; private set; }

    // ------------------------------------------------------------------ layout

    private void MontarLayout()
    {
        // ----- Pasta de destino
        var gPasta = Grupo("Pasta de destino dos XML");
        var tPasta = Tabela(3);
        tPasta.Controls.Add(Rotulo("Pasta:"), 0, 0);
        tPasta.Controls.Add(_txtPasta, 1, 0);
        tPasta.Controls.Add(_btnPasta, 2, 0);
        tPasta.Controls.Add(Rotulo("Subpastas:"), 0, 1);
        tPasta.Controls.Add(_cmbSubpastas, 1, 1);
        gPasta.Controls.Add(tPasta);
        _cmbSubpastas.Items.AddRange(new object[] { "Nenhuma", "Por CNPJ do destinatário", "CNPJ\\AAAA-MM" });

        // ----- Certificado
        var gCert = Grupo("Certificado digital A1");
        var tCert = Tabela(1);
        var fluxoRadio = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        fluxoRadio.Controls.AddRange(new Control[] { _rbPfx, _rbInstalado });
        tCert.Controls.Add(fluxoRadio);

        var tPfx = _painelPfx;
        tPfx.Controls.Add(Rotulo("Arquivo:"), 0, 0);
        tPfx.Controls.Add(_txtPfx, 1, 0);
        tPfx.Controls.Add(_btnPfx, 2, 0);
        tPfx.Controls.Add(Rotulo("Senha:"), 0, 1);
        var fluxoSenha = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        fluxoSenha.Controls.AddRange(new Control[] { _txtSenha, _btnTestar });
        tPfx.Controls.Add(fluxoSenha, 1, 1);
        tPfx.Controls.Add(_chkLembrar, 1, 2);
        tPfx.Controls.Add(_lblInfoPfx, 1, 3);
        tCert.Controls.Add(_painelPfx);

        _lvCertificados.Columns.Add("Titular (CN)", 230);
        _lvCertificados.Columns.Add("CNPJ", 120);
        _lvCertificados.Columns.Add("Emissor", 200);
        _lvCertificados.Columns.Add("Validade", 90);
        _lvCertificados.Columns.Add("Repositório", 110);
        var tInst = _painelInstalado;
        tInst.Controls.Add(_lvCertificados);
        var fluxoInst = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        fluxoInst.Controls.AddRange(new Control[] { _btnAtualizarLista, _lblInfoInstalado });
        tInst.Controls.Add(fluxoInst);
        tCert.Controls.Add(_painelInstalado);
        gCert.Controls.Add(tCert);

        // ----- Consulta
        var gConsulta = Grupo("Consulta à SEFAZ");
        var tCons = Tabela(2);
        var fluxoCnpj = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        fluxoCnpj.Controls.AddRange(new Control[] { _txtCnpj, _lblCnpjInfo });
        tCons.Controls.Add(Rotulo("CNPJ do interessado:"), 0, 0);
        tCons.Controls.Add(fluxoCnpj, 1, 0);
        tCons.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(600, 0),
            ForeColor = SystemColors.GrayText,
            Text = "Preenchido com o CNPJ do certificado. Pode ser alterado para consultar notas de uma filial com o certificado da matriz (mesma raiz de 8 dígitos).",
        }, 1, 1);
        tCons.Controls.Add(Rotulo("CNPJs de filiais\n(um por linha):"), 0, 2);
        tCons.Controls.Add(_txtFiliais, 1, 2);
        tCons.Controls.Add(_chkTentarCada, 1, 3);
        tCons.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(600, 0),
            ForeColor = Color.DarkGoldenrod,
            Text = "Atenção: cada CNPJ tentado é uma consulta a mais à SEFAZ e aumenta o risco de bloqueio por consumo indevido (656).",
        }, 1, 4);
        tCons.Controls.Add(Rotulo("UF do autor:"), 0, 5);
        tCons.Controls.Add(_cmbUf, 1, 5);
        tCons.Controls.Add(Rotulo("Ambiente:"), 0, 6);
        tCons.Controls.Add(_cmbAmbiente, 1, 6);
        var fluxoIntervalo = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        fluxoIntervalo.Controls.AddRange(new Control[] { _numIntervalo, new Label { Text = "segundos (mínimo 1)", AutoSize = true, Padding = new Padding(0, 6, 0, 0) } });
        tCons.Controls.Add(Rotulo("Intervalo entre consultas:"), 0, 7);
        tCons.Controls.Add(fluxoIntervalo, 1, 7);
        tCons.Controls.Add(Rotulo("URL da consulta pública\n(modo sem certificado):"), 0, 8);
        tCons.Controls.Add(_txtUrl, 1, 8);
        gConsulta.Controls.Add(tCons);

        foreach (var uf in UnidadeFederativa.Todas) _cmbUf.Items.Add(uf);
        _cmbAmbiente.Items.AddRange(new object[] { "Produção", "Homologação" });

        // ----- Botões
        var ok = new Button { Text = "Salvar", AutoSize = true, Padding = new Padding(10, 2, 10, 2) };
        var cancelar = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel, Padding = new Padding(10, 2, 10, 2) };
        ok.Click += (_, _) => Salvar();
        AcceptButton = ok;
        CancelButton = cancelar;
        var botoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(8) };
        botoes.Controls.AddRange(new Control[] { cancelar, ok });

        var conteudo = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(8) };
        conteudo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        conteudo.Controls.Add(gPasta);
        conteudo.Controls.Add(gCert);
        conteudo.Controls.Add(gConsulta);

        var rolagem = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        rolagem.Controls.Add(conteudo);

        Controls.Add(rolagem);
        Controls.Add(botoes);
    }

    private static GroupBox Grupo(string titulo) => new()
    {
        Text = titulo,
        Dock = DockStyle.Fill,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(8),
        Margin = new Padding(0, 0, 0, 8),
    };

    private static TableLayoutPanel Tabela(int colunas)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = colunas };
        if (colunas == 1)
        {
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        }
        else
        {
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var i = 2; i < colunas; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }
        return t;
    }

    private static Label Rotulo(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Padding = new Padding(0, 4, 6, 0),
    };

    // ------------------------------------------------------------------ dados

    private void Preencher(Configuracoes c, string? senhaSessao)
    {
        _txtPasta.Text = c.PastaDestino;
        _cmbSubpastas.SelectedIndex = (int)c.Subpastas;
        _rbPfx.Checked = c.OrigemCertificado == OrigemCertificado.ArquivoPfx;
        _rbInstalado.Checked = c.OrigemCertificado == OrigemCertificado.RepositorioWindows;
        _txtPfx.Text = c.CaminhoPfx;
        _txtSenha.Text = senhaSessao ?? (c.LembrarSenha ? ConfigService.RecuperarSenha(c.SenhaPfxProtegida) : null) ?? "";
        _chkLembrar.Checked = c.LembrarSenha;
        _txtCnpj.Text = c.CnpjInteressado;
        _txtFiliais.Text = string.Join(Environment.NewLine, c.CnpjsFiliais);
        _chkTentarCada.Checked = c.TentarCadaCnpj;
        _cmbUf.SelectedItem = UnidadeFederativa.Todas.FirstOrDefault(u => u.Codigo == c.CodigoUfAutor)
                              ?? UnidadeFederativa.Todas.First(u => u.Codigo == 42);
        _cmbAmbiente.SelectedIndex = c.Ambiente == AmbienteSefaz.Homologacao ? 1 : 0;
        _numIntervalo.Value = Math.Clamp(c.IntervaloSegundos, 1, 600);
        _txtUrl.Text = c.UrlConsultaPortal;
        AtualizarOrigem();
        CarregarInstalados();
        AtualizarInfoCnpj();
    }

    private void LigarEventos()
    {
        _btnPasta.Click += (_, _) => ProcurarPasta();
        _btnPfx.Click += (_, _) => ProcurarPfx();
        _btnTestar.Click += (_, _) => TestarPfx();
        _btnAtualizarLista.Click += (_, _) => CarregarInstalados();
        _rbPfx.CheckedChanged += (_, _) => AtualizarOrigem();
        _rbInstalado.CheckedChanged += (_, _) => AtualizarOrigem();
        _txtSenha.TextChanged += (_, _) => _senhaAlterada = true;
        _txtCnpj.TextChanged += (_, _) => AtualizarInfoCnpj();
        _lvCertificados.ItemSelectionChanged += AoSelecionarCertificado;
        _chkTentarCada.CheckedChanged += (_, _) =>
        {
            if (_chkTentarCada.Checked)
            {
                MessageBox.Show(this,
                    "Com esta opção, cada chave sem CNPJ pode gerar várias consultas (uma por CNPJ da lista). " +
                    "Isso gasta mais consultas e aumenta o risco de bloqueio por consumo indevido (cStat 656).",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }

    private void AtualizarOrigem()
    {
        _painelPfx.Visible = _rbPfx.Checked;
        _painelInstalado.Visible = _rbInstalado.Checked;
    }

    private void ProcurarPasta()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Pasta de destino dos XML",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(_txtPasta.Text) ? _txtPasta.Text : "",
        };
        if (dlg.ShowDialog(this) == DialogResult.OK) _txtPasta.Text = dlg.SelectedPath;
    }

    private void ProcurarPfx()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Certificado A1",
            Filter = "Certificado A1 (*.pfx;*.p12)|*.pfx;*.p12|Todos os arquivos (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _txtPfx.Text = dlg.FileName;
        _lblInfoPfx.Text = "";
    }

    private void TestarPfx()
    {
        try
        {
            using var cert = CertificadoService.CarregarPfx(_txtPfx.Text.Trim(), _txtSenha.Text);
            var info = CertificadoService.ObterInfo(cert);
            _lblInfoPfx.ForeColor = info.Vencido || info.AindaNaoValido ? Color.Firebrick : Color.DarkGreen;
            _lblInfoPfx.Text =
                $"Titular: {info.Titular}\n" +
                $"CNPJ: {(info.Cnpj is null ? "não encontrado no certificado" : CnpjUtil.Formatar(info.Cnpj))}\n" +
                $"Emissor: {info.Emissor}\n" +
                $"Validade: {info.ValidoDe:dd/MM/yyyy} a {info.ValidoAte:dd/MM/yyyy}" +
                (info.Vencido ? "  (VENCIDO)" : info.AindaNaoValido ? "  (ainda não válido)" : "");
            DefinirCnpjCertificado(info.Cnpj);
        }
        catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
        {
            _lblInfoPfx.ForeColor = Color.Firebrick;
            _lblInfoPfx.Text = "Não foi possível abrir o certificado: " + ex.Message;
            LogService.Registrar("Teste de certificado .pfx falhou", ex);
        }
    }

    private void CarregarInstalados()
    {
        _lvCertificados.BeginUpdate();
        _lvCertificados.Items.Clear();
        try
        {
            foreach (var c in CertificadoService.ListarInstalados())
            {
                var item = new ListViewItem(new[]
                {
                    c.Titular,
                    c.Cnpj is null ? "" : CnpjUtil.Formatar(c.Cnpj),
                    c.Emissor,
                    c.ValidoAte.ToString("dd/MM/yyyy") + (c.Vencido ? " (vencido)" : ""),
                    c.LocalDescricao,
                })
                { Tag = c };
                if (!c.Utilizavel)
                {
                    item.ForeColor = Color.Firebrick;
                    item.BackColor = Color.FromArgb(255, 235, 235);
                }
                _lvCertificados.Items.Add(item);
                if (string.Equals(c.Thumbprint, _thumbprintSelecionado, StringComparison.OrdinalIgnoreCase) && c.Utilizavel)
                {
                    item.Selected = true;
                    DefinirCnpjCertificado(c.Cnpj, apenasSeVazio: true);
                }
            }
            _lblInfoInstalado.ForeColor = SystemColors.GrayText;
            _lblInfoInstalado.Text = _lvCertificados.Items.Count == 0
                ? "Nenhum certificado com chave privada encontrado."
                : "Certificados vencidos aparecem em vermelho e não podem ser selecionados.";
        }
        catch (Exception ex)
        {
            _lblInfoInstalado.ForeColor = Color.Firebrick;
            _lblInfoInstalado.Text = "Falha ao listar certificados: " + ex.Message;
            LogService.Registrar("Falha ao listar certificados", ex);
        }
        finally
        {
            _lvCertificados.EndUpdate();
        }
    }

    private void AoSelecionarCertificado(object? sender, ListViewItemSelectionChangedEventArgs e)
    {
        if (!e.IsSelected || e.Item?.Tag is not CertificadoInfo info) return;
        if (!info.Utilizavel)
        {
            e.Item.Selected = false;
            _lblInfoInstalado.ForeColor = Color.Firebrick;
            _lblInfoInstalado.Text = info.Vencido
                ? $"O certificado de {info.Titular} venceu em {info.ValidoAte:dd/MM/yyyy} e não pode ser selecionado."
                : "Este certificado ainda não é válido e não pode ser selecionado.";
            return;
        }
        _thumbprintSelecionado = info.Thumbprint;
        _lblInfoInstalado.ForeColor = Color.DarkGreen;
        _lblInfoInstalado.Text = $"Selecionado: {info.Titular} (válido até {info.ValidoAte:dd/MM/yyyy}).";
        DefinirCnpjCertificado(info.Cnpj);
    }

    /// <summary>Preenche o CNPJ do interessado com o do certificado, se estiver vazio ou igual ao certificado anterior.</summary>
    private void DefinirCnpjCertificado(string? cnpj, bool apenasSeVazio = false)
    {
        var atual = CnpjUtil.Normalizar(_txtCnpj.Text);
        var anterior = _cnpjCertificado;
        _cnpjCertificado = cnpj;
        if (cnpj is not null && (atual.Length == 0 || (!apenasSeVazio && atual == anterior)))
            _txtCnpj.Text = cnpj;
        AtualizarInfoCnpj();
    }

    private void AtualizarInfoCnpj()
    {
        var cnpj = CnpjUtil.Normalizar(_txtCnpj.Text);
        if (cnpj.Length == 0)
        {
            _lblCnpjInfo.Text = "";
            return;
        }
        if (cnpj.Length != 14 || !CnpjUtil.Valido(cnpj))
        {
            _lblCnpjInfo.ForeColor = Color.Firebrick;
            _lblCnpjInfo.Text = "CNPJ inválido";
            return;
        }
        if (_cnpjCertificado is { Length: 14 } c && !CnpjUtil.MesmaRaiz(c, cnpj))
        {
            _lblCnpjInfo.ForeColor = Color.Firebrick;
            _lblCnpjInfo.Text = $"Raiz diferente do certificado ({CnpjUtil.Raiz(c)})";
            return;
        }
        _lblCnpjInfo.ForeColor = SystemColors.GrayText;
        _lblCnpjInfo.Text = CnpjUtil.Formatar(cnpj) + (_cnpjCertificado == cnpj ? " (do certificado)" : "");
    }

    // ------------------------------------------------------------------ salvar

    private void Salvar()
    {
        var pasta = _txtPasta.Text.Trim();
        if (pasta.Length == 0)
        {
            Falha("Informe a pasta de destino dos XML.");
            return;
        }

        var cnpj = CnpjUtil.Normalizar(_txtCnpj.Text);
        if (cnpj.Length > 0 && !CnpjUtil.Valido(cnpj))
        {
            Falha("O CNPJ do interessado é inválido.");
            return;
        }

        var filiais = new List<string>();
        foreach (var linha in _txtFiliais.Lines)
        {
            var f = CnpjUtil.Normalizar(linha);
            if (f.Length == 0) continue;
            if (!CnpjUtil.Valido(f))
            {
                Falha($"CNPJ de filial inválido: {linha.Trim()}");
                return;
            }
            if (!filiais.Contains(f)) filiais.Add(f);
        }

        var referencia = _cnpjCertificado is { Length: 14 } ? _cnpjCertificado : cnpj;
        var avisos = new List<string>();
        if (_cnpjCertificado is { Length: 14 } cc && cnpj.Length == 14 && !CnpjUtil.MesmaRaiz(cc, cnpj))
            avisos.Add($"O CNPJ do interessado ({CnpjUtil.Formatar(cnpj)}) não tem a mesma raiz do certificado ({CnpjUtil.Formatar(cc)}).");
        if (referencia.Length == 14)
        {
            var outrasRaizes = filiais.Where(f => !CnpjUtil.MesmaRaiz(f, referencia)).ToList();
            if (outrasRaizes.Count > 0)
                avisos.Add("Filiais com raiz diferente: " + string.Join(", ", outrasRaizes.Select(CnpjUtil.Formatar)) + ".");
        }
        if (avisos.Count > 0)
        {
            var r = MessageBox.Show(this,
                string.Join("\n\n", avisos) +
                "\n\nA SEFAZ só permite consultar com o certificado da matriz notas de CNPJs com a mesma raiz (8 primeiros dígitos). Salvar mesmo assim?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
        }

        if (_rbInstalado.Checked && string.IsNullOrEmpty(_thumbprintSelecionado))
        {
            Falha("Selecione um certificado instalado no Windows (ou escolha a opção de arquivo .pfx).");
            return;
        }

        if (!Uri.TryCreate(_txtUrl.Text.Trim(), UriKind.Absolute, out var url) ||
            (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
        {
            Falha("A URL da consulta pública é inválida.");
            return;
        }

        var senha = _txtSenha.Text;
        string? senhaProtegida = null;
        if (_rbPfx.Checked && _chkLembrar.Checked && senha.Length > 0)
        {
            try
            {
                senhaProtegida = ConfigService.ProtegerSenha(senha);
            }
            catch (CryptographicException ex)
            {
                Falha("Não foi possível proteger a senha: " + ex.Message);
                return;
            }
        }
        else if (_chkLembrar.Checked && !_senhaAlterada)
        {
            senhaProtegida = _original.SenhaPfxProtegida;
        }

        Configuracoes = new Configuracoes
        {
            PastaDestino = pasta,
            Subpastas = (OrganizacaoSubpastas)Math.Max(0, _cmbSubpastas.SelectedIndex),
            OrigemCertificado = _rbInstalado.Checked ? OrigemCertificado.RepositorioWindows : OrigemCertificado.ArquivoPfx,
            CaminhoPfx = _txtPfx.Text.Trim(),
            LembrarSenha = _chkLembrar.Checked && senhaProtegida is not null,
            SenhaPfxProtegida = senhaProtegida,
            Thumbprint = _thumbprintSelecionado ?? "",
            CnpjInteressado = cnpj,
            CnpjsFiliais = filiais,
            TentarCadaCnpj = _chkTentarCada.Checked,
            CodigoUfAutor = (_cmbUf.SelectedItem as UnidadeFederativa)?.Codigo ?? 42,
            Ambiente = _cmbAmbiente.SelectedIndex == 1 ? AmbienteSefaz.Homologacao : AmbienteSefaz.Producao,
            IntervaloSegundos = (int)_numIntervalo.Value,
            UrlConsultaPortal = _txtUrl.Text.Trim(),
        };
        SenhaSessao = senha.Length > 0 ? senha : null;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Falha(string texto) => MessageBox.Show(this, texto, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
}

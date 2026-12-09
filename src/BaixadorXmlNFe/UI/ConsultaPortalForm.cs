namespace BaixadorXmlNFe.UI;

/// <summary>
/// Janela pequena, sempre visível, que conduz a consulta manual no portal chave por chave:
/// copia a chave, abre o portal no navegador e espera o usuário resolver o captcha e clicar em "Próxima".
/// O programa não interage com o captcha.
/// </summary>
internal sealed class ConsultaPortalForm : Form
{
    private readonly Label _lblPosicao = new() { AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
    private readonly TextBox _txtChave = new() { ReadOnly = true, Width = 360, Font = new Font("Consolas", 10F) };
    private readonly Label _lblInstrucao = new()
    {
        AutoSize = true,
        MaximumSize = new Size(380, 0),
        Text = "A chave já foi copiada e o portal foi aberto no navegador.\n" +
               "1) Cole a chave no portal (Ctrl+V).\n" +
               "2) Resolva o captcha (ou faça o login, se o portal pedir) e consulte.\n" +
               "3) Volte aqui e clique em \"Próxima chave\".",
    };
    private readonly Button _btnProxima = new() { Text = "Próxima chave ▶", AutoSize = true };
    private readonly Button _btnReabrir = new() { Text = "Abrir de novo", AutoSize = true };
    private readonly Button _btnEncerrar = new() { Text = "Encerrar", AutoSize = true };

    public ConsultaPortalForm()
    {
        Text = "Consulta no portal da NF-e";
        Icon = IconeApp.Obter() ?? Icon;
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);

        var botoes = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        botoes.Controls.AddRange(new Control[] { _btnProxima, _btnReabrir, _btnEncerrar });

        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
        layout.Controls.Add(_lblPosicao);
        layout.Controls.Add(_txtChave);
        layout.Controls.Add(_lblInstrucao);
        layout.Controls.Add(botoes);
        Controls.Add(layout);

        AcceptButton = _btnProxima;
        _btnProxima.Click += (_, _) => ProximaSolicitada?.Invoke(this, EventArgs.Empty);
        _btnReabrir.Click += (_, _) => ReabrirSolicitado?.Invoke(this, EventArgs.Empty);
        _btnEncerrar.Click += (_, _) => Close();
    }

    public event EventHandler? ProximaSolicitada;
    public event EventHandler? ReabrirSolicitado;

    public void Mostrar(int atual, int total, string chave)
    {
        _lblPosicao.Text = $"Chave {atual} de {total}";
        _txtChave.Text = chave;
        _btnProxima.Text = atual < total ? "Próxima chave ▶" : "Concluir ✓";
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        var area = Screen.FromControl(this).WorkingArea;
        Location = new Point(area.Right - Width - 20, area.Bottom - Height - 20);
    }
}

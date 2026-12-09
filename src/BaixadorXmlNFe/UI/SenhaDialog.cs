namespace BaixadorXmlNFe.UI;

/// <summary>Pede a senha do .pfx quando ela não foi lembrada.</summary>
internal sealed class SenhaDialog : Form
{
    private readonly TextBox _txtSenha = new() { UseSystemPasswordChar = true, Width = 300 };

    public SenhaDialog(string arquivo)
    {
        Text = "Senha do certificado";
        Icon = IconeApp.Obter() ?? Icon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);
        Font = new Font("Segoe UI", 9F);

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancelar;

        var botoes = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        botoes.Controls.AddRange(new Control[] { cancelar, ok });

        var layout = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill };
        layout.Controls.Add(new Label { Text = "Informe a senha do certificado:", AutoSize = true });
        layout.Controls.Add(new Label { Text = Path.GetFileName(arquivo), AutoSize = true, ForeColor = SystemColors.GrayText });
        layout.Controls.Add(_txtSenha);
        layout.Controls.Add(botoes);
        Controls.Add(layout);
    }

    public string Senha => _txtSenha.Text;
}

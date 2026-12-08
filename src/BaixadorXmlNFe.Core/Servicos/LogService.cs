using System.Text;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>
/// Log diário em %AppData%\BaixadorXmlNFe\logs\AAAA-MM-DD.log. Nunca registre senhas aqui.
/// </summary>
public static class LogService
{
    private static readonly object Trava = new();

    public static string PastaLogs { get; set; } = Path.Combine(ConfigService.PastaDadosPadrao, "logs");

    public static void Registrar(string mensagem)
    {
        try
        {
            lock (Trava)
            {
                Directory.CreateDirectory(PastaLogs);
                var arquivo = Path.Combine(PastaLogs, DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                File.AppendAllText(arquivo, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {mensagem}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch
        {
            // O log nunca pode derrubar o programa.
        }
    }

    public static void Registrar(string mensagem, Exception ex) =>
        Registrar($"{mensagem} | {ex.GetType().Name}: {ex.Message}");
}

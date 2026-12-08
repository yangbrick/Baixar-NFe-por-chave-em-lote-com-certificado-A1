using BaixadorXmlNFe.Core.Servicos;
using BaixadorXmlNFe.UI;

namespace BaixadorXmlNFe;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MostrarErroInesperado(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) LogService.Registrar("Erro não tratado", ex);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LogService.Registrar("Tarefa com erro não observado", e.Exception);
            e.SetObserved();
        };

        ApplicationConfiguration.Initialize();
        LogService.Registrar("Programa iniciado.");
        Application.Run(new MainForm());
        LogService.Registrar("Programa encerrado.");
    }

    private static void MostrarErroInesperado(Exception ex)
    {
        LogService.Registrar("Erro inesperado na interface", ex);
        MessageBox.Show(
            "Ocorreu um erro inesperado, mas o programa continua aberto.\n\n" + ex.Message +
            "\n\nDetalhes no log em " + LogService.PastaLogs,
            "Baixador de XML NF-e", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

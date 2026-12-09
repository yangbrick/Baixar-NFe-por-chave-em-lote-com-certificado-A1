using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos.Danfe;

/// <summary>
/// Decide qual PDF gerar para uma linha da grade e grava o arquivo:
/// XML completo → DANFE ({chave}-danfe.pdf ao lado do XML); resumo → espelho do resumo; só a chave → ficha da chave.
/// Vale para qualquer modo: se o XML já tiver sido baixado antes na pasta de destino, usa o XML.
/// </summary>
public sealed class VisualizacaoPdfService
{
    private readonly string _pastaXml;
    private readonly string _pastaTemporaria;

    public VisualizacaoPdfService(string pastaXml, string? pastaTemporaria = null)
    {
        _pastaXml = pastaXml;
        _pastaTemporaria = pastaTemporaria ?? Path.Combine(Path.GetTempPath(), "BaixadorXmlNFe", "pdf");
    }

    /// <summary>Gera o PDF e devolve o caminho. Lança <see cref="InvalidOperationException"/> se a chave for inválida.</summary>
    public string Gerar(ItemConsulta item)
    {
        var chave = item.Entrada.Validacao.Chave;
        if (!item.Entrada.Valida || chave is null)
            throw new InvalidOperationException("A chave desta linha é inválida; não há o que mostrar em PDF.");

        var procNFe = Localizar(item.Arquivo, chave.Chave, "-procNFe.xml");
        if (procNFe is not null)
        {
            var dados = NFeXmlReader.LerArquivo(procNFe);
            var destino = Path.Combine(Path.GetDirectoryName(procNFe)!, $"{chave.Chave}-danfe.pdf");
            try
            {
                DanfePdfService.Gerar(dados, destino);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // PDF aberto em outro programa ou pasta sem permissão: grava no temporário.
                destino = Path.Combine(_pastaTemporaria, $"{chave.Chave}-danfe-{DateTime.Now:HHmmss}.pdf");
                DanfePdfService.Gerar(dados, destino);
            }
            return destino;
        }

        var resumo = Localizar(item.Arquivo, chave.Chave, "-resumo.xml");
        if (resumo is not null)
            return GerarTemporario(NFeXmlReader.LerArquivo(resumo), $"{chave.Chave}-resumo");

        var observacao = item.Status is StatusConsulta.Pendente or StatusConsulta.Validada ? "" : item.Resultado;
        return GerarTemporario(NFeXmlReader.DaChave(chave, observacao), $"{chave.Chave}-chave");
    }

    /// <summary>Indica se já existe o XML (completo ou resumo) desta chave na pasta de destino.</summary>
    public bool TemXml(ItemConsulta item) =>
        Localizar(item.Arquivo, item.Chave, "-procNFe.xml") is not null ||
        Localizar(item.Arquivo, item.Chave, "-resumo.xml") is not null;

    private string GerarTemporario(DadosDanfe dados, string nome)
    {
        var destino = Path.Combine(_pastaTemporaria, nome + ".pdf");
        try
        {
            DanfePdfService.Gerar(dados, destino);
        }
        catch (IOException)
        {
            destino = Path.Combine(_pastaTemporaria, $"{nome}-{DateTime.Now:HHmmss}.pdf");
            DanfePdfService.Gerar(dados, destino);
        }
        return destino;
    }

    private string? Localizar(string arquivoDaLinha, string chave, string sufixo)
    {
        if (!string.IsNullOrEmpty(arquivoDaLinha) && arquivoDaLinha.EndsWith(sufixo, StringComparison.OrdinalIgnoreCase)
            && File.Exists(arquivoDaLinha))
            return arquivoDaLinha;

        if (!Directory.Exists(_pastaXml)) return null;
        try
        {
            var opcoes = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            return Directory.EnumerateFiles(_pastaXml, chave + sufixo, opcoes).FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

using System.Text;
using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class RelatorioCsvServiceTests
{
    [Fact]
    public void Exportar_PontoEVirgulaEUtf8ComBom()
    {
        var itens = EntradaChavesParser.Interpretar("52060433009911002506550120000007800267301615\n123")
            .Itens.Select(e => new ItemConsulta(e)).ToList();
        itens[0].Motivo = "Rejeição; com \"aspas\"";
        var arquivo = Path.GetTempFileName();
        try
        {
            RelatorioCsvService.Exportar(arquivo, itens);
            var bytes = File.ReadAllBytes(arquivo);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);

            var linhas = File.ReadAllLines(arquivo, Encoding.UTF8);
            Assert.Equal(3, linhas.Length);
            Assert.StartsWith("Chave;UF;CNPJ emitente;Modelo;Série;Número;Emissão (AAAA-MM);", linhas[0]);
            Assert.StartsWith("=\"52060433009911002506550120000007800267301615\";GO;=\"33009911002506\";55;12;780;2006-04;", linhas[1]);
            Assert.Contains("\"Rejeição; com \"\"aspas\"\"\"", linhas[1]);
            Assert.Contains("Chave inválida", linhas[2]);
        }
        finally
        {
            File.Delete(arquivo);
        }
    }
}

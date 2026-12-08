using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class EntradaChavesParserTests
{
    private const string A = "52060433009911002506550120000007800267301615";
    private const string B = "35080599999090910270550010000000015180051273";

    [Fact]
    public void Interpretar_ColunaDoExcel_RemoveVaziasEDuplicadas()
    {
        var texto = $"Chave de acesso\r\n{A}\r\n\r\n{B}\r\n {A} \r\n123\r\n";
        var r = EntradaChavesParser.Interpretar(texto);

        Assert.Equal(3, r.Total);
        Assert.Equal(2, r.Validas);
        Assert.Equal(1, r.Invalidas);
        Assert.Equal(1, r.DuplicadasRemovidas);
        Assert.Equal(new[] { A, B, "123" }, r.Itens.Select(i => i.Chave));
    }

    [Fact]
    public void Interpretar_DuasColunas_LeCnpjECompletaZeros()
    {
        var texto = $"{A}\t1234567000195\n{B}\t\n";
        var r = EntradaChavesParser.Interpretar(texto);

        Assert.Equal("01234567000195", r.Itens[0].CnpjDestinatario);
        Assert.Null(r.Itens[1].CnpjDestinatario);
    }

    [Fact]
    public void Interpretar_CnpjComTamanhoErrado_MarcaInvalida()
    {
        var r = EntradaChavesParser.Interpretar($"{A}\t12345\n");
        Assert.False(r.Itens[0].Valida);
        Assert.Contains("CNPJ", r.Itens[0].Validacao.Erro);
    }

    [Fact]
    public void Interpretar_CsvComPontoEVirgula()
    {
        var r = EntradaChavesParser.Interpretar($"chave;cnpj\n{A};12.345.678/0001-95\n");
        Assert.Single(r.Itens);
        Assert.Equal("12345678000195", r.Itens[0].CnpjDestinatario);
    }

    [Fact]
    public void Interpretar_ComExistentes_ContaDuplicadas()
    {
        var primeira = EntradaChavesParser.Interpretar(A);
        var segunda = EntradaChavesParser.Interpretar($"{A}\n{B}", primeira.Itens);

        Assert.Equal(2, segunda.Total);
        Assert.Equal(1, segunda.DuplicadasRemovidas);
    }
}

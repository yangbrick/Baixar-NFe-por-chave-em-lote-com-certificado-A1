using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class CnpjUtilTests
{
    [Theory]
    [InlineData("12.345.678/0001-95", true)]
    [InlineData("12345678000276", true)]
    [InlineData("12345678000194", false)]
    [InlineData("11111111111111", false)]
    [InlineData("123", false)]
    public void Valido(string cnpj, bool esperado) => Assert.Equal(esperado, CnpjUtil.Valido(cnpj));

    [Fact]
    public void MesmaRaiz()
    {
        Assert.True(CnpjUtil.MesmaRaiz("12345678000195", "12345678000276"));
        Assert.False(CnpjUtil.MesmaRaiz("12345678000195", "98765432000198"));
    }

    [Fact]
    public void Normalizar_CompletaZerosRemovidosPeloExcel() =>
        Assert.Equal("01234567000195", CnpjUtil.Normalizar("1234567000195"));
}

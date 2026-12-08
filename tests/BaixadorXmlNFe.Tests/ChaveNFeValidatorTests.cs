using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class ChaveNFeValidatorTests
{
    // Chaves de exemplo publicadas em manuais da NF-e (DV conferido).
    private const string ChaveGo = "52060433009911002506550120000007800267301615";
    private const string ChaveSp = "35080599999090910270550010000000015180051273";

    [Theory]
    [InlineData(ChaveGo, 5)]
    [InlineData(ChaveSp, 3)]
    public void CalcularDigitoVerificador_ChavesConhecidas(string chave, int dvEsperado)
    {
        Assert.Equal(dvEsperado, ChaveNFeValidator.CalcularDigitoVerificador(chave[..43]));
    }

    [Fact]
    public void CalcularDigitoVerificador_Resto0e1_ResultamEmZero()
    {
        // Procura prefixos que gerem resto 0 e resto 1 e confere a regra "10 ou 11 → 0".
        var encontrados = new HashSet<int>();
        var baseChave = "4224011234567800019955001000000001100000000"; // 43 dígitos
        for (var i = 0; i < 200 && encontrados.Count < 2; i++)
        {
            var prefixo = baseChave[..35] + i.ToString("00000000");
            var resto = Soma(prefixo) % 11;
            if (resto is 0 or 1)
            {
                Assert.Equal(0, ChaveNFeValidator.CalcularDigitoVerificador(prefixo));
                encontrados.Add(resto);
            }
        }
        Assert.Equal(2, encontrados.Count);

        static int Soma(string s)
        {
            int soma = 0, peso = 2;
            for (var i = s.Length - 1; i >= 0; i--)
            {
                soma += (s[i] - '0') * peso;
                peso = peso == 9 ? 2 : peso + 1;
            }
            return soma;
        }
    }

    [Theory]
    [InlineData(ChaveGo)]
    [InlineData(ChaveSp)]
    [InlineData("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615")]
    [InlineData("NFe52060433009911002506550120000007800267301615")]
    public void Validar_ChaveCorreta_EhValida(string texto)
    {
        var r = ChaveNFeValidator.Validar(texto);
        Assert.True(r.Valida, r.Erro);
        Assert.Null(r.Aviso);
        Assert.True(r.PodeConsultarDistribuicao);
    }

    [Fact]
    public void Validar_DvErrado_EhInvalida()
    {
        var r = ChaveNFeValidator.Validar(ChaveGo[..43] + "6");
        Assert.False(r.Valida);
        Assert.Contains("dígito verificador", r.Erro);
    }

    [Theory]
    [InlineData("", "vazia")]
    [InlineData("123", "3 dígitos")]
    [InlineData("520604330099110025065501200000078002673016151", "45 dígitos")]
    public void Validar_TamanhoErrado_EhInvalida(string texto, string trecho)
    {
        var r = ChaveNFeValidator.Validar(texto);
        Assert.False(r.Valida);
        Assert.Contains(trecho, r.Erro);
    }

    [Fact]
    public void Validar_UfInexistente_EhInvalida()
    {
        var chave = ComDv("99" + ChaveGo[2..43]);
        var r = ChaveNFeValidator.Validar(chave);
        Assert.False(r.Valida);
        Assert.Contains("UF", r.Erro);
    }

    [Fact]
    public void Validar_Nfce_ValidaComAviso()
    {
        var chave = ComDv(ChaveGo[..20] + "65" + ChaveGo[22..43]);
        var r = ChaveNFeValidator.Validar(chave);
        Assert.True(r.Valida);
        Assert.Contains("NFC-e", r.Aviso);
        Assert.False(r.PodeConsultarDistribuicao);
    }

    [Fact]
    public void Decompor_SeparaOsCampos()
    {
        var c = ChaveNFeValidator.Decompor(ChaveGo);
        Assert.Equal("52", c.CodigoUf);
        Assert.Equal("GO", c.UfSigla);
        Assert.Equal("0604", c.AnoMes);
        Assert.Equal("2006-04", c.EmissaoAnoMes);
        Assert.Equal("33009911002506", c.CnpjEmitente);
        Assert.Equal("55", c.Modelo);
        Assert.Equal("012", c.Serie);
        Assert.Equal("12", c.SerieSemZeros);
        Assert.Equal("000000780", c.Numero);
        Assert.Equal("780", c.NumeroSemZeros);
        Assert.Equal("0", c.TipoEmissao);
        Assert.Equal("26730161", c.CodigoNumerico);
        Assert.Equal("5", c.DigitoVerificador);
    }

    [Fact]
    public void SomenteDigitos_RemoveOResto()
    {
        Assert.Equal("123456", ChaveNFeValidator.SomenteDigitos(" 12.34-5\t6 \r"));
        Assert.Equal("", ChaveNFeValidator.SomenteDigitos(null));
    }

    internal static string ComDv(string chave43) => chave43 + ChaveNFeValidator.CalcularDigitoVerificador(chave43);
}

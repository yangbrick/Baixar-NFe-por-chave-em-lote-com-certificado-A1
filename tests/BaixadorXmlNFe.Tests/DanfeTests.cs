using System.Text;
using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;
using BaixadorXmlNFe.Core.Servicos.Danfe;

namespace BaixadorXmlNFe.Tests;

public sealed class DanfeTests : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "baixador-danfe-" + Guid.NewGuid().ToString("N"));

    public static readonly string Chave = ChaveNFeValidatorTests.ComDv("4224011234567800019955001000000780100000000");

    public void Dispose()
    {
        try { Directory.Delete(_pasta, true); } catch { }
    }

    /// <summary>nfeProc fictício, com <paramref name="itens"/> produtos.</summary>
    public static string ProcNFe(int itens = 3, string tpAmb = "1")
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.Append("<nfeProc versao=\"4.00\" xmlns=\"http://www.portalfiscal.inf.br/nfe\"><NFe><infNFe Id=\"NFe").Append(Chave).Append("\" versao=\"4.00\">");
        sb.Append("<ide><cUF>42</cUF><natOp>VENDA DE MERCADORIA ADQUIRIDA DE TERCEIROS</natOp><mod>55</mod><serie>1</serie><nNF>780</nNF>")
          .Append("<dhEmi>2024-01-15T10:30:00-03:00</dhEmi><dhSaiEnt>2024-01-15T11:00:00-03:00</dhSaiEnt><tpNF>1</tpNF><tpAmb>").Append(tpAmb).Append("</tpAmb></ide>");
        sb.Append("<emit><CNPJ>12345678000199</CNPJ><xNome>INDÚSTRIA E COMÉRCIO DE TESTE LTDA</xNome><xFant>TESTE</xFant>")
          .Append("<enderEmit><xLgr>RUA DAS FLORES</xLgr><nro>100</nro><xCpl>SALA 2</xCpl><xBairro>CENTRO</xBairro><xMun>FLORIANÓPOLIS</xMun><UF>SC</UF><CEP>88010000</CEP><fone>4833330000</fone></enderEmit>")
          .Append("<IE>123456789</IE><CRT>3</CRT></emit>");
        sb.Append("<dest><CNPJ>98765432000198</CNPJ><xNome>CLIENTE DESTINATÁRIO S.A.</xNome>")
          .Append("<enderDest><xLgr>AVENIDA BRASIL</xLgr><nro>2000</nro><xBairro>JARDIM</xBairro><xMun>JOINVILLE</xMun><UF>SC</UF><CEP>89201000</CEP></enderDest>")
          .Append("<IE>987654321</IE><email>compras@cliente.com.br</email></dest>");
        for (var i = 1; i <= itens; i++)
        {
            sb.Append($"<det nItem=\"{i}\"><prod><cProd>P{i:0000}</cProd><xProd>PRODUTO DE TESTE NÚMERO {i} COM UMA DESCRIÇÃO BEM LONGA PARA FORÇAR A QUEBRA DE LINHA NA COLUNA</xProd>")
              .Append("<NCM>84713012</NCM><CFOP>5102</CFOP><uCom>UN</uCom><qCom>2.5000</qCom><vUnCom>10.0000000000</vUnCom><vProd>25.00</vProd></prod>")
              .Append("<imposto><ICMS><ICMS00><orig>0</orig><CST>00</CST><modBC>3</modBC><vBC>25.00</vBC><pICMS>17.00</pICMS><vICMS>4.25</vICMS></ICMS00></ICMS>")
              .Append("<IPI><cEnq>999</cEnq><IPITrib><CST>50</CST><vBC>25.00</vBC><pIPI>5.00</pIPI><vIPI>1.25</vIPI></IPITrib></IPI></imposto></det>");
        }
        var vProd = 25m * itens;
        sb.Append($"<total><ICMSTot><vBC>{vProd:0.00}</vBC><vICMS>{4.25m * itens:0.00}</vICMS><vBCST>0.00</vBCST><vST>0.00</vST><vProd>{vProd:0.00}</vProd>")
          .Append($"<vFrete>10.00</vFrete><vSeg>0.00</vSeg><vDesc>0.00</vDesc><vIPI>{1.25m * itens:0.00}</vIPI><vOutro>0.00</vOutro><vNF>{vProd + 10 + 1.25m * itens:0.00}</vNF><vTotTrib>5.00</vTotTrib></ICMSTot></total>");
        sb.Append("<transp><modFrete>0</modFrete><transporta><CNPJ>11222333000181</CNPJ><xNome>TRANSPORTADORA RÁPIDA</xNome><xMun>ITAJAÍ</xMun><UF>SC</UF></transporta>")
          .Append("<vol><qVol>3</qVol><esp>CAIXA</esp><pesoL>12.500</pesoL><pesoB>13.000</pesoB></vol></transp>");
        sb.Append("<cobr><dup><nDup>001</nDup><dVenc>2024-02-15</dVenc><vDup>50.00</vDup></dup><dup><nDup>002</nDup><dVenc>2024-03-15</dVenc><vDup>50.00</vDup></dup></cobr>");
        sb.Append("<infAdic><infCpl>Pedido 4567; Documento emitido por ME ou EPP optante pelo Simples Nacional.</infCpl></infAdic>");
        sb.Append("</infNFe></NFe><protNFe versao=\"4.00\"><infProt><tpAmb>1</tpAmb><chNFe>").Append(Chave)
          .Append("</chNFe><dhRecbto>2024-01-15T10:31:05-03:00</dhRecbto><nProt>142240000123456</nProt><cStat>100</cStat><xMotivo>Autorizado o uso da NF-e</xMotivo></infProt></protNFe></nfeProc>");
        return sb.ToString();
    }

    public static string ResNFe() =>
        "<resNFe versao=\"1.01\" xmlns=\"http://www.portalfiscal.inf.br/nfe\"><chNFe>" + Chave + "</chNFe><CNPJ>12345678000199</CNPJ>" +
        "<xNome>INDÚSTRIA E COMÉRCIO DE TESTE LTDA</xNome><IE>123456789</IE><dhEmi>2024-01-15T10:30:00-03:00</dhEmi><tpNF>1</tpNF>" +
        "<vNF>113.75</vNF><digVal>abc=</digVal><dhRecbto>2024-01-15T10:31:05-03:00</dhRecbto><nProt>142240000123456</nProt><cSitNFe>1</cSitNFe></resNFe>";

    [Fact]
    public void Code128C_ChecksumEStartStop()
    {
        var l = Code128C.Codificar("1234");
        // Start C (211232) + 12 (112232) + 34 (131123) + check ((105 + 12 + 34*2) % 103 = 82 → 121241) + Stop (2331112)
        Assert.Equal("211232112232131123121241" + "2331112", string.Concat(l));
        Assert.Equal(11 * 4 + 13, l.Sum());
        Assert.Throws<ArgumentException>(() => Code128C.Codificar("123"));
    }

    [Fact]
    public void Leitor_ProcNFe_LeOsCampos()
    {
        var d = NFeXmlReader.Ler(ProcNFe());
        Assert.Equal(OrigemDanfe.XmlCompleto, d.Origem);
        Assert.Equal(Chave, d.Chave);
        Assert.Equal("780", d.Numero);
        Assert.Equal("15/01/2024", d.DataEmissao);
        Assert.Equal("142240000123456", d.Protocolo);
        Assert.Equal("15/01/2024 10:31:05", d.DataProtocolo);
        Assert.Equal("INDÚSTRIA E COMÉRCIO DE TESTE LTDA", d.Emitente.Nome);
        Assert.Equal("FLORIANÓPOLIS", d.Emitente.Endereco.Municipio);
        Assert.Equal("98765432000198", d.Destinatario.Documento);
        Assert.Equal(3, d.Itens.Count);
        Assert.Equal("000", d.Itens[0].Cst);
        Assert.Equal(2.5m, d.Itens[0].Quantidade);
        Assert.Equal(1.25m, d.Itens[0].ValorIpi);
        Assert.Equal(88.75m, d.Totais.ValorNota);
        Assert.Equal(2, d.Duplicatas.Count);
        Assert.Equal("0-Por conta do Remetente", d.Transporte.ModalidadeFrete);
    }

    [Fact]
    public void Leitor_ResNFe_LeOsCampos()
    {
        var d = NFeXmlReader.Ler(ResNFe());
        Assert.Equal(OrigemDanfe.Resumo, d.Origem);
        Assert.Equal("Autorizada", d.Situacao);
        Assert.Equal(113.75m, d.Totais.ValorNota);
        Assert.Equal("780", d.Numero);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(120)]
    public void Pdf_DoXmlCompleto_EhGerado(int itens)
    {
        var bytes = DanfePdfService.GerarBytes(NFeXmlReader.Ler(ProcNFe(itens)));
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
        var paginas = ContarPaginas(bytes);
        if (itens > 50) Assert.True(paginas > 1, $"esperava várias páginas, veio {paginas}");
        else Assert.Equal(1, paginas);
    }

    [Fact]
    public void Visualizacao_EscolheDanfeResumoOuChave()
    {
        Directory.CreateDirectory(Path.Combine(_pasta, "xml", "sub"));
        var svc = new VisualizacaoPdfService(Path.Combine(_pasta, "xml"), Path.Combine(_pasta, "tmp"));
        var item = new ItemConsulta(EntradaChavesParser.Interpretar(Chave).Itens[0]);

        var pdfChave = svc.Gerar(item);
        Assert.EndsWith("-chave.pdf", pdfChave);

        File.WriteAllText(Path.Combine(_pasta, "xml", "sub", $"{Chave}-resumo.xml"), ResNFe());
        Assert.EndsWith("-resumo.pdf", svc.Gerar(item));

        // Mesmo sem o caminho na linha (ex.: modo sem certificado), acha o XML já baixado na pasta.
        File.WriteAllText(Path.Combine(_pasta, "xml", "sub", $"{Chave}-procNFe.xml"), ProcNFe());
        var danfe = svc.Gerar(item);
        Assert.Equal(Path.Combine(_pasta, "xml", "sub", $"{Chave}-danfe.pdf"), danfe);
        Assert.True(new FileInfo(danfe).Length > 1000);
    }

    [Fact]
    public void Visualizacao_ChaveInvalida_Lanca()
    {
        var svc = new VisualizacaoPdfService(_pasta, _pasta);
        var item = new ItemConsulta(EntradaChavesParser.Interpretar("123").Itens[0]);
        Assert.Throws<InvalidOperationException>(() => svc.Gerar(item));
    }

    private static int ContarPaginas(byte[] pdf)
    {
        var texto = Encoding.Latin1.GetString(pdf);
        return System.Text.RegularExpressions.Regex.Matches(texto, @"/Type\s*/Page(?!s)").Count;
    }
}

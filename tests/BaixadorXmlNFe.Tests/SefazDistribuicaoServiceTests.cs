using System.Net;
using System.Xml.Linq;
using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class SefazDistribuicaoServiceTests
{
    private const string Chave = "52060433009911002506550120000007800267301615";
    private const string Cnpj = "12345678000195";

    internal static string RespostaSoap(string cStat, string xMotivo, params (string schema, string xml)[] docs)
    {
        var lote = docs.Length == 0 ? "" :
            "<loteDistDFeInt>" + string.Concat(docs.Select((d, i) =>
                $"<docZip NSU=\"{i + 1:000000000000000}\" schema=\"{d.schema}\">{DocZipDecoder.Compactar(d.xml)}</docZip>")) +
            "</loteDistDFeInt>";
        return
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<soap:Envelope xmlns:soap=\"http://www.w3.org/2003/05/soap-envelope\"><soap:Body>" +
            "<nfeDistDFeInteresseResponse xmlns=\"http://www.portalfiscal.inf.br/nfe/wsdl/NFeDistribuicaoDFe\">" +
            "<nfeDistDFeInteresseResult>" +
            "<retDistDFeInt versao=\"1.01\" xmlns=\"http://www.portalfiscal.inf.br/nfe\">" +
            $"<tpAmb>1</tpAmb><verAplic>1.7.6</verAplic><cStat>{cStat}</cStat><xMotivo>{xMotivo}</xMotivo>" +
            "<dhResp>2026-12-08T08:00:00-03:00</dhResp><ultNSU>000000000000000</ultNSU><maxNSU>000000000000000</maxNSU>" +
            lote +
            "</retDistDFeInt></nfeDistDFeInteresseResult></nfeDistDFeInteresseResponse></soap:Body></soap:Envelope>";
    }

    [Fact]
    public void MontarEnvelope_TemEstruturaEsperada()
    {
        var xml = SefazDistribuicaoService.MontarEnvelope(AmbienteSefaz.Producao, 42, Cnpj, Chave);
        var doc = XDocument.Parse(xml);
        XNamespace soap = "http://www.w3.org/2003/05/soap-envelope";
        XNamespace wsdl = "http://www.portalfiscal.inf.br/nfe/wsdl/NFeDistribuicaoDFe";
        XNamespace nfe = "http://www.portalfiscal.inf.br/nfe";

        var dist = doc.Root!.Element(soap + "Body")!.Element(wsdl + "nfeDistDFeInteresse")!
            .Element(wsdl + "nfeDadosMsg")!.Element(nfe + "distDFeInt")!;
        Assert.Equal("1.01", (string?)dist.Attribute("versao"));
        Assert.Equal("1", dist.Element(nfe + "tpAmb")!.Value);
        Assert.Equal("42", dist.Element(nfe + "cUFAutor")!.Value);
        Assert.Equal(Cnpj, dist.Element(nfe + "CNPJ")!.Value);
        Assert.Equal(Chave, dist.Element(nfe + "consChNFe")!.Element(nfe + "chNFe")!.Value);
        Assert.Contains("<soap12:Envelope", xml);
    }

    [Fact]
    public void MontarEnvelope_Homologacao_TpAmb2()
    {
        var xml = SefazDistribuicaoService.MontarEnvelope(AmbienteSefaz.Homologacao, 35, Cnpj, Chave);
        Assert.Contains("<tpAmb>2</tpAmb>", xml);
        Assert.Contains("<cUFAutor>35</cUFAutor>", xml);
    }

    [Fact]
    public void LerResposta_DescompactaDocumentos()
    {
        var soap = RespostaSoap("138", "Documento localizado",
            ("procNFe_v4.00.xsd", "<nfeProc>completo</nfeProc>"),
            ("procEventoNFe_v1.00.xsd", "<procEventoNFe>e1</procEventoNFe>"));

        var r = SefazDistribuicaoService.LerResposta(soap);

        Assert.True(r.DocumentoLocalizado);
        Assert.Equal("Documento localizado", r.XMotivo);
        Assert.Equal(2, r.Documentos.Count);
        Assert.Equal(TipoDocumentoDistribuido.ProcNFe, r.Documentos[0].Tipo);
        Assert.Equal("<nfeProc>completo</nfeProc>", r.Documentos[0].Xml);
        Assert.Equal(TipoDocumentoDistribuido.Evento, r.Documentos[1].Tipo);
    }

    [Theory]
    [InlineData("resNFe_v1.01.xsd", TipoDocumentoDistribuido.ResumoNFe)]
    [InlineData("procNFe_v4.00.xsd", TipoDocumentoDistribuido.ProcNFe)]
    [InlineData("resEvento_v1.01.xsd", TipoDocumentoDistribuido.Evento)]
    [InlineData("procEventoNFe_v1.00.xsd", TipoDocumentoDistribuido.Evento)]
    [InlineData("outro.xsd", TipoDocumentoDistribuido.Desconhecido)]
    public void TipoDocumento_PeloSchema(string schema, TipoDocumentoDistribuido tipo)
    {
        Assert.Equal(tipo, new DocumentoDistribuido("1", schema, "").Tipo);
    }

    [Fact]
    public void LerResposta_SemRet_LancaComFalhaSoap()
    {
        const string fault = "<soap:Envelope xmlns:soap=\"http://www.w3.org/2003/05/soap-envelope\"><soap:Body><soap:Fault>" +
                             "<soap:Reason><soap:Text xml:lang=\"pt\">Certificado nao informado</soap:Text></soap:Reason>" +
                             "</soap:Fault></soap:Body></soap:Envelope>";
        var ex = Assert.Throws<InvalidDataException>(() => SefazDistribuicaoService.LerResposta(fault));
        Assert.Contains("Certificado nao informado", ex.Message);
    }

    [Fact]
    public async Task ConsultarChaveAsync_EnviaCabecalhoSoap12EAction()
    {
        var handler = new HandlerFalso(RespostaSoap("137", "Nenhum documento localizado"));
        using var svc = new SefazDistribuicaoService(new HttpClient(handler), AmbienteSefaz.Producao, 42);

        var r = await svc.ConsultarChaveAsync(Chave, Cnpj, CancellationToken.None);

        Assert.True(r.NenhumDocumento);
        Assert.Equal("https://www1.nfe.fazenda.gov.br/NFeDistribuicaoDFe/NFeDistribuicaoDFe.asmx", handler.Url!.ToString());
        Assert.Equal("application/soap+xml", handler.ContentType!.MediaType);
        Assert.Equal("utf-8", handler.ContentType.CharSet);
        Assert.Contains(handler.ContentType.Parameters, p =>
            p.Name == "action" && p.Value == "\"http://www.portalfiscal.inf.br/nfe/wsdl/NFeDistribuicaoDFe/nfeDistDFeInteresse\"");
        Assert.Contains(Chave, handler.Corpo);
    }

    private sealed class HandlerFalso(string resposta) : HttpMessageHandler
    {
        public Uri? Url { get; private set; }
        public System.Net.Http.Headers.MediaTypeHeaderValue? ContentType { get; private set; }
        public string Corpo { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Url = request.RequestUri;
            ContentType = request.Content!.Headers.ContentType;
            Corpo = await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(resposta) };
        }
    }
}

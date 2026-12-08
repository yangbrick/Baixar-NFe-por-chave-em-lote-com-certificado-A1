using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Cliente do web service NFeDistribuicaoDFe (SOAP 1.2) do Ambiente Nacional.</summary>
public sealed class SefazDistribuicaoService : ISefazDistribuicaoService, IDisposable
{
    private static readonly XNamespace Soap12 = "http://www.w3.org/2003/05/soap-envelope";
    private static readonly XNamespace Wsdl = SefazEndpoints.NamespaceWsdlDistribuicao;
    private static readonly XNamespace Nfe = SefazEndpoints.NamespaceNFe;

    private readonly HttpClient _http;
    private readonly bool _disposeHttp;
    private readonly AmbienteSefaz _ambiente;
    private readonly int _codigoUfAutor;
    private readonly Uri _endpoint;

    public SefazDistribuicaoService(HttpClient http, AmbienteSefaz ambiente, int codigoUfAutor, bool disposeHttp = true)
    {
        _http = http;
        _disposeHttp = disposeHttp;
        _ambiente = ambiente;
        _codigoUfAutor = codigoUfAutor;
        _endpoint = SefazEndpoints.DistribuicaoDFe(ambiente);
    }

    public async Task<RespostaDistribuicao> ConsultarChaveAsync(string chave, string cnpjInteressado, CancellationToken cancellationToken)
    {
        var envelope = MontarEnvelope(_ambiente, _codigoUfAutor, cnpjInteressado, chave);

        using var conteudo = new StringContent(envelope, new UTF8Encoding(false));
        conteudo.Headers.ContentType = MediaTypeHeaderValue.Parse(
            $"application/soap+xml; charset=utf-8; action=\"{SefazEndpoints.ActionDistribuicao}\"");

        using var resposta = await _http.PostAsync(_endpoint, conteudo, cancellationToken).ConfigureAwait(false);
        var corpo = await resposta.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!resposta.IsSuccessStatusCode)
        {
            var falha = TentarLerFalhaSoap(corpo);
            throw new HttpRequestException(
                $"HTTP {(int)resposta.StatusCode} {resposta.ReasonPhrase}" + (falha is null ? "" : $": {falha}"),
                null, resposta.StatusCode);
        }

        return LerResposta(corpo);
    }

    /// <summary>Monta o envelope SOAP 1.2 com o distDFeInt (não assinado).</summary>
    public static string MontarEnvelope(AmbienteSefaz ambiente, int codigoUfAutor, string cnpjInteressado, string chave)
    {
        if (ChaveNFeValidator.SomenteDigitos(chave) is not { Length: 44 } ch || ch != chave)
            throw new ArgumentException("Chave deve ter 44 dígitos.", nameof(chave));
        if (ChaveNFeValidator.SomenteDigitos(cnpjInteressado) is not { Length: 14 } cnpj || cnpj != cnpjInteressado)
            throw new ArgumentException("CNPJ do interessado deve ter 14 dígitos.", nameof(cnpjInteressado));

        var doc = new XElement(Soap12 + "Envelope",
            new XAttribute(XNamespace.Xmlns + "soap12", Soap12),
            new XElement(Soap12 + "Body",
                new XElement(Wsdl + "nfeDistDFeInteresse",
                    new XAttribute("xmlns", Wsdl.NamespaceName),
                    new XElement(Wsdl + "nfeDadosMsg",
                        new XElement(Nfe + "distDFeInt",
                            new XAttribute("xmlns", Nfe.NamespaceName),
                            new XAttribute("versao", "1.01"),
                            new XElement(Nfe + "tpAmb", (int)ambiente),
                            new XElement(Nfe + "cUFAutor", codigoUfAutor.ToString("00")),
                            new XElement(Nfe + "CNPJ", cnpj),
                            new XElement(Nfe + "consChNFe",
                                new XElement(Nfe + "chNFe", ch)))))));

        return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" + doc.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>Lê o retDistDFeInt de uma resposta SOAP (ou do próprio retDistDFeInt).</summary>
    public static RespostaDistribuicao LerResposta(string xml)
    {
        XDocument doc;
        try
        {
            doc = XDocument.Parse(xml);
        }
        catch (System.Xml.XmlException ex)
        {
            throw new InvalidDataException("Resposta da SEFAZ não é um XML válido: " + ex.Message, ex);
        }

        var ret = doc.Descendants(Nfe + "retDistDFeInt").FirstOrDefault();
        if (ret is null)
        {
            var falha = LerFalhaSoap(doc);
            throw new InvalidDataException(falha is null
                ? "Resposta da SEFAZ sem retDistDFeInt."
                : "Falha SOAP: " + falha);
        }

        var documentos = new List<DocumentoDistribuido>();
        foreach (var docZip in ret.Elements(Nfe + "loteDistDFeInt").Elements(Nfe + "docZip"))
        {
            var nsu = (string?)docZip.Attribute("NSU") ?? "";
            var schema = (string?)docZip.Attribute("schema") ?? "";
            var conteudo = DocZipDecoder.Descompactar(docZip.Value);
            documentos.Add(new DocumentoDistribuido(nsu, schema, conteudo));
        }

        return new RespostaDistribuicao
        {
            CStat = ret.Element(Nfe + "cStat")?.Value.Trim() ?? "",
            XMotivo = ret.Element(Nfe + "xMotivo")?.Value.Trim() ?? "",
            DhResp = ret.Element(Nfe + "dhResp")?.Value,
            UltNsu = ret.Element(Nfe + "ultNSU")?.Value,
            MaxNsu = ret.Element(Nfe + "maxNSU")?.Value,
            Documentos = documentos,
        };
    }

    private static string? TentarLerFalhaSoap(string corpo)
    {
        try { return LerFalhaSoap(XDocument.Parse(corpo)); }
        catch { return null; }
    }

    private static string? LerFalhaSoap(XDocument doc)
    {
        var fault = doc.Descendants(Soap12 + "Fault").FirstOrDefault()
                    ?? doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
        if (fault is null) return null;
        var texto = fault.Descendants().FirstOrDefault(e => e.Name.LocalName is "Text" or "faultstring")?.Value;
        return string.IsNullOrWhiteSpace(texto) ? fault.Value.Trim() : texto.Trim();
    }

    public void Dispose()
    {
        if (_disposeHttp) _http.Dispose();
    }
}

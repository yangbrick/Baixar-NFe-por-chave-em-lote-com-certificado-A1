using System.Net;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>
/// Cria o HttpClient com autenticação TLS mútua (certificado do cliente) e TLS 1.2 ou superior.
/// Reutilizável pelos serviços de distribuição e, no futuro, de recepção de eventos.
/// </summary>
public static class SefazHttpClientFactory
{
    public static readonly TimeSpan TimeoutPadrao = TimeSpan.FromSeconds(60);

    public static HttpClient Criar(X509Certificate2 certificado, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        if (!certificado.HasPrivateKey)
            throw new InvalidOperationException("O certificado não tem chave privada.");

        var handler = new HttpClientHandler
        {
            ClientCertificateOptions = ClientCertificateOption.Manual,
            SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            UseProxy = true,
            Proxy = WebRequest.DefaultWebProxy,
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        };
        handler.ClientCertificates.Add(certificado);

        return new HttpClient(handler, disposeHandler: true)
        {
            Timeout = timeout ?? TimeoutPadrao,
        };
    }
}

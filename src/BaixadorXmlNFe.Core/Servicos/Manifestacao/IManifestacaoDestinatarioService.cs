using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos.Manifestacao;

/// <summary>
/// PREPARAÇÃO PARA VERSÃO FUTURA (não implementado).
/// Manifestação do destinatário via NFeRecepcaoEvento4 do Ambiente Nacional
/// (<see cref="SefazEndpoints.RecepcaoEventoAN"/>), para transformar os resumos (resNFe) em XML completo.
/// Fluxo previsto:
///  1. Montar envio de evento (envEvento 1.00) com tpEvento 210210 (Ciência da Operação), cOrgao 91.
///  2. Assinar o infEvento (XMLDSig, RSA-SHA1, C14N) com o mesmo certificado A1 (CertificadoService).
///  3. Enviar com o HttpClient de <see cref="SefazHttpClientFactory"/> (SOAP 1.2, TLS mútuo).
///  4. Após cStat 135/136, consultar novamente a chave no NFeDistribuicaoDFe para obter o procNFe.
/// </summary>
public interface IManifestacaoDestinatarioService
{
    Task<ResultadoManifestacao> ManifestarAsync(string chave, string cnpjDestinatario,
        TipoManifestacao tipo, CancellationToken cancellationToken);
}

public enum TipoManifestacao
{
    CienciaOperacao = 210210,
    ConfirmacaoOperacao = 210200,
    DesconhecimentoOperacao = 210220,
    OperacaoNaoRealizada = 210240,
}

public sealed record ResultadoManifestacao(string CStat, string XMotivo, string? XmlProtocolo);

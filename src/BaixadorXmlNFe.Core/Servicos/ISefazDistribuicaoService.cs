using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

public interface ISefazDistribuicaoService
{
    /// <summary>Consulta uma chave (consChNFe) em nome do CNPJ interessado.</summary>
    Task<RespostaDistribuicao> ConsultarChaveAsync(string chave, string cnpjInteressado, CancellationToken cancellationToken);
}

using System.Security.Cryptography.X509Certificates;

namespace BaixadorXmlNFe.Core.Modelos;

/// <summary>Dados de exibição de um certificado digital.</summary>
public sealed record CertificadoInfo(
    string Titular,
    string? Cnpj,
    string Emissor,
    DateTime ValidoDe,
    DateTime ValidoAte,
    string Thumbprint,
    StoreLocation? Local,
    bool TemChavePrivada)
{
    public bool Vencido => DateTime.Now > ValidoAte;
    public bool AindaNaoValido => DateTime.Now < ValidoDe;
    public bool Utilizavel => !Vencido && !AindaNaoValido && TemChavePrivada;

    public string LocalDescricao => Local switch
    {
        StoreLocation.CurrentUser => "Usuário atual",
        StoreLocation.LocalMachine => "Computador local",
        _ => "Arquivo",
    };
}

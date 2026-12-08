using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Endereços dos web services do Ambiente Nacional.</summary>
public static class SefazEndpoints
{
    public const string NamespaceNFe = "http://www.portalfiscal.inf.br/nfe";

    public const string NamespaceWsdlDistribuicao = "http://www.portalfiscal.inf.br/nfe/wsdl/NFeDistribuicaoDFe";
    public const string ActionDistribuicao = NamespaceWsdlDistribuicao + "/nfeDistDFeInteresse";

    public static Uri DistribuicaoDFe(AmbienteSefaz ambiente) => ambiente == AmbienteSefaz.Homologacao
        ? new Uri("https://hom1.nfe.fazenda.gov.br/NFeDistribuicaoDFe/NFeDistribuicaoDFe.asmx")
        : new Uri("https://www1.nfe.fazenda.gov.br/NFeDistribuicaoDFe/NFeDistribuicaoDFe.asmx");

    // Preparação para a manifestação do destinatário (fora do escopo desta versão):
    public const string NamespaceWsdlRecepcaoEvento = "http://www.portalfiscal.inf.br/nfe/wsdl/NFeRecepcaoEvento4";
    public const string ActionRecepcaoEvento = NamespaceWsdlRecepcaoEvento + "/nfeRecepcaoEvento";

    public static Uri RecepcaoEventoAN(AmbienteSefaz ambiente) => ambiente == AmbienteSefaz.Homologacao
        ? new Uri("https://hom1.nfe.fazenda.gov.br/NFeRecepcaoEvento4/NFeRecepcaoEvento4.asmx")
        : new Uri("https://www.nfe.fazenda.gov.br/NFeRecepcaoEvento4/NFeRecepcaoEvento4.asmx");
}

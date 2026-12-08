namespace BaixadorXmlNFe.Core.Modelos;

/// <summary>Documento devolvido em loteDistDFeInt/docZip, já descompactado.</summary>
public sealed record DocumentoDistribuido(string Nsu, string Schema, string Xml)
{
    public TipoDocumentoDistribuido Tipo => Schema switch
    {
        _ when Schema.StartsWith("procNFe", StringComparison.OrdinalIgnoreCase) => TipoDocumentoDistribuido.ProcNFe,
        _ when Schema.StartsWith("resNFe", StringComparison.OrdinalIgnoreCase) => TipoDocumentoDistribuido.ResumoNFe,
        _ when Schema.StartsWith("procEventoNFe", StringComparison.OrdinalIgnoreCase) => TipoDocumentoDistribuido.Evento,
        _ when Schema.StartsWith("resEvento", StringComparison.OrdinalIgnoreCase) => TipoDocumentoDistribuido.Evento,
        _ => TipoDocumentoDistribuido.Desconhecido,
    };
}

public enum TipoDocumentoDistribuido
{
    Desconhecido,
    ProcNFe,
    ResumoNFe,
    Evento,
}

/// <summary>Conteúdo de retDistDFeInt.</summary>
public sealed class RespostaDistribuicao
{
    public string CStat { get; init; } = "";
    public string XMotivo { get; init; } = "";
    public string? DhResp { get; init; }
    public string? UltNsu { get; init; }
    public string? MaxNsu { get; init; }
    public List<DocumentoDistribuido> Documentos { get; init; } = new();

    public bool DocumentoLocalizado => CStat == CodigosSefaz.DocumentoLocalizado;
    public bool NenhumDocumento => CStat == CodigosSefaz.NenhumDocumento;
    public bool ConsumoIndevido => CStat == CodigosSefaz.ConsumoIndevido;
}

public static class CodigosSefaz
{
    public const string DocumentoLocalizado = "138";
    public const string NenhumDocumento = "137";
    public const string ConsumoIndevido = "656";
}

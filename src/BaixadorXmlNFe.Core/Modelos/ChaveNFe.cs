namespace BaixadorXmlNFe.Core.Modelos;

/// <summary>
/// Chave de acesso de 44 dígitos decomposta nos seus campos:
/// cUF(2) AAMM(4) CNPJ/CPF emitente(14) modelo(2) série(3) número(9) tpEmis(1) código numérico(8) DV(1).
/// </summary>
public sealed record ChaveNFe(
    string Chave,
    string CodigoUf,
    string AnoMes,
    string CnpjEmitente,
    string Modelo,
    string Serie,
    string Numero,
    string TipoEmissao,
    string CodigoNumerico,
    string DigitoVerificador)
{
    /// <summary>Sigla da UF (ex.: "SC"), ou o código se desconhecido.</summary>
    public string UfSigla => UnidadeFederativa.SiglaPorCodigo(CodigoUf) ?? CodigoUf;

    /// <summary>Emissão no formato AAAA-MM (o ano na chave tem 2 dígitos; assume-se 20AA).</summary>
    public string EmissaoAnoMes => $"20{AnoMes[..2]}-{AnoMes[2..]}";

    /// <summary>Série sem zeros à esquerda.</summary>
    public string SerieSemZeros => Serie.TrimStart('0') is { Length: > 0 } s ? s : "0";

    /// <summary>Número sem zeros à esquerda.</summary>
    public string NumeroSemZeros => Numero.TrimStart('0') is { Length: > 0 } n ? n : "0";

    public bool EhNFe => Modelo == "55";
    public bool EhNFCe => Modelo == "65";
}

/// <summary>Resultado da validação de uma chave.</summary>
public sealed record ResultadoValidacaoChave(
    string ChaveDigitada,
    bool Valida,
    ChaveNFe? Chave,
    string? Erro,
    string? Aviso)
{
    /// <summary>A chave é válida e pode ser consultada na Distribuição DF-e (modelo 55).</summary>
    public bool PodeConsultarDistribuicao => Valida && Chave is { EhNFe: true };
}

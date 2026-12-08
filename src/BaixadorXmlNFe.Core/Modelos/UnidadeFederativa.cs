namespace BaixadorXmlNFe.Core.Modelos;

/// <summary>UF com o código IBGE.</summary>
public sealed record UnidadeFederativa(int Codigo, string Sigla, string Nome)
{
    public static IReadOnlyList<UnidadeFederativa> Todas { get; } = new[]
    {
        new UnidadeFederativa(11, "RO", "Rondônia"),
        new UnidadeFederativa(12, "AC", "Acre"),
        new UnidadeFederativa(13, "AM", "Amazonas"),
        new UnidadeFederativa(14, "RR", "Roraima"),
        new UnidadeFederativa(15, "PA", "Pará"),
        new UnidadeFederativa(16, "AP", "Amapá"),
        new UnidadeFederativa(17, "TO", "Tocantins"),
        new UnidadeFederativa(21, "MA", "Maranhão"),
        new UnidadeFederativa(22, "PI", "Piauí"),
        new UnidadeFederativa(23, "CE", "Ceará"),
        new UnidadeFederativa(24, "RN", "Rio Grande do Norte"),
        new UnidadeFederativa(25, "PB", "Paraíba"),
        new UnidadeFederativa(26, "PE", "Pernambuco"),
        new UnidadeFederativa(27, "AL", "Alagoas"),
        new UnidadeFederativa(28, "SE", "Sergipe"),
        new UnidadeFederativa(29, "BA", "Bahia"),
        new UnidadeFederativa(31, "MG", "Minas Gerais"),
        new UnidadeFederativa(32, "ES", "Espírito Santo"),
        new UnidadeFederativa(33, "RJ", "Rio de Janeiro"),
        new UnidadeFederativa(35, "SP", "São Paulo"),
        new UnidadeFederativa(41, "PR", "Paraná"),
        new UnidadeFederativa(42, "SC", "Santa Catarina"),
        new UnidadeFederativa(43, "RS", "Rio Grande do Sul"),
        new UnidadeFederativa(50, "MS", "Mato Grosso do Sul"),
        new UnidadeFederativa(51, "MT", "Mato Grosso"),
        new UnidadeFederativa(52, "GO", "Goiás"),
        new UnidadeFederativa(53, "DF", "Distrito Federal"),
    };

    public static string? SiglaPorCodigo(string codigo) =>
        int.TryParse(codigo, out var c) ? Todas.FirstOrDefault(u => u.Codigo == c)?.Sigla : null;

    public static bool CodigoValido(int codigo) => Todas.Any(u => u.Codigo == codigo);

    public string Descricao => $"{Codigo} - {Sigla} ({Nome})";

    public override string ToString() => Descricao;
}

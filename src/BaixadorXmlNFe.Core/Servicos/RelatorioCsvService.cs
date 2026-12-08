using System.Text;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Exporta a grade de resultados em CSV (separador ";", UTF-8 com BOM) para abrir no Excel.</summary>
public static class RelatorioCsvService
{
    public static readonly string[] Cabecalho =
    {
        "Chave", "UF", "CNPJ emitente", "Modelo", "Série", "Número", "Emissão (AAAA-MM)",
        "CNPJ consultado", "cStat", "Motivo", "Resultado", "Arquivo",
    };

    public static string GerarConteudo(IEnumerable<ItemConsulta> itens)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', Cabecalho.Select(Escapar)));
        foreach (var i in itens)
        {
            sb.AppendLine(string.Join(';', new[]
            {
                // Chave e CNPJs como texto, para o Excel não converter em notação científica nem cortar zeros.
                ComoTexto(i.Chave), i.Uf, ComoTexto(i.CnpjEmitente), i.Modelo, i.Serie, i.Numero, i.Emissao,
                ComoTexto(i.CnpjConsultado), i.CStat, Escapar(i.Motivo), Escapar(i.Resultado), Escapar(i.Arquivo),
            }));
        }
        return sb.ToString();
    }

    public static void Exportar(string caminho, IEnumerable<ItemConsulta> itens) =>
        File.WriteAllText(caminho, GerarConteudo(itens), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    private static string ComoTexto(string valor) =>
        string.IsNullOrEmpty(valor) ? "" : $"=\"{valor}\"";

    internal static string Escapar(string? valor)
    {
        if (string.IsNullOrEmpty(valor)) return "";
        var v = valor.Replace("\r", " ").Replace("\n", " ");
        return v.IndexOfAny(new[] { ';', '"' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}

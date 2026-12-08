using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>
/// Interpreta o texto colado do Excel (uma chave por linha; opcionalmente uma segunda coluna,
/// separada por TAB, com o CNPJ do destinatário) ou importado de .txt/.csv.
/// </summary>
public static class EntradaChavesParser
{
    private static readonly char[] SeparadoresColuna = { '\t', ';', ',' };

    /// <summary>
    /// Interpreta <paramref name="texto"/>. Se <paramref name="existentes"/> for informado, as chaves
    /// já presentes contam como duplicadas e o resultado traz as existentes seguidas das novas.
    /// </summary>
    public static ResultadoEntrada Interpretar(string? texto, IEnumerable<EntradaChave>? existentes = null)
    {
        var resultado = new ResultadoEntrada();
        var vistas = new HashSet<string>(StringComparer.Ordinal);

        if (existentes is not null)
        {
            foreach (var e in existentes)
            {
                if (vistas.Add(e.Chave)) resultado.Itens.Add(e);
            }
        }

        if (string.IsNullOrEmpty(texto)) return resultado;

        foreach (var linhaBruta in texto.Split('\n'))
        {
            var linha = linhaBruta.TrimEnd('\r');
            var colunas = linha.Split(SeparadoresColuna);

            var chave = ChaveNFeValidator.SomenteDigitos(colunas[0]);
            if (chave.Length == 0) continue; // linha vazia ou cabeçalho

            resultado.TotalLido++;
            var cnpj = colunas.Length > 1 ? CnpjUtil.Normalizar(colunas[1]) : "";

            if (!vistas.Add(chave))
            {
                resultado.DuplicadasRemovidas++;
                continue;
            }

            var validacao = ChaveNFeValidator.Validar(chave);
            if (validacao.Valida && cnpj.Length > 0 && cnpj.Length != 14)
            {
                validacao = validacao with
                {
                    Valida = false,
                    Erro = $"CNPJ do destinatário com {cnpj.Length} dígitos (deve ter 14)",
                };
            }
            resultado.Itens.Add(new EntradaChave(chave, cnpj, validacao));
        }

        return resultado;
    }
}

namespace BaixadorXmlNFe.Core.Modelos;

/// <summary>Uma linha da área de entrada: chave (já só com dígitos) e CNPJ do destinatário opcional.</summary>
public sealed class EntradaChave
{
    public EntradaChave(string chave, string? cnpjDestinatario, ResultadoValidacaoChave validacao)
    {
        Chave = chave;
        CnpjDestinatario = string.IsNullOrEmpty(cnpjDestinatario) ? null : cnpjDestinatario;
        Validacao = validacao;
    }

    public string Chave { get; }
    public string? CnpjDestinatario { get; }
    public ResultadoValidacaoChave Validacao { get; }

    public bool Valida => Validacao.Valida;

    public string Situacao => Validacao.Valida
        ? (Validacao.Aviso is null ? "Válida" : "Válida (" + Validacao.Aviso + ")")
        : "Inválida: " + Validacao.Erro;
}

/// <summary>Resultado da interpretação de um texto colado ou importado.</summary>
public sealed class ResultadoEntrada
{
    public List<EntradaChave> Itens { get; } = new();

    /// <summary>Linhas não vazias lidas (inclui as duplicadas).</summary>
    public int TotalLido { get; set; }

    public int DuplicadasRemovidas { get; set; }

    public int Total => Itens.Count;
    public int Validas => Itens.Count(i => i.Valida);
    public int Invalidas => Itens.Count(i => !i.Valida);
}

namespace BaixadorXmlNFe.Core.Modelos;

/// <summary>Situação de uma chave na grade de resultados.</summary>
public enum StatusConsulta
{
    /// <summary>Aguardando consulta (inclusive as interrompidas por cancelamento ou cStat 656).</summary>
    Pendente,
    /// <summary>Em consulta neste momento.</summary>
    Consultando,
    /// <summary>XML completo (procNFe) salvo.</summary>
    XmlCompleto,
    /// <summary>Só o resumo (resNFe) foi devolvido: falta a manifestação do destinatário.</summary>
    SoResumo,
    /// <summary>Somente eventos foram devolvidos.</summary>
    SoEventos,
    /// <summary>O XML completo já existia na pasta de destino.</summary>
    JaBaixado,
    /// <summary>Chave válida (modo sem certificado).</summary>
    Validada,
    /// <summary>Nenhum documento localizado (cStat 137).</summary>
    NaoLocalizado,
    /// <summary>Erro de rede, certificado ou rejeição da SEFAZ.</summary>
    Erro,
    /// <summary>Chave inválida (tamanho, DV, modelo).</summary>
    Invalida,
}

/// <summary>Linha da grade de resultados.</summary>
public sealed class ItemConsulta
{
    public ItemConsulta(EntradaChave entrada)
    {
        Entrada = entrada;
        var c = entrada.Validacao.Chave;
        Chave = entrada.Chave;
        Uf = c?.UfSigla ?? "";
        CnpjEmitente = c?.CnpjEmitente ?? "";
        Modelo = c?.Modelo ?? "";
        Serie = c?.SerieSemZeros ?? "";
        Numero = c?.NumeroSemZeros ?? "";
        Emissao = c?.EmissaoAnoMes ?? "";
        CnpjConsultado = entrada.CnpjDestinatario ?? "";
        if (!entrada.Valida)
        {
            Status = StatusConsulta.Invalida;
            Resultado = "Chave inválida: " + entrada.Validacao.Erro;
        }
        else
        {
            Status = StatusConsulta.Pendente;
            Resultado = entrada.Validacao.Aviso ?? "Pendente";
        }
    }

    public EntradaChave Entrada { get; }

    public string Chave { get; }
    public string Uf { get; }
    public string CnpjEmitente { get; }
    public string Modelo { get; }
    public string Serie { get; }
    public string Numero { get; }
    public string Emissao { get; }
    public string CnpjConsultado { get; set; }
    public string CStat { get; set; } = "";
    public string Motivo { get; set; } = "";
    public string Resultado { get; set; }
    public string Arquivo { get; set; } = "";
    public StatusConsulta Status { get; set; }

    /// <summary>Volta a linha ao estado inicial para uma nova consulta (não altera chaves inválidas).</summary>
    public void Reiniciar()
    {
        if (!Entrada.Valida) return;
        CnpjConsultado = Entrada.CnpjDestinatario ?? "";
        CStat = "";
        Motivo = "";
        Arquivo = "";
        MarcarPendente(Entrada.Validacao.Aviso ?? "Pendente");
    }

    /// <summary>Marca a linha como pendente (ex.: interrompida), limpando o resultado anterior.</summary>
    public void MarcarPendente(string resultado = "Pendente")
    {
        Status = StatusConsulta.Pendente;
        Resultado = resultado;
    }
}

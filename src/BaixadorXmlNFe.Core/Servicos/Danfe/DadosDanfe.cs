namespace BaixadorXmlNFe.Core.Servicos.Danfe;

/// <summary>Origem dos dados usados para montar o PDF.</summary>
public enum OrigemDanfe
{
    /// <summary>XML completo (nfeProc/NFe): DANFE.</summary>
    XmlCompleto,
    /// <summary>Resumo (resNFe): espelho com os dados do resumo.</summary>
    Resumo,
    /// <summary>Só a chave de acesso (modo sem certificado, não localizada etc.).</summary>
    SomenteChave,
}

public sealed class EnderecoDanfe
{
    public string Logradouro { get; set; } = "";
    public string Numero { get; set; } = "";
    public string Complemento { get; set; } = "";
    public string Bairro { get; set; } = "";
    public string Municipio { get; set; } = "";
    public string Uf { get; set; } = "";
    public string Cep { get; set; } = "";
    public string Fone { get; set; } = "";

    public string LinhaRua =>
        string.Join(", ", new[] { Logradouro, Numero, Complemento }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

public sealed class ParticipanteDanfe
{
    public string Nome { get; set; } = "";
    public string Fantasia { get; set; } = "";
    public string Documento { get; set; } = "";
    public string Ie { get; set; } = "";
    public string IeSt { get; set; } = "";
    public string Email { get; set; } = "";
    public EnderecoDanfe Endereco { get; set; } = new();
}

public sealed class ItemDanfe
{
    public string Codigo { get; set; } = "";
    public string Descricao { get; set; } = "";
    public string Ncm { get; set; } = "";
    public string Cst { get; set; } = "";
    public string Cfop { get; set; } = "";
    public string Unidade { get; set; } = "";
    public decimal Quantidade { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal ValorTotal { get; set; }
    public decimal BaseIcms { get; set; }
    public decimal ValorIcms { get; set; }
    public decimal ValorIpi { get; set; }
    public decimal AliquotaIcms { get; set; }
    public decimal AliquotaIpi { get; set; }
}

public sealed class DuplicataDanfe
{
    public string Numero { get; set; } = "";
    public string Vencimento { get; set; } = "";
    public decimal Valor { get; set; }
}

public sealed class TotaisDanfe
{
    public decimal BaseIcms { get; set; }
    public decimal ValorIcms { get; set; }
    public decimal BaseIcmsSt { get; set; }
    public decimal ValorIcmsSt { get; set; }
    public decimal ValorProdutos { get; set; }
    public decimal Frete { get; set; }
    public decimal Seguro { get; set; }
    public decimal Desconto { get; set; }
    public decimal OutrasDespesas { get; set; }
    public decimal ValorIpi { get; set; }
    public decimal ValorTotalTributos { get; set; }
    public decimal ValorNota { get; set; }
}

public sealed class TransporteDanfe
{
    public string ModalidadeFrete { get; set; } = "";
    public string Nome { get; set; } = "";
    public string Documento { get; set; } = "";
    public string Ie { get; set; } = "";
    public string Endereco { get; set; } = "";
    public string Municipio { get; set; } = "";
    public string Uf { get; set; } = "";
    public string Placa { get; set; } = "";
    public string Quantidade { get; set; } = "";
    public string Especie { get; set; } = "";
    public string Marca { get; set; } = "";
    public string PesoBruto { get; set; } = "";
    public string PesoLiquido { get; set; } = "";
}

/// <summary>Dados para o PDF, vindos do XML completo, do resumo ou só da chave.</summary>
public sealed class DadosDanfe
{
    public OrigemDanfe Origem { get; set; }
    public string Chave { get; set; } = "";
    public string Modelo { get; set; } = "55";
    public string Numero { get; set; } = "";
    public string Serie { get; set; } = "";
    public string DataEmissao { get; set; } = "";
    public string DataSaida { get; set; } = "";
    public string TipoOperacao { get; set; } = "";
    public string NaturezaOperacao { get; set; } = "";
    public string Ambiente { get; set; } = "1";
    public string Protocolo { get; set; } = "";
    public string DataProtocolo { get; set; } = "";
    public string Situacao { get; set; } = "";
    public ParticipanteDanfe Emitente { get; set; } = new();
    public ParticipanteDanfe Destinatario { get; set; } = new();
    public List<ItemDanfe> Itens { get; set; } = new();
    public List<DuplicataDanfe> Duplicatas { get; set; } = new();
    public TotaisDanfe Totais { get; set; } = new();
    public TransporteDanfe Transporte { get; set; } = new();
    public string InformacoesComplementares { get; set; } = "";
    public string InformacoesFisco { get; set; } = "";

    /// <summary>Texto livre exibido em destaque (ex.: resultado da consulta quando só há a chave).</summary>
    public string Observacao { get; set; } = "";

    public bool Homologacao => Ambiente == "2";
}

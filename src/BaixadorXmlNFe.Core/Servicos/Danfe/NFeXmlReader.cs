using System.Globalization;
using System.Xml.Linq;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos.Danfe;

/// <summary>Lê nfeProc/NFe (XML completo) ou resNFe (resumo) e monta os <see cref="DadosDanfe"/>.</summary>
public static class NFeXmlReader
{
    private static readonly XNamespace Nfe = SefazEndpoints.NamespaceNFe;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static DadosDanfe LerArquivo(string caminho) => Ler(XDocument.Load(caminho));

    public static DadosDanfe Ler(string xml) => Ler(XDocument.Parse(xml));

    public static DadosDanfe Ler(XDocument doc)
    {
        var raiz = doc.Root ?? throw new InvalidDataException("XML vazio.");
        if (raiz.Name == Nfe + "resNFe") return LerResumo(raiz);

        var infNFe = doc.Descendants(Nfe + "infNFe").FirstOrDefault()
                     ?? throw new InvalidDataException("O XML não contém infNFe nem resNFe.");
        return LerCompleto(infNFe, doc.Descendants(Nfe + "infProt").FirstOrDefault());
    }

    /// <summary>Dados mínimos a partir só da chave de acesso.</summary>
    public static DadosDanfe DaChave(ChaveNFe chave, string? observacao) => new()
    {
        Origem = OrigemDanfe.SomenteChave,
        Chave = chave.Chave,
        Modelo = chave.Modelo,
        Numero = chave.NumeroSemZeros,
        Serie = chave.SerieSemZeros,
        DataEmissao = chave.EmissaoAnoMes,
        Emitente = new ParticipanteDanfe { Documento = chave.CnpjEmitente, Endereco = new EnderecoDanfe { Uf = chave.UfSigla } },
        Observacao = observacao ?? "",
    };

    private static DadosDanfe LerResumo(XElement r)
    {
        var chave = T(r, "chNFe");
        var d = new DadosDanfe
        {
            Origem = OrigemDanfe.Resumo,
            Chave = chave,
            DataEmissao = Data(T(r, "dhEmi")),
            TipoOperacao = T(r, "tpNF"),
            Protocolo = T(r, "nProt"),
            DataProtocolo = Data(T(r, "dhRecbto"), comHora: true),
            Situacao = T(r, "cSitNFe") switch
            {
                "1" => "Autorizada",
                "2" => "Denegada",
                "3" => "Cancelada",
                var s => s,
            },
            Emitente = new ParticipanteDanfe
            {
                Nome = T(r, "xNome"),
                Documento = Primeiro(T(r, "CNPJ"), T(r, "CPF")),
                Ie = T(r, "IE"),
            },
            Totais = new TotaisDanfe { ValorNota = Dec(T(r, "vNF")) },
        };
        if (chave.Length == 44)
        {
            var c = ChaveNFeValidator.Decompor(chave);
            d.Modelo = c.Modelo;
            d.Numero = c.NumeroSemZeros;
            d.Serie = c.SerieSemZeros;
            d.Emitente.Endereco.Uf = c.UfSigla;
        }
        return d;
    }

    private static DadosDanfe LerCompleto(XElement inf, XElement? prot)
    {
        var ide = inf.Element(Nfe + "ide");
        var emit = inf.Element(Nfe + "emit");
        var dest = inf.Element(Nfe + "dest");
        var tot = inf.Element(Nfe + "total")?.Element(Nfe + "ICMSTot");
        var transp = inf.Element(Nfe + "transp");
        var infAdic = inf.Element(Nfe + "infAdic");

        var chave = ((string?)inf.Attribute("Id") ?? "").Replace("NFe", "");
        if (prot is not null && T(prot, "chNFe").Length == 44) chave = T(prot, "chNFe");

        var d = new DadosDanfe
        {
            Origem = OrigemDanfe.XmlCompleto,
            Chave = chave,
            Modelo = T(ide, "mod"),
            Numero = T(ide, "nNF"),
            Serie = T(ide, "serie"),
            DataEmissao = Data(Primeiro(T(ide, "dhEmi"), T(ide, "dEmi"))),
            DataSaida = Data(Primeiro(T(ide, "dhSaiEnt"), T(ide, "dSaiEnt"))),
            TipoOperacao = T(ide, "tpNF"),
            NaturezaOperacao = T(ide, "natOp"),
            Ambiente = Primeiro(T(ide, "tpAmb"), "1"),
            Protocolo = prot is null ? "" : T(prot, "nProt"),
            DataProtocolo = prot is null ? "" : Data(T(prot, "dhRecbto"), comHora: true),
            Situacao = prot is null ? "" : $"{T(prot, "cStat")} - {T(prot, "xMotivo")}",
            Emitente = Participante(emit, "enderEmit"),
            Destinatario = Participante(dest, "enderDest"),
            InformacoesComplementares = T(infAdic, "infCpl"),
            InformacoesFisco = T(infAdic, "infAdFisco"),
        };

        if (tot is not null)
        {
            d.Totais = new TotaisDanfe
            {
                BaseIcms = Dec(T(tot, "vBC")),
                ValorIcms = Dec(T(tot, "vICMS")),
                BaseIcmsSt = Dec(T(tot, "vBCST")),
                ValorIcmsSt = Dec(T(tot, "vST")),
                ValorProdutos = Dec(T(tot, "vProd")),
                Frete = Dec(T(tot, "vFrete")),
                Seguro = Dec(T(tot, "vSeg")),
                Desconto = Dec(T(tot, "vDesc")),
                OutrasDespesas = Dec(T(tot, "vOutro")),
                ValorIpi = Dec(T(tot, "vIPI")),
                ValorTotalTributos = Dec(T(tot, "vTotTrib")),
                ValorNota = Dec(T(tot, "vNF")),
            };
        }

        foreach (var det in inf.Elements(Nfe + "det"))
        {
            var prod = det.Element(Nfe + "prod");
            var imposto = det.Element(Nfe + "imposto");
            var icms = imposto?.Element(Nfe + "ICMS")?.Elements().FirstOrDefault();
            var ipiTrib = imposto?.Element(Nfe + "IPI")?.Element(Nfe + "IPITrib");
            d.Itens.Add(new ItemDanfe
            {
                Codigo = T(prod, "cProd"),
                Descricao = T(prod, "xProd"),
                Ncm = T(prod, "NCM"),
                Cst = T(icms, "orig") + Primeiro(T(icms, "CST"), T(icms, "CSOSN")),
                Cfop = T(prod, "CFOP"),
                Unidade = T(prod, "uCom"),
                Quantidade = Dec(T(prod, "qCom")),
                ValorUnitario = Dec(T(prod, "vUnCom")),
                ValorTotal = Dec(T(prod, "vProd")),
                BaseIcms = Dec(T(icms, "vBC")),
                ValorIcms = Dec(T(icms, "vICMS")),
                AliquotaIcms = Dec(T(icms, "pICMS")),
                ValorIpi = Dec(T(ipiTrib, "vIPI")),
                AliquotaIpi = Dec(T(ipiTrib, "pIPI")),
            });
        }

        foreach (var dup in inf.Element(Nfe + "cobr")?.Elements(Nfe + "dup") ?? Enumerable.Empty<XElement>())
        {
            d.Duplicatas.Add(new DuplicataDanfe
            {
                Numero = T(dup, "nDup"),
                Vencimento = Data(T(dup, "dVenc")),
                Valor = Dec(T(dup, "vDup")),
            });
        }

        if (transp is not null)
        {
            var t = transp.Element(Nfe + "transporta");
            var vol = transp.Element(Nfe + "vol");
            var veic = transp.Element(Nfe + "veicTransp");
            d.Transporte = new TransporteDanfe
            {
                ModalidadeFrete = T(transp, "modFrete") switch
                {
                    "0" => "0-Por conta do Remetente",
                    "1" => "1-Por conta do Destinatário",
                    "2" => "2-Por conta de Terceiros",
                    "3" => "3-Próprio por conta do Remetente",
                    "4" => "4-Próprio por conta do Destinatário",
                    "9" => "9-Sem Ocorrência de Transporte",
                    var m => m,
                },
                Nome = T(t, "xNome"),
                Documento = Primeiro(T(t, "CNPJ"), T(t, "CPF")),
                Ie = T(t, "IE"),
                Endereco = T(t, "xEnder"),
                Municipio = T(t, "xMun"),
                Uf = Primeiro(T(t, "UF"), T(veic, "UF")),
                Placa = T(veic, "placa"),
                Quantidade = T(vol, "qVol"),
                Especie = T(vol, "esp"),
                Marca = T(vol, "marca"),
                PesoBruto = T(vol, "pesoB"),
                PesoLiquido = T(vol, "pesoL"),
            };
        }

        return d;
    }

    private static ParticipanteDanfe Participante(XElement? e, string nomeEndereco)
    {
        if (e is null) return new ParticipanteDanfe();
        var end = e.Element(Nfe + nomeEndereco);
        return new ParticipanteDanfe
        {
            Nome = T(e, "xNome"),
            Fantasia = T(e, "xFant"),
            Documento = Primeiro(T(e, "CNPJ"), T(e, "CPF"), T(e, "idEstrangeiro")),
            Ie = T(e, "IE"),
            IeSt = T(e, "IEST"),
            Email = T(e, "email"),
            Endereco = new EnderecoDanfe
            {
                Logradouro = T(end, "xLgr"),
                Numero = T(end, "nro"),
                Complemento = T(end, "xCpl"),
                Bairro = T(end, "xBairro"),
                Municipio = T(end, "xMun"),
                Uf = T(end, "UF"),
                Cep = T(end, "CEP"),
                Fone = T(end, "fone"),
            },
        };
    }

    private static string T(XElement? pai, string nome) => pai?.Element(Nfe + nome)?.Value.Trim() ?? "";

    private static string Primeiro(params string[] valores) => valores.FirstOrDefault(v => !string.IsNullOrEmpty(v)) ?? "";

    private static decimal Dec(string s) =>
        decimal.TryParse(s, NumberStyles.Number, Inv, out var v) ? v : 0m;

    /// <summary>Converte data ISO (AAAA-MM-DD ou com hora e fuso) para DD/MM/AAAA [HH:MM:SS].</summary>
    internal static string Data(string iso, bool comHora = false)
    {
        if (string.IsNullOrWhiteSpace(iso)) return "";
        if (DateTimeOffset.TryParse(iso, Inv, DateTimeStyles.None, out var dto) && iso.Length > 10)
            return comHora ? dto.ToString("dd/MM/yyyy HH:mm:ss", Inv) : dto.ToString("dd/MM/yyyy", Inv);
        if (DateTime.TryParseExact(iso, "yyyy-MM-dd", Inv, DateTimeStyles.None, out var dt))
            return dt.ToString("dd/MM/yyyy", Inv);
        return iso;
    }
}

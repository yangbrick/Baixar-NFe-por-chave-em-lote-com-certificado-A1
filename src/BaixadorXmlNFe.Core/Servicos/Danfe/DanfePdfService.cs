using System.Globalization;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace BaixadorXmlNFe.Core.Servicos.Danfe;

/// <summary>
/// Gera o PDF de visualização da nota: DANFE (a partir do XML completo), espelho do resumo (resNFe)
/// ou ficha da chave de acesso. Layout simplificado, inspirado no DANFE retrato, gerado sem internet.
/// </summary>
public static class DanfePdfService
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private const double Margem = 18;
    private const double LarguraPagina = 595.28;
    private const double AlturaPagina = 841.89;
    private const double Largura = LarguraPagina - 2 * Margem;
    private const double AlturaCampo = 20;
    private const double AlturaDadosAdicionais = 92;
    private const double LimiteInferior = AlturaPagina - Margem - 10;

    private static readonly double[] LargurasItens = { 48, 150, 38, 22, 24, 22, 40, 42, 44, 38, 33, 28, 15, 15 };
    private static readonly string[] TitulosItens =
    {
        "CÓDIGO", "DESCRIÇÃO DO PRODUTO / SERVIÇO", "NCM/SH", "CST", "CFOP", "UN", "QUANT.", "V. UNIT.", "V. TOTAL",
        "BC ICMS", "V. ICMS", "V. IPI", "% ICMS", "% IPI",
    };

    /// <summary>Gera o PDF e grava em <paramref name="caminho"/>.</summary>
    public static void Gerar(DadosDanfe dados, string caminho)
    {
        var pasta = Path.GetDirectoryName(caminho);
        if (!string.IsNullOrEmpty(pasta)) Directory.CreateDirectory(pasta);
        File.WriteAllBytes(caminho, GerarBytes(dados));
    }

    public static byte[] GerarBytes(DadosDanfe dados)
    {
        DanfeFontResolver.Instalar();
        using var doc = new PdfDocument();
        doc.Info.Title = dados.Origem == OrigemDanfe.XmlCompleto ? $"DANFE {dados.Chave}" : $"NF-e {dados.Chave}";
        doc.Info.Creator = "Baixador de XML NF-e";

        var desenho = new Desenho(doc, dados);
        if (dados.Origem == OrigemDanfe.XmlCompleto) desenho.DesenharDanfe();
        else desenho.DesenharEspelho();
        desenho.Finalizar();

        using var ms = new MemoryStream();
        doc.Save(ms, false);
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ formatação

    internal static string Moeda(decimal v) => v.ToString("N2", PtBr);

    internal static string Quantidade(decimal v) => v.ToString("#,0.####", PtBr);

    internal static string Percentual(decimal v) => v == 0 ? "" : v.ToString("0.##", PtBr);

    internal static string Documento(string doc) => doc.Length switch
    {
        14 when doc.All(char.IsAsciiDigit) => CnpjUtil.Formatar(doc),
        11 when doc.All(char.IsAsciiDigit) => $"{doc[..3]}.{doc[3..6]}.{doc[6..9]}-{doc[9..]}",
        _ => doc,
    };

    internal static string Cep(string cep) => cep.Length == 8 ? $"{cep[..5]}-{cep[5..]}" : cep;

    internal static string ChaveFormatada(string chave) =>
        string.Join(" ", Enumerable.Range(0, (chave.Length + 3) / 4).Select(i => chave.Substring(i * 4, Math.Min(4, chave.Length - i * 4))));

    internal static string NumeroNota(string numero) =>
        long.TryParse(numero, out var n) ? n.ToString("000,000,000", PtBr).Replace(",", ".") : numero;

    // ------------------------------------------------------------------ desenho

    private sealed class Desenho
    {
        private readonly PdfDocument _doc;
        private readonly DadosDanfe _d;
        private readonly List<PdfPage> _paginas = new();
        private XGraphics? _g;
        private double _y;

        private readonly XFont _legenda = new(DanfeFontResolver.Familia, 5.2, XFontStyleEx.Regular);
        private readonly XFont _valor = new(DanfeFontResolver.Familia, 7.5, XFontStyleEx.Regular);
        private readonly XFont _valorNegrito = new(DanfeFontResolver.Familia, 7.5, XFontStyleEx.Bold);
        private readonly XFont _secao = new(DanfeFontResolver.Familia, 6.5, XFontStyleEx.Bold);
        private readonly XFont _item = new(DanfeFontResolver.Familia, 6, XFontStyleEx.Regular);
        private readonly XFont _itemTitulo = new(DanfeFontResolver.Familia, 5, XFontStyleEx.Bold);
        private readonly XFont _pequena = new(DanfeFontResolver.Familia, 6.5, XFontStyleEx.Regular);
        private readonly XFont _emitente = new(DanfeFontResolver.Familia, 9.5, XFontStyleEx.Bold);
        private readonly XFont _danfe = new(DanfeFontResolver.Familia, 13, XFontStyleEx.Bold);
        private readonly XFont _marcaDagua = new(DanfeFontResolver.Familia, 46, XFontStyleEx.Bold);
        private readonly XPen _caneta = new(XColors.Black, 0.5);

        public Desenho(PdfDocument doc, DadosDanfe d)
        {
            _doc = doc;
            _d = d;
        }

        private XGraphics G => _g ?? throw new InvalidOperationException();

        // -------------------------------------------------------------- páginas

        private void NovaPagina()
        {
            _g?.Dispose();
            var p = _doc.AddPage();
            p.Size = PageSize.A4;
            p.Orientation = PageOrientation.Portrait;
            _paginas.Add(p);
            _g = XGraphics.FromPdfPage(p);
            _y = Margem;
            MarcaDagua();
        }

        public void Finalizar()
        {
            _g?.Dispose();
            _g = null;
            var total = _paginas.Count;
            for (var i = 0; i < total; i++)
            {
                using var g = XGraphics.FromPdfPage(_paginas[i], XGraphicsPdfPageOptions.Append);
                if (_d.Origem == OrigemDanfe.XmlCompleto && _posicaoFolha.TryGetValue(i, out var r))
                    g.DrawString($"FOLHA {i + 1}/{total}", _valorNegrito, XBrushes.Black, r, XStringFormats.Center);
                var rodape = _d.Origem == OrigemDanfe.XmlCompleto
                    ? "DANFE gerado pelo Baixador de XML NF-e a partir do XML autorizado (layout simplificado, para visualização)."
                    : "Documento de visualização gerado pelo Baixador de XML NF-e. Não substitui o DANFE.";
                g.DrawString(rodape, _legenda, XBrushes.Gray,
                    new XRect(Margem, AlturaPagina - Margem - 6, Largura, 8), XStringFormats.TopLeft);
                g.DrawString($"Página {i + 1} de {total}", _legenda, XBrushes.Gray,
                    new XRect(Margem, AlturaPagina - Margem - 6, Largura, 8), XStringFormats.TopRight);
            }
        }

        private readonly Dictionary<int, XRect> _posicaoFolha = new();

        private void MarcaDagua()
        {
            string? texto = _d.Origem != OrigemDanfe.XmlCompleto ? "SEM VALOR FISCAL"
                : _d.Homologacao ? "SEM VALOR FISCAL - HOMOLOGAÇÃO"
                : string.IsNullOrEmpty(_d.Protocolo) ? "SEM PROTOCOLO DE AUTORIZAÇÃO"
                : null;
            if (texto is null) return;

            var estado = G.Save();
            G.TranslateTransform(LarguraPagina / 2, AlturaPagina / 2);
            G.RotateTransform(-45);
            var fonte = texto.Length > 20 ? new XFont(DanfeFontResolver.Familia, 32, XFontStyleEx.Bold) : _marcaDagua;
            G.DrawString(texto, fonte, new XSolidBrush(XColor.FromArgb(40, 200, 0, 0)),
                new XRect(-400, -30, 800, 60), XStringFormats.Center);
            G.Restore(estado);
        }

        // -------------------------------------------------------------- DANFE

        public void DesenharDanfe()
        {
            NovaPagina();
            Canhoto();
            Cabecalho();
            Destinatario();
            Duplicatas();
            Impostos();
            Transporte();
            Itens();
            DadosAdicionais();
        }

        private void Canhoto()
        {
            var x = Margem;
            var wEsq = Largura - 110;
            var texto = $"RECEBEMOS DE {_d.Emitente.Nome} OS PRODUTOS E/OU SERVIÇOS CONSTANTES DA NOTA FISCAL ELETRÔNICA INDICADA AO LADO. " +
                        $"EMISSÃO: {_d.DataEmissao}  VALOR TOTAL: R$ {Moeda(_d.Totais.ValorNota)}  DESTINATÁRIO: {_d.Destinatario.Nome}";
            Caixa(x, _y, wEsq, 22);
            TextoQuebrado(texto, _legenda, new XRect(x + 2, _y + 2, wEsq - 4, 19), 6.2);
            Campo(x, _y + 22, 120, 22, "DATA DE RECEBIMENTO", "");
            Campo(x + 120, _y + 22, wEsq - 120, 22, "IDENTIFICAÇÃO E ASSINATURA DO RECEBEDOR", "");
            Caixa(x + wEsq, _y, 110, 44);
            Centro("NF-e", _danfe, x + wEsq, _y + 3, 110, 16);
            Centro($"Nº {NumeroNota(_d.Numero)}", _valorNegrito, x + wEsq, _y + 20, 110, 10);
            Centro($"SÉRIE {_d.Serie}", _valorNegrito, x + wEsq, _y + 31, 110, 10);
            _y += 48;
            var tracejado = new XPen(XColors.Gray, 0.5) { DashStyle = XDashStyle.Dash };
            G.DrawLine(tracejado, Margem, _y, Margem + Largura, _y);
            _y += 6;
        }

        private void Cabecalho()
        {
            var y = _y;
            const double h = 118;
            const double wEmit = 230, wDanfe = 95;
            var wChave = Largura - wEmit - wDanfe;

            // Emitente
            Caixa(Margem, y, wEmit, h);
            G.DrawString("IDENTIFICAÇÃO DO EMITENTE", _legenda, XBrushes.Black, new XRect(Margem + 2, y + 1.5, wEmit, 6), XStringFormats.TopLeft);
            var yy = y + 12;
            yy = TextoQuebrado(_d.Emitente.Nome, _emitente, new XRect(Margem + 4, yy, wEmit - 8, 36), 11, centralizado: true);
            var e = _d.Emitente.Endereco;
            var linhas = new[]
            {
                e.LinhaRua,
                string.Join(" - ", new[] { e.Bairro, Cep(e.Cep) }.Where(s => s.Length > 0)),
                string.Join(" - ", new[] { e.Municipio, e.Uf }.Where(s => s.Length > 0)),
                e.Fone.Length > 0 ? "Fone: " + e.Fone : "",
            }.Where(s => s.Length > 0);
            foreach (var l in linhas)
                yy = TextoQuebrado(l, _pequena, new XRect(Margem + 4, yy + 1, wEmit - 8, 20), 8, centralizado: true);

            // DANFE
            var xd = Margem + wEmit;
            Caixa(xd, y, wDanfe, h);
            Centro("DANFE", _danfe, xd, y + 4, wDanfe, 16);
            TextoQuebrado("Documento Auxiliar da Nota Fiscal Eletrônica", _pequena, new XRect(xd + 4, y + 21, wDanfe - 8, 18), 7.5, centralizado: true);
            G.DrawString("0 - ENTRADA", _pequena, XBrushes.Black, new XRect(xd + 8, y + 44, 60, 8), XStringFormats.TopLeft);
            G.DrawString("1 - SAÍDA", _pequena, XBrushes.Black, new XRect(xd + 8, y + 53, 60, 8), XStringFormats.TopLeft);
            Caixa(xd + 66, y + 44, 16, 16);
            Centro(_d.TipoOperacao, _valorNegrito, xd + 66, y + 44, 16, 16);
            Centro($"Nº {NumeroNota(_d.Numero)}", _valorNegrito, xd, y + 68, wDanfe, 10);
            Centro($"SÉRIE {_d.Serie}", _valorNegrito, xd, y + 80, wDanfe, 10);
            _posicaoFolha[_paginas.Count - 1] = new XRect(xd, y + 94, wDanfe, 12);

            // Código de barras e chave
            var xc = xd + wDanfe;
            Caixa(xc, y, wChave, h);
            CodigoDeBarras(_d.Chave, xc + 6, y + 5, wChave - 12, 34);
            Campo(xc, y + 44, wChave, 24, "CHAVE DE ACESSO", ChaveFormatada(_d.Chave), negrito: true, centralizado: true);
            TextoQuebrado("Consulta de autenticidade no portal nacional da NF-e www.nfe.fazenda.gov.br/portal ou no site da Sefaz Autorizadora",
                _pequena, new XRect(xc + 6, y + 74, wChave - 12, 40), 8.5, centralizado: true);

            _y = y + h;
            var protocolo = _d.Protocolo.Length > 0 ? $"{_d.Protocolo} - {_d.DataProtocolo}" : "";
            Campo(Margem, _y, wEmit + wDanfe, AlturaCampo, "NATUREZA DA OPERAÇÃO", _d.NaturezaOperacao);
            Campo(xc, _y, wChave, AlturaCampo, "PROTOCOLO DE AUTORIZAÇÃO DE USO", protocolo, centralizado: true);
            _y += AlturaCampo;
            Linha(AlturaCampo,
                ("INSCRIÇÃO ESTADUAL", _d.Emitente.Ie, 186, false),
                ("INSC. ESTADUAL DO SUBST. TRIBUTÁRIO", _d.Emitente.IeSt, 186, false),
                ("CNPJ / CPF", Documento(_d.Emitente.Documento), 187, false));
        }

        private void Destinatario()
        {
            Secao("DESTINATÁRIO / REMETENTE");
            var d = _d.Destinatario;
            Linha(AlturaCampo,
                ("NOME / RAZÃO SOCIAL", d.Nome, 339, false),
                ("CNPJ / CPF", Documento(d.Documento), 130, false),
                ("DATA DA EMISSÃO", _d.DataEmissao, 90, false));
            Linha(AlturaCampo,
                ("ENDEREÇO", d.Endereco.LinhaRua, 259, false),
                ("BAIRRO / DISTRITO", d.Endereco.Bairro, 130, false),
                ("CEP", Cep(d.Endereco.Cep), 80, false),
                ("DATA DA SAÍDA/ENTRADA", _d.DataSaida, 90, false));
            Linha(AlturaCampo,
                ("MUNICÍPIO", d.Endereco.Municipio, 230, false),
                ("FONE / FAX", d.Endereco.Fone, 110, false),
                ("UF", d.Endereco.Uf, 40, false),
                ("INSCRIÇÃO ESTADUAL", d.Ie, 179, false));
        }

        private void Duplicatas()
        {
            if (_d.Duplicatas.Count == 0) return;
            Secao("FATURA / DUPLICATAS");
            const int porLinha = 8;
            var w = Largura / porLinha;
            for (var i = 0; i < _d.Duplicatas.Count; i += porLinha)
            {
                var lote = _d.Duplicatas.Skip(i).Take(porLinha).ToList();
                for (var j = 0; j < lote.Count; j++)
                {
                    var dup = lote[j];
                    var x = Margem + j * w;
                    Caixa(x, _y, w, 26);
                    G.DrawString($"Nº {dup.Numero}", _item, XBrushes.Black, new XRect(x + 2, _y + 1.5, w - 4, 8), XStringFormats.TopLeft);
                    G.DrawString($"Venc. {dup.Vencimento}", _item, XBrushes.Black, new XRect(x + 2, _y + 9.5, w - 4, 8), XStringFormats.TopLeft);
                    G.DrawString($"R$ {Moeda(dup.Valor)}", _item, XBrushes.Black, new XRect(x + 2, _y + 17.5, w - 4, 8), XStringFormats.TopLeft);
                }
                _y += 26;
            }
        }

        private void Impostos()
        {
            Secao("CÁLCULO DO IMPOSTO");
            var t = _d.Totais;
            var w = Largura / 6;
            Linha(AlturaCampo,
                ("BASE DE CÁLC. DO ICMS", Moeda(t.BaseIcms), w, true),
                ("VALOR DO ICMS", Moeda(t.ValorIcms), w, true),
                ("BASE DE CÁLC. ICMS S.T.", Moeda(t.BaseIcmsSt), w, true),
                ("VALOR DO ICMS SUBST.", Moeda(t.ValorIcmsSt), w, true),
                ("V. APROX. DOS TRIBUTOS", Moeda(t.ValorTotalTributos), w, true),
                ("VALOR TOTAL DOS PRODUTOS", Moeda(t.ValorProdutos), w, true));
            var y = _y;
            Linha(AlturaCampo,
                ("VALOR DO FRETE", Moeda(t.Frete), w, true),
                ("VALOR DO SEGURO", Moeda(t.Seguro), w, true),
                ("DESCONTO", Moeda(t.Desconto), w, true),
                ("OUTRAS DESPESAS", Moeda(t.OutrasDespesas), w, true),
                ("VALOR TOTAL DO IPI", Moeda(t.ValorIpi), w, true));
            Campo(Margem + 5 * w, y, w, AlturaCampo, "VALOR TOTAL DA NOTA", Moeda(t.ValorNota), negrito: true, direita: true);
        }

        private void Transporte()
        {
            Secao("TRANSPORTADOR / VOLUMES TRANSPORTADOS");
            var t = _d.Transporte;
            Linha(AlturaCampo,
                ("NOME / RAZÃO SOCIAL", t.Nome, 190, false),
                ("FRETE POR CONTA", t.ModalidadeFrete, 120, false),
                ("PLACA DO VEÍCULO", t.Placa, 60, false),
                ("UF", t.Uf, 30, false),
                ("CNPJ / CPF", Documento(t.Documento), 159, false));
            Linha(AlturaCampo,
                ("ENDEREÇO", t.Endereco, 230, false),
                ("MUNICÍPIO", t.Municipio, 170, false),
                ("UF", t.Uf, 30, false),
                ("INSCRIÇÃO ESTADUAL", t.Ie, 129, false));
            Linha(AlturaCampo,
                ("QUANTIDADE", t.Quantidade, 80, false),
                ("ESPÉCIE", t.Especie, 100, false),
                ("MARCA", t.Marca, 100, false),
                ("PESO BRUTO", t.PesoBruto, 140, false),
                ("PESO LÍQUIDO", t.PesoLiquido, 139, false));
        }

        private void Itens()
        {
            Secao("DADOS DOS PRODUTOS / SERVIÇOS");
            CabecalhoItens();
            var wDesc = LargurasItens[1] - 4;
            foreach (var item in _d.Itens)
            {
                var linhasDesc = Quebrar(item.Descricao, _item, wDesc);
                var h = Math.Max(1, linhasDesc.Count) * 7 + 3;
                if (_y + h > LimiteInferior)
                {
                    NovaPagina();
                    Cabecalho();
                    Secao("DADOS DOS PRODUTOS / SERVIÇOS (continuação)");
                    CabecalhoItens();
                }

                var valores = new[]
                {
                    item.Codigo, "", item.Ncm, item.Cst, item.Cfop, item.Unidade, Quantidade(item.Quantidade),
                    Moeda(item.ValorUnitario), Moeda(item.ValorTotal), Moeda(item.BaseIcms), Moeda(item.ValorIcms),
                    Moeda(item.ValorIpi), Percentual(item.AliquotaIcms), Percentual(item.AliquotaIpi),
                };
                var x = Margem;
                for (var c = 0; c < LargurasItens.Length; c++)
                {
                    var w = LargurasItens[c];
                    G.DrawRectangle(_caneta, x, _y, w, h);
                    if (c == 1)
                    {
                        for (var l = 0; l < linhasDesc.Count; l++)
                            G.DrawString(linhasDesc[l], _item, XBrushes.Black, new XRect(x + 2, _y + 1.5 + l * 7, w - 4, 7), XStringFormats.TopLeft);
                    }
                    else
                    {
                        var alinhamento = c >= 6 ? XStringFormats.TopRight : c == 0 ? XStringFormats.TopLeft : XStringFormats.TopCenter;
                        G.DrawString(Cortar(valores[c], _item, w - 3), _item, XBrushes.Black, new XRect(x + 1.5, _y + 1.5, w - 3, 7), alinhamento);
                    }
                    x += w;
                }
                _y += h;
            }
        }

        private void CabecalhoItens()
        {
            const double h = 14;
            var x = Margem;
            for (var c = 0; c < LargurasItens.Length; c++)
            {
                var w = LargurasItens[c];
                Caixa(x, _y, w, h);
                TextoQuebrado(TitulosItens[c], _itemTitulo, new XRect(x + 1, _y + 2, w - 2, h - 2), 5.5, centralizado: true);
                x += w;
            }
            _y += h;
        }

        private void DadosAdicionais()
        {
            if (_y + 10 + AlturaDadosAdicionais > LimiteInferior)
            {
                NovaPagina();
                Cabecalho();
            }
            _y = Math.Max(_y, LimiteInferior - AlturaDadosAdicionais - 10);
            Secao("DADOS ADICIONAIS");
            const double wInf = 380;
            Caixa(Margem, _y, wInf, AlturaDadosAdicionais);
            G.DrawString("INFORMAÇÕES COMPLEMENTARES", _legenda, XBrushes.Black, new XRect(Margem + 2, _y + 1.5, wInf, 6), XStringFormats.TopLeft);
            var complementares = _d.InformacoesComplementares;
            if (_d.Destinatario.Email.Length > 0) complementares = $"E-mail do destinatário: {_d.Destinatario.Email}. {complementares}";
            TextoQuebrado(complementares, _item, new XRect(Margem + 2, _y + 9, wInf - 4, AlturaDadosAdicionais - 10), 7);
            Caixa(Margem + wInf, _y, Largura - wInf, AlturaDadosAdicionais);
            G.DrawString("RESERVADO AO FISCO", _legenda, XBrushes.Black, new XRect(Margem + wInf + 2, _y + 1.5, Largura - wInf, 6), XStringFormats.TopLeft);
            TextoQuebrado(_d.InformacoesFisco, _item, new XRect(Margem + wInf + 2, _y + 9, Largura - wInf - 4, AlturaDadosAdicionais - 10), 7);
            _y += AlturaDadosAdicionais;
        }

        // -------------------------------------------------------------- espelho (resumo ou só chave)

        public void DesenharEspelho()
        {
            NovaPagina();
            var resumo = _d.Origem == OrigemDanfe.Resumo;
            var titulo = resumo ? "RESUMO DA NF-e" : "DADOS DA CHAVE DE ACESSO";

            Caixa(Margem, _y, Largura, 30);
            Centro(titulo, _danfe, Margem, _y + 3, Largura, 16);
            Centro(resumo
                    ? "Gerado a partir do resumo (resNFe) devolvido pela SEFAZ — não é o DANFE"
                    : "Gerado somente a partir da chave de acesso — não é o DANFE",
                _pequena, Margem, _y + 19, Largura, 9);
            _y += 34;

            Caixa(Margem, _y, Largura, 70);
            CodigoDeBarras(_d.Chave, Margem + 60, _y + 6, Largura - 120, 34);
            Campo(Margem, _y + 44, Largura, 26, "CHAVE DE ACESSO", ChaveFormatada(_d.Chave), negrito: true, centralizado: true);
            _y += 74;

            if (resumo)
            {
                Secao("EMITENTE");
                Linha(AlturaCampo,
                    ("NOME / RAZÃO SOCIAL", _d.Emitente.Nome, 309, false),
                    ("CNPJ / CPF", Documento(_d.Emitente.Documento), 130, false),
                    ("INSCRIÇÃO ESTADUAL", _d.Emitente.Ie, 120, false));
                Secao("NOTA FISCAL");
                Linha(AlturaCampo,
                    ("NÚMERO", NumeroNota(_d.Numero), 100, false),
                    ("SÉRIE", _d.Serie, 60, false),
                    ("MODELO", _d.Modelo, 60, false),
                    ("UF", _d.Emitente.Endereco.Uf, 40, false),
                    ("DATA DA EMISSÃO", _d.DataEmissao, 100, false),
                    ("TIPO", _d.TipoOperacao switch { "0" => "0 - Entrada", "1" => "1 - Saída", var t => t }, 199, false));
                Linha(AlturaCampo,
                    ("VALOR TOTAL DA NOTA", "R$ " + Moeda(_d.Totais.ValorNota), 160, true),
                    ("SITUAÇÃO", _d.Situacao, 120, false),
                    ("PROTOCOLO DE AUTORIZAÇÃO", _d.Protocolo, 140, false),
                    ("DATA DA AUTORIZAÇÃO", _d.DataProtocolo, 139, false));
                Aviso("A SEFAZ devolveu apenas o resumo desta nota. Para obter o XML completo e o DANFE, é preciso registrar a " +
                      "manifestação do destinatário (por exemplo, Ciência da Operação) e consultar a chave novamente.");
            }
            else
            {
                Secao("COMPOSIÇÃO DA CHAVE");
                var c = ChaveNFeValidator.Decompor(_d.Chave);
                Linha(AlturaCampo,
                    ("UF", $"{c.CodigoUf} - {c.UfSigla}", 80, false),
                    ("ANO/MÊS DA EMISSÃO", c.EmissaoAnoMes, 100, false),
                    ("CNPJ / CPF DO EMITENTE", Documento(c.CnpjEmitente), 140, false),
                    ("MODELO", c.Modelo + (c.EhNFe ? " - NF-e" : c.EhNFCe ? " - NFC-e" : ""), 80, false),
                    ("SÉRIE", c.SerieSemZeros, 59, false),
                    ("NÚMERO", NumeroNota(c.Numero), 100, false));
                Linha(AlturaCampo,
                    ("TIPO DE EMISSÃO", c.TipoEmissao, 140, false),
                    ("CÓDIGO NUMÉRICO", c.CodigoNumerico, 140, false),
                    ("DÍGITO VERIFICADOR", c.DigitoVerificador, 140, false),
                    ("SITUAÇÃO DA CHAVE", "Chave válida", 139, false));
                if (_d.Observacao.Length > 0)
                {
                    Secao("RESULTADO DA CONSULTA");
                    Campo(Margem, _y, Largura, AlturaCampo, "RESULTADO", _d.Observacao);
                    _y += AlturaCampo;
                }
                Aviso("Sem o XML da nota não é possível gerar o DANFE. Baixe o XML no modo com certificado ou consulte a chave no " +
                      "portal da NF-e (botão \"Consultar no portal\").");
            }
        }

        private void Aviso(string texto)
        {
            _y += 8;
            var caixa = new XRect(Margem, _y, Largura, 34);
            G.DrawRectangle(new XPen(XColor.FromArgb(200, 160, 0), 0.8), new XSolidBrush(XColor.FromArgb(255, 244, 206)), caixa);
            TextoQuebrado(texto, _pequena, new XRect(Margem + 6, _y + 5, Largura - 12, 28), 8.5);
            _y += 34;
        }

        // -------------------------------------------------------------- primitivas

        private void Secao(string titulo)
        {
            _y += 3;
            G.DrawString(titulo, _secao, XBrushes.Black, new XRect(Margem, _y, Largura, 8), XStringFormats.TopLeft);
            _y += 8.5;
        }

        private void Linha(double h, params (string legenda, string valor, double largura, bool direita)[] campos)
        {
            var x = Margem;
            foreach (var (legenda, valor, largura, direita) in campos)
            {
                Campo(x, _y, largura, h, legenda, valor, direita: direita);
                x += largura;
            }
            _y += h;
        }

        private void Caixa(double x, double y, double w, double h) => G.DrawRectangle(_caneta, x, y, w, h);

        private void Campo(double x, double y, double w, double h, string legenda, string valor,
            bool negrito = false, bool centralizado = false, bool direita = false)
        {
            Caixa(x, y, w, h);
            G.DrawString(Cortar(legenda, _legenda, w - 4), _legenda, XBrushes.Black, new XRect(x + 2, y + 1.5, w - 4, 6), XStringFormats.TopLeft);
            var fonte = negrito ? _valorNegrito : _valor;
            var formato = centralizado ? XStringFormats.BottomCenter : direita ? XStringFormats.BottomRight : XStringFormats.BottomLeft;
            G.DrawString(Cortar(valor ?? "", fonte, w - 5), fonte, XBrushes.Black, new XRect(x + 2.5, y, w - 5, h - 2.5), formato);
        }

        private void Centro(string texto, XFont fonte, double x, double y, double w, double h) =>
            G.DrawString(Cortar(texto, fonte, w - 4), fonte, XBrushes.Black, new XRect(x, y, w, h), XStringFormats.Center);

        /// <summary>Escreve texto com quebra de linha dentro do retângulo; devolve o y após a última linha.</summary>
        private double TextoQuebrado(string texto, XFont fonte, XRect area, double alturaLinha, bool centralizado = false)
        {
            var y = area.Y;
            foreach (var linha in Quebrar(texto, fonte, area.Width))
            {
                if (y + alturaLinha > area.Bottom + 0.5) break;
                G.DrawString(linha, fonte, XBrushes.Black, new XRect(area.X, y, area.Width, alturaLinha),
                    centralizado ? XStringFormats.TopCenter : XStringFormats.TopLeft);
                y += alturaLinha;
            }
            return y;
        }

        private List<string> Quebrar(string texto, XFont fonte, double largura)
        {
            var linhas = new List<string>();
            if (string.IsNullOrWhiteSpace(texto)) return linhas;
            foreach (var paragrafo in texto.Replace("\r", "").Split('\n', ';'))
            {
                var atual = "";
                foreach (var palavra in paragrafo.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var tentativa = atual.Length == 0 ? palavra : atual + " " + palavra;
                    if (G.MeasureString(tentativa, fonte).Width <= largura)
                    {
                        atual = tentativa;
                        continue;
                    }
                    if (atual.Length > 0) linhas.Add(atual);
                    atual = palavra;
                    while (G.MeasureString(atual, fonte).Width > largura && atual.Length > 1)
                    {
                        var n = atual.Length - 1;
                        while (n > 1 && G.MeasureString(atual[..n], fonte).Width > largura) n--;
                        linhas.Add(atual[..n]);
                        atual = atual[n..];
                    }
                }
                if (atual.Length > 0) linhas.Add(atual);
            }
            return linhas;
        }

        private string Cortar(string texto, XFont fonte, double largura)
        {
            if (string.IsNullOrEmpty(texto) || G.MeasureString(texto, fonte).Width <= largura) return texto ?? "";
            var n = texto.Length;
            while (n > 1 && G.MeasureString(texto[..n] + "…", fonte).Width > largura) n--;
            return texto[..n] + "…";
        }

        private void CodigoDeBarras(string chave, double x, double y, double larguraMax, double altura)
        {
            if (chave.Length != 44 || !chave.All(char.IsAsciiDigit)) return;
            var larguras = Code128C.Codificar(chave);
            var modulos = larguras.Sum();
            var modulo = Math.Min(1.0, larguraMax / modulos);
            var xx = x + (larguraMax - modulos * modulo) / 2;
            var barra = true;
            foreach (var l in larguras)
            {
                if (barra) G.DrawRectangle(XBrushes.Black, xx, y, l * modulo, altura);
                xx += l * modulo;
                barra = !barra;
            }
        }
    }
}

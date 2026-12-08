using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public sealed class ProcessadorLoteTests : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "baixador-testes-" + Guid.NewGuid().ToString("N"));

    public ProcessadorLoteTests()
    {
        LogService.PastaLogs = Path.Combine(_pasta, "logs");
    }

    public void Dispose()
    {
        try { Directory.Delete(_pasta, true); } catch { }
    }

    private static readonly string[] Chaves =
    {
        ChaveNFeValidatorTests.ComDv("4224011234567800019955001000000001100000000"),
        ChaveNFeValidatorTests.ComDv("4224011234567800019955001000000002100000000"),
        ChaveNFeValidatorTests.ComDv("4224011234567800019955001000000003100000000"),
    };

    private static List<ItemConsulta> Itens(string texto) =>
        EntradaChavesParser.Interpretar(texto).Itens.Select(e => new ItemConsulta(e)).ToList();

    private ProcessadorLote Criar(SefazFalsa sefaz, OrganizacaoSubpastas org = OrganizacaoSubpastas.Nenhuma,
        bool tentarCada = false, params string[] filiais) =>
        new(sefaz, new ArmazenamentoXmlService(_pasta, org), new OpcoesLote
        {
            CnpjInteressado = "12345678000195",
            CnpjsFiliais = filiais,
            TentarCadaCnpj = tentarCada,
            Intervalo = TimeSpan.FromSeconds(3),
        }, (_, _) => Task.CompletedTask);

    [Fact]
    public async Task Processar_GravaProcNFeResumoEEventos()
    {
        var sefaz = new SefazFalsa(
            Resp("138", ("procNFe_v4.00.xsd", "<nfeProc/>"), ("procEventoNFe_v1.00.xsd", "<ev1/>"), ("resEvento_v1.01.xsd", "<ev2/>")),
            Resp("138", ("resNFe_v1.01.xsd", "<resNFe/>")),
            Resp("137"));
        var itens = Itens(string.Join("\n", Chaves));

        var r = await Criar(sefaz, OrganizacaoSubpastas.PorCnpjEAnoMes).ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Equal(FimLote.Concluido, r.Fim);
        Assert.Equal(3, r.Consultas);
        var pasta = Path.Combine(_pasta, "12345678000195", "2024-01");
        Assert.Equal(StatusConsulta.XmlCompleto, itens[0].Status);
        Assert.Equal(Path.Combine(pasta, $"{Chaves[0]}-procNFe.xml"), itens[0].Arquivo);
        Assert.True(File.Exists(Path.Combine(pasta, $"{Chaves[0]}-evento-1.xml")));
        Assert.True(File.Exists(Path.Combine(pasta, $"{Chaves[0]}-evento-2.xml")));
        Assert.Equal(StatusConsulta.SoResumo, itens[1].Status);
        Assert.Equal("Só resumo: falta manifestação do destinatário", itens[1].Resultado);
        Assert.True(File.Exists(Path.Combine(pasta, $"{Chaves[1]}-resumo.xml")));
        Assert.Equal(StatusConsulta.NaoLocalizado, itens[2].Status);
    }

    [Fact]
    public async Task Processar_656_InterrompeEMantemPendentes()
    {
        var sefaz = new SefazFalsa(Resp("137"), Resp("656", xMotivo: "Rejeicao: Consumo Indevido"));
        var itens = Itens(string.Join("\n", Chaves));

        var r = await Criar(sefaz).ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Equal(FimLote.ConsumoIndevido, r.Fim);
        Assert.Equal(2, sefaz.Chamadas.Count);
        Assert.Equal(StatusConsulta.NaoLocalizado, itens[0].Status);
        Assert.Equal(StatusConsulta.Pendente, itens[1].Status);
        Assert.Equal(StatusConsulta.Pendente, itens[2].Status);

        // Retomar: só as pendentes são consultadas.
        var sefaz2 = new SefazFalsa(Resp("137"), Resp("137"));
        await Criar(sefaz2).ProcessarAsync(itens, null, CancellationToken.None);
        Assert.Equal(new[] { Chaves[1], Chaves[2] }, sefaz2.Chamadas.Select(c => c.chave));
    }

    [Fact]
    public async Task Processar_JaBaixado_NaoConsulta()
    {
        Directory.CreateDirectory(Path.Combine(_pasta, "sub"));
        File.WriteAllText(Path.Combine(_pasta, "sub", $"{Chaves[0]}-procNFe.xml"), "<nfeProc/>");
        var sefaz = new SefazFalsa(Resp("137"));
        var itens = Itens($"{Chaves[0]}\n{Chaves[1]}");

        await Criar(sefaz).ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Equal(StatusConsulta.JaBaixado, itens[0].Status);
        Assert.Equal("Já baixado", itens[0].Resultado);
        Assert.Single(sefaz.Chamadas);
    }

    [Fact]
    public async Task Processar_ErroDeRede_RegistraESegue()
    {
        var sefaz = new SefazFalsa(new HttpRequestException("Nao foi possivel conectar"), Resp("137"));
        var itens = Itens($"{Chaves[0]}\n{Chaves[1]}");

        var r = await Criar(sefaz).ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Equal(FimLote.Concluido, r.Fim);
        Assert.Equal(StatusConsulta.Erro, itens[0].Status);
        Assert.Contains("conectar", itens[0].Resultado);
        Assert.Equal(StatusConsulta.NaoLocalizado, itens[1].Status);
    }

    [Fact]
    public async Task Processar_TentarCadaCnpj_ParaNoPrimeiroQueEncontra()
    {
        var sefaz = new SefazFalsa(Resp("137"), Resp("138", ("procNFe_v4.00.xsd", "<nfeProc/>")));
        var itens = Itens(Chaves[0]);

        await Criar(sefaz, tentarCada: true, filiais: new[] { "12345678000276", "12345678000357" })
            .ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Equal(new[] { "12345678000195", "12345678000276" }, sefaz.Chamadas.Select(c => c.cnpj));
        Assert.Equal("12345678000276", itens[0].CnpjConsultado);
        Assert.Equal(StatusConsulta.XmlCompleto, itens[0].Status);
    }

    [Fact]
    public async Task Processar_CnpjDaLinha_TemPrioridade()
    {
        var sefaz = new SefazFalsa(Resp("137"));
        var itens = Itens($"{Chaves[0]}\t98765432000198");

        await Criar(sefaz, tentarCada: true, filiais: "12345678000276").ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Equal(new[] { "98765432000198" }, sefaz.Chamadas.Select(c => c.cnpj));
    }

    [Fact]
    public async Task Processar_Cancelado_MantemPendentes()
    {
        using var cts = new CancellationTokenSource();
        var sefaz = new SefazFalsa(Resp("137")) { AoConsultar = () => cts.Cancel() };
        var itens = Itens(string.Join("\n", Chaves));

        var r = await Criar(sefaz).ProcessarAsync(itens, null, cts.Token);

        Assert.Equal(FimLote.Cancelado, r.Fim);
        Assert.Equal(StatusConsulta.NaoLocalizado, itens[0].Status);
        Assert.All(itens.Skip(1), i => Assert.Equal(StatusConsulta.Pendente, i.Status));
    }

    [Fact]
    public async Task Processar_RespeitaIntervaloEntreConsultas()
    {
        var esperas = new List<TimeSpan>();
        var sefaz = new SefazFalsa(Resp("137"), Resp("137"));
        var proc = new ProcessadorLote(sefaz, new ArmazenamentoXmlService(_pasta, OrganizacaoSubpastas.Nenhuma),
            new OpcoesLote { CnpjInteressado = "12345678000195", Intervalo = TimeSpan.FromSeconds(3) },
            (t, _) => { esperas.Add(t); return Task.CompletedTask; });

        await proc.ProcessarAsync(Itens($"{Chaves[0]}\n{Chaves[1]}"), null, CancellationToken.None);

        var espera = Assert.Single(esperas); // nenhuma antes da 1ª consulta, uma antes da 2ª
        Assert.InRange(espera.TotalSeconds, 2.5, 3.0);
    }

    [Fact]
    public async Task Processar_Nfce_NaoConsulta()
    {
        var nfce = ChaveNFeValidatorTests.ComDv("4224011234567800019965001000000001100000000");
        var sefaz = new SefazFalsa();
        var itens = Itens(nfce);

        await Criar(sefaz).ProcessarAsync(itens, null, CancellationToken.None);

        Assert.Empty(sefaz.Chamadas);
        Assert.Equal(StatusConsulta.Erro, itens[0].Status);
        Assert.Contains("NFC-e", itens[0].Resultado);
    }

    private static RespostaDistribuicao Resp(string cStat, params (string schema, string xml)[] docs) =>
        Resp(cStat, cStat == "138" ? "Documento localizado" : "Nenhum documento localizado", docs);

    private static RespostaDistribuicao Resp(string cStat, string xMotivo, params (string schema, string xml)[] docs) => new()
    {
        CStat = cStat,
        XMotivo = xMotivo,
        Documentos = docs.Select((d, i) => new DocumentoDistribuido((i + 1).ToString(), d.schema, d.xml)).ToList(),
    };

    private sealed class SefazFalsa(params object[] respostas) : ISefazDistribuicaoService
    {
        private int _i;
        public List<(string chave, string cnpj)> Chamadas { get; } = new();
        public Action? AoConsultar { get; init; }

        public Task<RespostaDistribuicao> ConsultarChaveAsync(string chave, string cnpj, CancellationToken ct)
        {
            Chamadas.Add((chave, cnpj));
            AoConsultar?.Invoke();
            var r = respostas[Math.Min(_i++, respostas.Length - 1)];
            return r is Exception ex ? Task.FromException<RespostaDistribuicao>(ex) : Task.FromResult((RespostaDistribuicao)r);
        }
    }
}

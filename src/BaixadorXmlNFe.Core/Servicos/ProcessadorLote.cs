using System.Diagnostics;
using System.Net.Http;
using System.Security.Authentication;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

public sealed class OpcoesLote
{
    public string CnpjInteressado { get; init; } = "";
    public IReadOnlyList<string> CnpjsFiliais { get; init; } = Array.Empty<string>();
    public bool TentarCadaCnpj { get; init; }
    public TimeSpan Intervalo { get; init; } = TimeSpan.FromSeconds(3);
}

public enum FimLote
{
    Concluido,
    Cancelado,
    ConsumoIndevido,
}

public sealed record ResultadoLote(FimLote Fim, int Consultas, int Processados, string Mensagem);

/// <summary>Andamento do lote, para a barra de progresso e a barra de status.</summary>
public sealed record ProgressoLote(int Indice, int Processados, int Total, string Mensagem);

/// <summary>
/// Consulta as chaves pendentes uma por vez, respeitando o intervalo configurado.
/// Erros de rede, timeout ou certificado ficam registrados na linha e o lote segue para a próxima chave.
/// O cStat 656 (consumo indevido) interrompe o lote e mantém as restantes como "Pendente".
/// </summary>
/// <remarks>
/// Os itens são alterados no contexto de quem chamou (não há ConfigureAwait(false) aqui de propósito),
/// para que a grade da interface possa ser atualizada com segurança.
/// </remarks>
public sealed class ProcessadorLote
{
    private readonly ISefazDistribuicaoService _sefaz;
    private readonly ArmazenamentoXmlService _armazenamento;
    private readonly OpcoesLote _opcoes;
    private readonly Func<TimeSpan, CancellationToken, Task> _aguardar;
    private long? _ultimaConsultaTicks;

    public ProcessadorLote(ISefazDistribuicaoService sefaz, ArmazenamentoXmlService armazenamento, OpcoesLote opcoes,
        Func<TimeSpan, CancellationToken, Task>? aguardar = null)
    {
        _sefaz = sefaz;
        _armazenamento = armazenamento;
        _opcoes = opcoes;
        _aguardar = aguardar ?? Task.Delay;
    }

    public async Task<ResultadoLote> ProcessarAsync(IList<ItemConsulta> itens, IProgress<ProgressoLote>? progresso,
        CancellationToken ct)
    {
        var pendentes = Enumerable.Range(0, itens.Count).Where(i => itens[i].Status == StatusConsulta.Pendente).ToList();
        var jaBaixados = _armazenamento.IndexarJaBaixados();
        var consultas = 0;
        var processados = 0;

        LogService.Registrar($"Lote iniciado: {pendentes.Count} chave(s) pendente(s).");

        foreach (var indice in pendentes)
        {
            var item = itens[indice];
            if (ct.IsCancellationRequested)
                return Encerrar(FimLote.Cancelado, "Cancelado pelo usuário. As chaves restantes ficaram pendentes.");

            item.Status = StatusConsulta.Consultando;
            item.Resultado = "Consultando...";
            progresso?.Report(new ProgressoLote(indice, processados, pendentes.Count,
                $"Consultando {processados + 1} de {pendentes.Count}: {item.Chave}"));

            var desfecho = await ProcessarItemAsync(item, jaBaixados, ct);
            consultas += desfecho.Consultas;

            if (desfecho.Fim == FimLote.Cancelado)
            {
                item.MarcarPendente("Pendente (cancelado)");
                progresso?.Report(new ProgressoLote(indice, processados, pendentes.Count, "Cancelado."));
                return Encerrar(FimLote.Cancelado, "Cancelado pelo usuário. As chaves restantes ficaram pendentes.");
            }

            if (desfecho.Fim == FimLote.ConsumoIndevido)
            {
                progresso?.Report(new ProgressoLote(indice, processados, pendentes.Count, "Consumo indevido (656)."));
                return Encerrar(FimLote.ConsumoIndevido,
                    "A SEFAZ informou consumo indevido (cStat 656). Aguarde cerca de 1 hora e use \"Retomar pendentes\".");
            }

            processados++;
            progresso?.Report(new ProgressoLote(indice, processados, pendentes.Count,
                $"{processados} de {pendentes.Count} processada(s)."));
        }

        return Encerrar(FimLote.Concluido, $"Concluído: {processados} chave(s) processada(s), {consultas} consulta(s) à SEFAZ.");

        ResultadoLote Encerrar(FimLote fim, string mensagem)
        {
            LogService.Registrar($"Lote encerrado ({fim}): {mensagem}");
            return new ResultadoLote(fim, consultas, processados, mensagem);
        }
    }

    private async Task<(FimLote? Fim, int Consultas)> ProcessarItemAsync(ItemConsulta item,
        Dictionary<string, string> jaBaixados, CancellationToken ct)
    {
        var chave = item.Entrada.Validacao.Chave!;
        var consultas = 0;

        if (!chave.EhNFe)
        {
            item.Status = StatusConsulta.Erro;
            item.Resultado = chave.EhNFCe
                ? "NFC-e (modelo 65) não é atendida pela Distribuição DF-e"
                : $"Modelo {chave.Modelo} não é atendido pela Distribuição DF-e";
            return (null, 0);
        }

        if (jaBaixados.TryGetValue(chave.Chave, out var existente))
        {
            item.Status = StatusConsulta.JaBaixado;
            item.Resultado = "Já baixado";
            item.Arquivo = existente;
            return (null, 0);
        }

        var candidatos = CnpjsCandidatos(item);
        if (candidatos.Count == 0)
        {
            item.Status = StatusConsulta.Erro;
            item.Resultado = "Sem CNPJ para consultar: informe o CNPJ do interessado nas Configurações";
            return (null, 0);
        }

        for (var t = 0; t < candidatos.Count; t++)
        {
            var cnpj = candidatos[t];
            RespostaDistribuicao resposta;
            try
            {
                await RespeitarIntervaloAsync(ct);
                item.CnpjConsultado = cnpj;
                consultas++;
                resposta = await _sefaz.ConsultarChaveAsync(chave.Chave, cnpj, ct);
                _ultimaConsultaTicks = Stopwatch.GetTimestamp();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return (FimLote.Cancelado, consultas);
            }
            catch (Exception ex)
            {
                _ultimaConsultaTicks = Stopwatch.GetTimestamp();
                item.Status = StatusConsulta.Erro;
                item.CStat = "";
                item.Motivo = "";
                item.Resultado = "Erro: " + DescreverErro(ex);
                LogService.Registrar($"{chave.Chave} / CNPJ {cnpj}: erro na consulta", ex);
                return (null, consultas);
            }

            item.CStat = resposta.CStat;
            item.Motivo = resposta.XMotivo;
            LogService.Registrar($"{chave.Chave} / CNPJ {cnpj}: cStat {resposta.CStat} - {resposta.XMotivo} ({resposta.Documentos.Count} doc.)");

            if (resposta.ConsumoIndevido)
            {
                item.MarcarPendente("Pendente: consumo indevido (656), aguarde ~1 hora");
                return (FimLote.ConsumoIndevido, consultas);
            }

            if (resposta.DocumentoLocalizado)
            {
                await GravarAsync(item, chave, cnpj, resposta, jaBaixados, ct);
                return (null, consultas);
            }

            if (resposta.NenhumDocumento)
            {
                item.Status = StatusConsulta.NaoLocalizado;
                item.Resultado = candidatos.Count > 1
                    ? $"Nenhum documento localizado ({t + 1} de {candidatos.Count} CNPJ tentados)"
                    : "Nenhum documento localizado";
            }
            else
            {
                item.Status = StatusConsulta.Erro;
                item.Resultado = $"Rejeição {resposta.CStat}: {resposta.XMotivo}";
            }
        }

        return (null, consultas);
    }

    private async Task GravarAsync(ItemConsulta item, ChaveNFe chave, string cnpj, RespostaDistribuicao resposta,
        Dictionary<string, string> jaBaixados, CancellationToken ct)
    {
        try
        {
            var gravado = await _armazenamento.GravarAsync(chave, cnpj, resposta.Documentos, CancellationToken.None);
            if (gravado.ProcNFe is not null)
            {
                item.Status = StatusConsulta.XmlCompleto;
                item.Resultado = "XML completo baixado";
                item.Arquivo = gravado.ProcNFe;
                jaBaixados[chave.Chave] = gravado.ProcNFe;
            }
            else if (gravado.Resumo is not null)
            {
                item.Status = StatusConsulta.SoResumo;
                item.Resultado = "Só resumo: falta manifestação do destinatário";
                item.Arquivo = gravado.Resumo;
            }
            else if (gravado.Eventos.Count > 0)
            {
                item.Status = StatusConsulta.SoEventos;
                item.Resultado = $"Somente evento(s): {gravado.Eventos.Count}";
                item.Arquivo = gravado.Eventos[0];
            }
            else
            {
                item.Status = StatusConsulta.Erro;
                item.Resultado = "Documento localizado, mas nenhum XML reconhecido na resposta";
            }

            if (gravado.Eventos.Count > 0 && item.Status is StatusConsulta.XmlCompleto or StatusConsulta.SoResumo)
                item.Resultado += $" (+{gravado.Eventos.Count} evento(s))";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            item.Status = StatusConsulta.Erro;
            item.Resultado = "Falha ao gravar o XML: " + ex.Message;
            LogService.Registrar($"{chave.Chave}: falha ao gravar", ex);
        }
    }

    internal List<string> CnpjsCandidatos(ItemConsulta item)
    {
        if (!string.IsNullOrEmpty(item.Entrada.CnpjDestinatario))
            return new List<string> { item.Entrada.CnpjDestinatario };

        var lista = new List<string>();
        if (_opcoes.CnpjInteressado.Length == 14) lista.Add(_opcoes.CnpjInteressado);
        if (_opcoes.TentarCadaCnpj || lista.Count == 0)
        {
            foreach (var f in _opcoes.CnpjsFiliais)
            {
                if (f.Length == 14 && !lista.Contains(f)) lista.Add(f);
                if (!_opcoes.TentarCadaCnpj && lista.Count > 0) break;
            }
        }
        return lista;
    }

    private async Task RespeitarIntervaloAsync(CancellationToken ct)
    {
        if (_ultimaConsultaTicks is null) return;
        var decorrido = Stopwatch.GetElapsedTime(_ultimaConsultaTicks.Value);
        var falta = _opcoes.Intervalo - decorrido;
        if (falta > TimeSpan.Zero) await _aguardar(falta, ct);
    }

    public static string DescreverErro(Exception ex)
    {
        if (ex is TaskCanceledException or TimeoutException)
            return "tempo de espera esgotado (timeout)";

        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is AuthenticationException)
                return "falha na conexão segura/certificado: " + e.Message;
            if (e is System.Security.Cryptography.CryptographicException)
                return "falha no certificado: " + e.Message;
        }

        var mensagens = new List<string>();
        for (var e = ex; e is not null && mensagens.Count < 3; e = e.InnerException)
            if (!mensagens.Contains(e.Message)) mensagens.Add(e.Message);
        return string.Join(" → ", mensagens);
    }
}

using System.Text;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Define onde e com que nome os XML são gravados.</summary>
public sealed class ArmazenamentoXmlService
{
    private static readonly UTF8Encoding Utf8SemBom = new(false);
    private readonly string _pastaRaiz;
    private readonly OrganizacaoSubpastas _organizacao;

    public ArmazenamentoXmlService(string pastaRaiz, OrganizacaoSubpastas organizacao)
    {
        _pastaRaiz = pastaRaiz;
        _organizacao = organizacao;
    }

    public string PastaRaiz => _pastaRaiz;

    public static string NomeProcNFe(string chave) => $"{chave}-procNFe.xml";
    public static string NomeResumo(string chave) => $"{chave}-resumo.xml";
    public static string NomeEvento(string chave, int n) => $"{chave}-evento-{n}.xml";

    /// <summary>Pasta de destino conforme a organização: raiz, raiz\CNPJ ou raiz\CNPJ\AAAA-MM.</summary>
    public string Pasta(ChaveNFe chave, string cnpjDestinatario) => _organizacao switch
    {
        OrganizacaoSubpastas.PorCnpjDestinatario => Path.Combine(_pastaRaiz, cnpjDestinatario),
        OrganizacaoSubpastas.PorCnpjEAnoMes => Path.Combine(_pastaRaiz, cnpjDestinatario, chave.EmissaoAnoMes),
        _ => _pastaRaiz,
    };

    /// <summary>
    /// Índice dos XML completos já existentes em qualquer subpasta da raiz (chave → caminho),
    /// para pular consultas desnecessárias.
    /// </summary>
    public Dictionary<string, string> IndexarJaBaixados()
    {
        var indice = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!Directory.Exists(_pastaRaiz)) return indice;
        try
        {
            var opcoes = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            foreach (var arq in Directory.EnumerateFiles(_pastaRaiz, "*-procNFe.xml", opcoes))
            {
                var nome = Path.GetFileName(arq);
                var chave = nome[..^"-procNFe.xml".Length];
                if (chave.Length == 44) indice.TryAdd(chave, arq);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogService.Registrar("Falha ao indexar XML existentes", ex);
        }
        return indice;
    }

    /// <summary>Grava os documentos devolvidos. Retorna os caminhos gravados por tipo.</summary>
    public async Task<ResultadoGravacao> GravarAsync(ChaveNFe chave, string cnpjDestinatario,
        IReadOnlyList<DocumentoDistribuido> documentos, CancellationToken ct)
    {
        var pasta = Pasta(chave, cnpjDestinatario);
        Directory.CreateDirectory(pasta);
        var resultado = new ResultadoGravacao();
        var nEvento = 0;

        foreach (var doc in documentos)
        {
            string? nome = doc.Tipo switch
            {
                TipoDocumentoDistribuido.ProcNFe => NomeProcNFe(chave.Chave),
                TipoDocumentoDistribuido.ResumoNFe => NomeResumo(chave.Chave),
                TipoDocumentoDistribuido.Evento => NomeEvento(chave.Chave, ++nEvento),
                _ => null,
            };
            if (nome is null)
            {
                LogService.Registrar($"{chave.Chave}: documento com schema desconhecido '{doc.Schema}' ignorado.");
                continue;
            }

            var caminho = Path.Combine(pasta, nome);
            await File.WriteAllTextAsync(caminho, doc.Xml, Utf8SemBom, ct).ConfigureAwait(false);

            switch (doc.Tipo)
            {
                case TipoDocumentoDistribuido.ProcNFe: resultado.ProcNFe = caminho; break;
                case TipoDocumentoDistribuido.ResumoNFe: resultado.Resumo = caminho; break;
                case TipoDocumentoDistribuido.Evento: resultado.Eventos.Add(caminho); break;
            }
        }
        return resultado;
    }
}

public sealed class ResultadoGravacao
{
    public string? ProcNFe { get; set; }
    public string? Resumo { get; set; }
    public List<string> Eventos { get; } = new();
}

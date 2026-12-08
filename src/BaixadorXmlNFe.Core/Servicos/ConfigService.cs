using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Lê e grava %AppData%\BaixadorXmlNFe\config.json.</summary>
public sealed class ConfigService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly byte[] EntropiaDpapi = Encoding.UTF8.GetBytes("BaixadorXmlNFe/senha-pfx/v1");

    public ConfigService(string? pastaDados = null)
    {
        PastaDados = pastaDados ?? PastaDadosPadrao;
    }

    public static string PastaDadosPadrao =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BaixadorXmlNFe");

    public string PastaDados { get; }
    public string CaminhoConfig => Path.Combine(PastaDados, "config.json");

    public Configuracoes Carregar()
    {
        Configuracoes cfg;
        try
        {
            cfg = File.Exists(CaminhoConfig)
                ? JsonSerializer.Deserialize<Configuracoes>(File.ReadAllText(CaminhoConfig), Json) ?? new Configuracoes()
                : new Configuracoes();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            LogService.Registrar("Configuração ilegível, usando valores padrão: " + ex.Message);
            cfg = new Configuracoes();
        }
        cfg.Normalizar();
        return cfg;
    }

    public void Salvar(Configuracoes cfg)
    {
        cfg.Normalizar();
        Directory.CreateDirectory(PastaDados);
        var temp = CaminhoConfig + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(cfg, Json), new UTF8Encoding(false));
        File.Move(temp, CaminhoConfig, overwrite: true);
    }

    /// <summary>Criptografa a senha com DPAPI (escopo CurrentUser) e devolve em Base64.</summary>
    [SupportedOSPlatform("windows")]
    public static string ProtegerSenha(string senha)
    {
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(senha), EntropiaDpapi, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>Descriptografa a senha protegida; devolve null se não for possível (outro usuário/PC).</summary>
    [SupportedOSPlatform("windows")]
    public static string? RecuperarSenha(string? protegida)
    {
        if (string.IsNullOrEmpty(protegida)) return null;
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(protegida), EntropiaDpapi, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }
}

using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Carrega certificados A1 (.pfx/.p12 ou repositório do Windows) e extrai os dados ICP-Brasil.</summary>
public static partial class CertificadoService
{
    /// <summary>OID ICP-Brasil do CNPJ da pessoa jurídica (otherName do Subject Alternative Name).</summary>
    public const string OidCnpjIcpBrasil = "2.16.76.1.3.3";

    private const string OidSubjectAltName = "2.5.29.17";

    [GeneratedRegex(@"(?<!\d)(\d{14})(?!\d)")]
    private static partial Regex Regex14Digitos();

    /// <summary>Carrega um arquivo .pfx/.p12. Lança <see cref="CryptographicException"/> se a senha estiver errada.</summary>
    public static X509Certificate2 CarregarPfx(string caminho, string? senha)
    {
        if (string.IsNullOrWhiteSpace(caminho) || !File.Exists(caminho))
            throw new FileNotFoundException("Arquivo do certificado não encontrado.", caminho);

        // UserKeySet: a chave fica disponível ao SChannel na autenticação TLS mútua
        // (EphemeralKeySet não funciona como certificado de cliente no Windows).
        var cert = new X509Certificate2(caminho, senha, X509KeyStorageFlags.UserKeySet);
        if (!cert.HasPrivateKey)
        {
            cert.Dispose();
            throw new CryptographicException("O arquivo não contém a chave privada do certificado.");
        }
        return cert;
    }

    /// <summary>Lista os certificados com chave privada de CurrentUser\My e, se acessível, LocalMachine\My.</summary>
    public static List<CertificadoInfo> ListarInstalados()
    {
        var lista = new List<CertificadoInfo>();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var local in new[] { StoreLocation.CurrentUser, StoreLocation.LocalMachine })
        {
            try
            {
                using var store = new X509Store(StoreName.My, local);
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                foreach (var cert in store.Certificates)
                {
                    using (cert)
                    {
                        if (!cert.HasPrivateKey || !vistos.Add(cert.Thumbprint)) continue;
                        lista.Add(ObterInfo(cert, local));
                    }
                }
            }
            catch (Exception ex) when (ex is CryptographicException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                // Repositório inexistente ou sem permissão (comum em LocalMachine): ignora.
            }
        }

        return lista.OrderBy(c => c.Vencido).ThenBy(c => c.Titular, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Procura pelo thumbprint em CurrentUser\My e depois em LocalMachine\My.</summary>
    public static X509Certificate2 ObterPorThumbprint(string thumbprint)
    {
        var tp = (thumbprint ?? "").Replace(" ", "").Trim();
        if (tp.Length == 0)
            throw new InvalidOperationException("Nenhum certificado do Windows foi selecionado nas Configurações.");

        foreach (var local in new[] { StoreLocation.CurrentUser, StoreLocation.LocalMachine })
        {
            try
            {
                using var store = new X509Store(StoreName.My, local);
                store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                var achados = store.Certificates.Find(X509FindType.FindByThumbprint, tp, validOnly: false);
                var cert = achados.FirstOrDefault(c => c.HasPrivateKey);
                foreach (var outro in achados) if (!ReferenceEquals(outro, cert)) outro.Dispose();
                if (cert is not null) return cert;
            }
            catch (Exception ex) when (ex is CryptographicException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
            }
        }

        throw new InvalidOperationException(
            $"Certificado com thumbprint {tp} não encontrado (ou sem chave privada) no repositório do Windows.");
    }

    public static CertificadoInfo ObterInfo(X509Certificate2 cert, StoreLocation? local = null) => new(
        Titular: NomeComum(cert.Subject) ?? cert.Subject,
        Cnpj: ExtrairCnpj(cert),
        Emissor: NomeComum(cert.Issuer) ?? cert.Issuer,
        ValidoDe: cert.NotBefore,
        ValidoAte: cert.NotAfter,
        Thumbprint: cert.Thumbprint,
        Local: local,
        TemChavePrivada: cert.HasPrivateKey);

    /// <summary>
    /// Extrai o CNPJ do certificado ICP-Brasil: primeiro do otherName 2.16.76.1.3.3 do Subject Alternative Name;
    /// se não houver, de um trecho "NOME:CNPJ" no CN.
    /// </summary>
    public static string? ExtrairCnpj(X509Certificate2 cert)
    {
        var ext = cert.Extensions.Cast<X509Extension>().FirstOrDefault(e => e.Oid?.Value == OidSubjectAltName);
        if (ext is not null)
        {
            try
            {
                var cnpj = ExtrairCnpjDoSan(ext.RawData);
                if (cnpj is not null) return cnpj;
            }
            catch (AsnContentException)
            {
            }
        }

        var cn = NomeComum(cert.Subject);
        if (cn is not null)
        {
            var idx = cn.LastIndexOf(':');
            var trecho = idx >= 0 ? cn[(idx + 1)..] : cn;
            var m = Regex14Digitos().Match(trecho);
            if (m.Success) return m.Groups[1].Value;
        }
        return null;
    }

    internal static string? ExtrairCnpjDoSan(byte[] rawSan)
    {
        var leitor = new AsnReader(rawSan, AsnEncodingRules.DER);
        var nomes = leitor.ReadSequence();
        var tagOtherName = new Asn1Tag(TagClass.ContextSpecific, 0, isConstructed: true);

        while (nomes.HasData)
        {
            var tag = nomes.PeekTag();
            if (!tag.HasSameClassAndValue(tagOtherName))
            {
                nomes.ReadEncodedValue();
                continue;
            }

            var otherName = nomes.ReadSequence(tagOtherName);
            var oid = otherName.ReadObjectIdentifier();
            var valor = otherName.ReadEncodedValue(); // [0] EXPLICIT { OCTET STRING | PrintableString | UTF8String ... }
            if (oid != OidCnpjIcpBrasil) continue;

            var texto = Encoding.Latin1.GetString(valor.Span);
            var m = Regex14Digitos().Match(texto);
            if (m.Success) return m.Groups[1].Value;
        }
        return null;
    }

    private static string? NomeComum(string distinguishedName)
    {
        foreach (var parte in DividirDn(distinguishedName))
        {
            var p = parte.Trim();
            if (p.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
                return p[3..].Trim().Trim('"');
        }
        return null;
    }

    private static IEnumerable<string> DividirDn(string dn)
    {
        var sb = new StringBuilder();
        var aspas = false;
        foreach (var ch in dn)
        {
            if (ch == '"') aspas = !aspas;
            if (ch == ',' && !aspas)
            {
                yield return sb.ToString();
                sb.Clear();
            }
            else sb.Append(ch);
        }
        if (sb.Length > 0) yield return sb.ToString();
    }
}

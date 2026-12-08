using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class CertificadoServiceTests
{
    [Fact]
    public void ExtrairCnpj_DoOtherNameIcpBrasil()
    {
        using var cert = CriarCertificado("CN=EMPRESA TESTE LTDA, O=ICP-Brasil", "12345678000195");
        Assert.Equal("12345678000195", CertificadoService.ExtrairCnpj(cert));
    }

    [Fact]
    public void ExtrairCnpj_DoCnQuandoNaoHaSan()
    {
        using var cert = CriarCertificado("CN=EMPRESA TESTE LTDA:12345678000195, O=ICP-Brasil", null);
        Assert.Equal("12345678000195", CertificadoService.ExtrairCnpj(cert));
    }

    [Fact]
    public void ObterInfo_PreencheCampos()
    {
        using var cert = CriarCertificado("CN=EMPRESA TESTE LTDA:12345678000195", "12345678000195");
        var info = CertificadoService.ObterInfo(cert);
        Assert.Equal("EMPRESA TESTE LTDA:12345678000195", info.Titular);
        Assert.Equal("12345678000195", info.Cnpj);
        Assert.True(info.TemChavePrivada);
        Assert.False(info.Vencido);
    }

    [Fact]
    public void CarregarPfx_SenhaErrada_Lanca()
    {
        using var cert = CriarCertificado("CN=X", null);
        var arquivo = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(arquivo, cert.Export(X509ContentType.Pfx, "certa"));
            using var ok = CertificadoService.CarregarPfx(arquivo, "certa");
            Assert.True(ok.HasPrivateKey);
            Assert.ThrowsAny<CryptographicException>(() => CertificadoService.CarregarPfx(arquivo, "errada"));
        }
        finally
        {
            File.Delete(arquivo);
        }
    }

    private static X509Certificate2 CriarCertificado(string subject, string? cnpjSan)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        if (cnpjSan is not null)
        {
            // SubjectAltName com otherName 2.16.76.1.3.3 = CNPJ (como nos certificados e-CNPJ)
            var w = new AsnWriter(AsnEncodingRules.DER);
            using (w.PushSequence())
            {
                using (w.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 0, true)))
                {
                    w.WriteObjectIdentifier("2.16.76.1.3.2");
                    using (w.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 0, true)))
                        w.WriteOctetString(Encoding.ASCII.GetBytes("FULANO RESPONSAVEL"));
                }
                using (w.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 0, true)))
                {
                    w.WriteObjectIdentifier("2.16.76.1.3.3");
                    using (w.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 0, true)))
                        w.WriteOctetString(Encoding.ASCII.GetBytes(cnpjSan));
                }
                w.WriteCharacterString(UniversalTagNumber.IA5String, "empresa@example.com", new Asn1Tag(TagClass.ContextSpecific, 1));
            }
            req.CertificateExtensions.Add(new X509Extension("2.5.29.17", w.Encode(), false));
        }
        var cert = req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(1));
        return cert;
    }
}

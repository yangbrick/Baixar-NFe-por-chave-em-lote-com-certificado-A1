using System.IO.Compression;
using System.Text;
using BaixadorXmlNFe.Core.Servicos;

namespace BaixadorXmlNFe.Tests;

public class DocZipDecoderTests
{
    [Fact]
    public void Descompactar_Base64Gzip_DevolveXmlUtf8()
    {
        const string xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><nfeProc><xNome>AÇÚCAR & CIA LTDA – São José</xNome></nfeProc>";
        byte[] gz;
        using (var ms = new MemoryStream())
        {
            using (var gzip = new GZipStream(ms, CompressionMode.Compress, leaveOpen: true))
                gzip.Write(Encoding.UTF8.GetBytes(xml));
            gz = ms.ToArray();
        }

        var resultado = DocZipDecoder.Descompactar(Convert.ToBase64String(gz));

        Assert.Equal(xml, resultado);
    }

    [Fact]
    public void Descompactar_RemoveBom()
    {
        var comBom = "﻿<resNFe/>";
        Assert.Equal("<resNFe/>", DocZipDecoder.Descompactar(DocZipDecoder.Compactar(comBom)));
    }

    [Fact]
    public void Compactar_EDescompactar_SaoInversos()
    {
        var xml = "<procEventoNFe versao=\"1.00\">" + new string('x', 10_000) + "</procEventoNFe>";
        Assert.Equal(xml, DocZipDecoder.Descompactar(DocZipDecoder.Compactar(xml)));
    }

    [Fact]
    public void Descompactar_ConteudoInvalido_Lanca()
    {
        Assert.Throws<FormatException>(() => DocZipDecoder.Descompactar("não é base64!"));
        Assert.ThrowsAny<InvalidDataException>(() => DocZipDecoder.Descompactar(Convert.ToBase64String(new byte[] { 1, 2, 3, 4 })));
        Assert.Throws<ArgumentException>(() => DocZipDecoder.Descompactar(" "));
    }
}

using System.IO.Compression;
using System.Text;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Decodifica o conteúdo de docZip: Base64 de um arquivo GZip com o XML.</summary>
public static class DocZipDecoder
{
    public static byte[] DescompactarBytes(string base64)
    {
        if (string.IsNullOrWhiteSpace(base64))
            throw new ArgumentException("docZip vazio.", nameof(base64));

        var compactado = Convert.FromBase64String(base64.Trim());
        using var entrada = new MemoryStream(compactado);
        using var gzip = new GZipStream(entrada, CompressionMode.Decompress);
        using var saida = new MemoryStream();
        gzip.CopyTo(saida);
        return saida.ToArray();
    }

    /// <summary>Descompacta e devolve o XML como texto (UTF-8, sem BOM).</summary>
    public static string Descompactar(string base64)
    {
        var bytes = DescompactarBytes(base64);
        var texto = Encoding.UTF8.GetString(bytes);
        return texto.Length > 0 && texto[0] == '﻿' ? texto[1..] : texto;
    }

    /// <summary>Operação inversa (útil para testes).</summary>
    public static string Compactar(string xml)
    {
        using var saida = new MemoryStream();
        using (var gzip = new GZipStream(saida, CompressionLevel.Optimal, leaveOpen: true))
        {
            var bytes = Encoding.UTF8.GetBytes(xml);
            gzip.Write(bytes, 0, bytes.Length);
        }
        return Convert.ToBase64String(saida.ToArray());
    }
}

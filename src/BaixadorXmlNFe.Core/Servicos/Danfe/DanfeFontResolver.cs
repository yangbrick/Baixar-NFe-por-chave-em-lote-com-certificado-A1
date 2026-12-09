using PdfSharp.Fonts;

namespace BaixadorXmlNFe.Core.Servicos.Danfe;

/// <summary>
/// Fornece ao PDFsharp a fonte Arial do Windows (ou Liberation Sans/DejaVu Sans em outros sistemas),
/// sem acessar a internet.
/// </summary>
internal sealed class DanfeFontResolver : IFontResolver
{
    public const string Familia = "DanfeSans";
    private const string FaceNormal = "DanfeSans#R";
    private const string FaceNegrito = "DanfeSans#B";

    private static readonly object Trava = new();
    private static bool _instalado;

    public static void Instalar()
    {
        lock (Trava)
        {
            if (_instalado) return;
            if (GlobalFontSettings.FontResolver is null)
                GlobalFontSettings.FontResolver = new DanfeFontResolver();
            _instalado = true;
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) =>
        new(bold ? FaceNegrito : FaceNormal);

    public byte[]? GetFont(string faceName)
    {
        var negrito = faceName == FaceNegrito;
        foreach (var caminho in Candidatos(negrito))
        {
            try
            {
                if (File.Exists(caminho)) return File.ReadAllBytes(caminho);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
        throw new FileNotFoundException("Nenhuma fonte TrueType disponível para gerar o PDF (procurei Arial, Liberation Sans e DejaVu Sans).");
    }

    private static IEnumerable<string> Candidatos(bool negrito)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (string.IsNullOrEmpty(windows))
            windows = Path.Combine(Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows", "Fonts");

        if (negrito)
        {
            yield return Path.Combine(windows, "arialbd.ttf");
            yield return Path.Combine(windows, "segoeuib.ttf");
            yield return "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf";
            yield return "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf";
            yield return "/Library/Fonts/Arial Bold.ttf";
            yield return "/System/Library/Fonts/Supplemental/Arial Bold.ttf";
        }
        yield return Path.Combine(windows, "arial.ttf");
        yield return Path.Combine(windows, "segoeui.ttf");
        yield return "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf";
        yield return "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf";
        yield return "/Library/Fonts/Arial.ttf";
        yield return "/System/Library/Fonts/Supplemental/Arial.ttf";
    }
}

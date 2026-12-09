namespace BaixadorXmlNFe.UI;

/// <summary>Ícone do programa (embutido), usado nas janelas.</summary>
internal static class IconeApp
{
    private static Icon? _icone;

    public static Icon? Obter()
    {
        if (_icone is not null) return _icone;
        try
        {
            using var s = typeof(IconeApp).Assembly.GetManifestResourceStream("BaixadorXmlNFe.app.ico");
            if (s is not null) _icone = new Icon(s);
        }
        catch (ArgumentException)
        {
        }
        return _icone;
    }
}

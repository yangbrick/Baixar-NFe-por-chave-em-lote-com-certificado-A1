namespace BaixadorXmlNFe.Core.Servicos;

public static class CnpjUtil
{
    /// <summary>Só dígitos; completa com zeros à esquerda quando o Excel os removeu (12 ou 13 dígitos).</summary>
    public static string Normalizar(string? texto)
    {
        var d = ChaveNFeValidator.SomenteDigitos(texto);
        return d.Length is 12 or 13 ? d.PadLeft(14, '0') : d;
    }

    public static bool Valido(string? cnpj)
    {
        var c = ChaveNFeValidator.SomenteDigitos(cnpj);
        if (c.Length != 14 || c.Distinct().Count() == 1) return false;
        return c[12] - '0' == Dv(c[..12]) && c[13] - '0' == Dv(c[..13]);

        static int Dv(string s)
        {
            int soma = 0, peso = 2;
            for (var i = s.Length - 1; i >= 0; i--)
            {
                soma += (s[i] - '0') * peso;
                peso = peso == 9 ? 2 : peso + 1;
            }
            var r = soma % 11;
            return r < 2 ? 0 : 11 - r;
        }
    }

    /// <summary>Raiz (8 primeiros dígitos) do CNPJ.</summary>
    public static string Raiz(string cnpj) => cnpj.Length >= 8 ? cnpj[..8] : cnpj;

    public static bool MesmaRaiz(string a, string b) =>
        a.Length == 14 && b.Length == 14 && Raiz(a) == Raiz(b);

    public static string Formatar(string? cnpj)
    {
        var c = ChaveNFeValidator.SomenteDigitos(cnpj);
        return c.Length == 14
            ? $"{c[..2]}.{c[2..5]}.{c[5..8]}/{c[8..12]}-{c[12..]}"
            : c;
    }
}

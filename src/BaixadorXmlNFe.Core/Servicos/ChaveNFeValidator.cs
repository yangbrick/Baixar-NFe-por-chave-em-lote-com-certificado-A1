using BaixadorXmlNFe.Core.Modelos;

namespace BaixadorXmlNFe.Core.Servicos;

/// <summary>Validação e decomposição da chave de acesso de 44 dígitos.</summary>
public static class ChaveNFeValidator
{
    public const int TamanhoChave = 44;

    /// <summary>Remove tudo que não for dígito (0-9).</summary>
    public static string SomenteDigitos(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        Span<char> buffer = texto.Length <= 256 ? stackalloc char[texto.Length] : new char[texto.Length];
        var n = 0;
        foreach (var ch in texto)
            if (ch is >= '0' and <= '9') buffer[n++] = ch;
        return new string(buffer[..n]);
    }

    /// <summary>
    /// Calcula o DV por módulo 11 sobre os 43 primeiros dígitos: pesos 2 a 9 da direita para a esquerda,
    /// resto = soma % 11, DV = 11 - resto; se der 10 ou 11, o DV é 0.
    /// </summary>
    public static int CalcularDigitoVerificador(string chave43)
    {
        if (chave43 is null || chave43.Length != TamanhoChave - 1 || !chave43.All(char.IsAsciiDigit))
            throw new ArgumentException("Informe exatamente os 43 primeiros dígitos da chave.", nameof(chave43));

        var soma = 0;
        var peso = 2;
        for (var i = chave43.Length - 1; i >= 0; i--)
        {
            soma += (chave43[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }
        var dv = 11 - (soma % 11);
        return dv >= 10 ? 0 : dv;
    }

    /// <summary>Valida a chave (o texto pode conter pontos, espaços etc.; só os dígitos são considerados).</summary>
    public static ResultadoValidacaoChave Validar(string? texto)
    {
        var digitado = texto ?? "";
        var chave = SomenteDigitos(digitado);

        if (chave.Length == 0)
            return Invalida(digitado, "chave vazia");
        if (chave.Length != TamanhoChave)
            return Invalida(digitado, $"tem {chave.Length} dígitos (deve ter 44)");

        var decomposta = Decompor(chave);

        if (UnidadeFederativa.SiglaPorCodigo(decomposta.CodigoUf) is null)
            return Invalida(digitado, $"código de UF {decomposta.CodigoUf} inexistente", decomposta);

        var mes = int.Parse(decomposta.AnoMes[2..]);
        if (mes is < 1 or > 12)
            return Invalida(digitado, $"mês de emissão {decomposta.AnoMes[2..]} inválido", decomposta);

        var dvEsperado = CalcularDigitoVerificador(chave[..43]);
        if (dvEsperado != chave[43] - '0')
            return Invalida(digitado, $"dígito verificador {chave[43]} incorreto (esperado {dvEsperado})", decomposta);

        return decomposta.Modelo switch
        {
            "55" => new ResultadoValidacaoChave(digitado, true, decomposta, null, null),
            "65" => new ResultadoValidacaoChave(digitado, true, decomposta, null,
                "NFC-e (modelo 65): a Distribuição DF-e não atende NFC-e"),
            _ => new ResultadoValidacaoChave(digitado, true, decomposta, null,
                $"modelo {decomposta.Modelo} não é NF-e (55)"),
        };
    }

    /// <summary>Decompõe uma chave de 44 dígitos (sem validar o DV).</summary>
    public static ChaveNFe Decompor(string chave44)
    {
        if (chave44 is null || chave44.Length != TamanhoChave || !chave44.All(char.IsAsciiDigit))
            throw new ArgumentException("A chave deve ter 44 dígitos.", nameof(chave44));

        return new ChaveNFe(
            Chave: chave44,
            CodigoUf: chave44.Substring(0, 2),
            AnoMes: chave44.Substring(2, 4),
            CnpjEmitente: chave44.Substring(6, 14),
            Modelo: chave44.Substring(20, 2),
            Serie: chave44.Substring(22, 3),
            Numero: chave44.Substring(25, 9),
            TipoEmissao: chave44.Substring(34, 1),
            CodigoNumerico: chave44.Substring(35, 8),
            DigitoVerificador: chave44.Substring(43, 1));
    }

    private static ResultadoValidacaoChave Invalida(string digitado, string erro, ChaveNFe? chave = null) =>
        new(digitado, false, chave, erro, null);
}

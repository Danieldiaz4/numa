using System.Globalization;

namespace Numa.Core.Services;

/// <summary>Resultado de <see cref="AmountParser.Parse"/>: el importe, o el motivo por el que no es válido.</summary>
public readonly record struct AmountParseResult(decimal? Amount, string? Error)
{
    public bool IsValid => Error is null;
}

/// <summary>
/// Interpreta importes tecleados a mano aceptando coma o punto como separador decimal,
/// porque el teclado numérico del móvil puede ofrecer cualquiera de los dos.
/// </summary>
/// <remarks>
/// Formato admitido: solo dígitos, separadores y, opcionalmente, "€" al principio o al final. Sin signos ni letras.
/// <list type="bullet">
/// <item>Con coma y punto, el último que aparece es el decimal y debe ser único ("1.234,56" o "1,234.56").</item>
/// <item>Con un solo tipo de separador, es decimal salvo que aparezca varias veces ("1.234.567") o sea un único punto
/// seguido de exactamente tres dígitos ("1.500" = 1500). Una única coma siempre es decimal, así que "1,500" se rechaza
/// por tener 3 decimales en vez de leerse como 1500.</item>
/// <item>El espacio solo vale como separador de miles ("1 500", "1 500,25").</item>
/// <item>Los separadores de miles deben estar en su sitio: un primer grupo de 1 a 3 cifras y el resto de 3
/// ("12,5012,50" se rechaza en vez de leerse como 12.501.250).</item>
/// <item>Como mucho <see cref="AmountRules.MaxDecimals"/> decimales. Un separador decimal final se ignora ("12," = 12),
/// para no marcar error mientras se teclea.</item>
/// </list>
/// </remarks>
public static class AmountParser
{
    /// <summary>Cifras enteras a partir de las que ni se intenta convertir (muy por encima de <see cref="AmountRules.Max"/>).</summary>
    private const int MaxIntegerDigits = 15;

    /// <summary>Solo comprueba el formato: no aplica el rango de <see cref="AmountRules"/> (ver <see cref="Parse"/>).</summary>
    public static bool TryParse(string? text, out decimal amount)
    {
        var error = TryParseFormat(text, out amount);
        return error is null;
    }

    /// <summary>
    /// Comprueba formato y rango (mayor que 0, o 0 si <paramref name="allowZero"/>, y hasta <see cref="AmountRules.Max"/>).
    /// Devuelve un mensaje breve para mostrar junto al campo si no es válido.
    /// </summary>
    public static AmountParseResult Parse(string? text, bool allowZero = false)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new(null, "Escribe un importe");
        if (TryParseFormat(text, out var amount) is { } formatError)
            return new(null, formatError);
        return AmountRules.Validate(amount, allowZero) is { } rangeError ? new(null, rangeError) : new(amount, null);
    }

    /// <summary>Devuelve null si el texto es un importe bien formado, o el motivo si no.</summary>
    private static string? TryParseFormat(string? text, out decimal amount)
    {
        const string malformed = "Importe no válido";
        amount = 0;
        if (text is null)
            return malformed;

        var s = text.Replace(' ', ' ').Replace(' ', ' ').Trim();
        if (s.StartsWith('€'))
            s = s[1..].TrimStart();
        else if (s.EndsWith('€'))
            s = s[..^1].TrimEnd();
        if (s.Length == 0 || s.Any(c => !char.IsAsciiDigit(c) && c is not (',' or '.' or ' ')))
            return malformed;

        var commas = s.Count(c => c == ',');
        var dots = s.Count(c => c == '.');
        var hasSpaces = s.Contains(' ');

        char? decimalSep;
        char? groupSep;
        if (commas > 0 && dots > 0)
        {
            if (hasSpaces)
                return malformed;
            decimalSep = s.LastIndexOf(',') > s.LastIndexOf('.') ? ',' : '.';
            groupSep = decimalSep == ',' ? '.' : ',';
            if ((decimalSep == ',' ? commas : dots) > 1)
                return malformed;
        }
        else if (commas > 0 || dots > 0)
        {
            var sep = commas > 0 ? ',' : '.';
            var count = Math.Max(commas, dots);
            var digitsBefore = s.IndexOf(sep);
            var digitsAfter = s.Length - s.LastIndexOf(sep) - 1;
            // Una sola coma es siempre decimal (es-ES): "12,501" es un error de tecleo, no 12.501.
            var isGrouping = !hasSpaces && (count > 1 || (sep == '.' && digitsAfter == 3 && digitsBefore is >= 1 and <= 3));
            if (isGrouping)
                (decimalSep, groupSep) = (null, sep);
            else if (count > 1)
                return malformed;
            else
                (decimalSep, groupSep) = (sep, hasSpaces ? ' ' : null);
        }
        else
        {
            (decimalSep, groupSep) = (null, hasSpaces ? ' ' : null);
        }

        var decimalIndex = decimalSep is char d ? s.IndexOf(d) : -1;
        var integerPart = decimalIndex >= 0 ? s[..decimalIndex] : s;
        var fraction = decimalIndex >= 0 ? s[(decimalIndex + 1)..] : "";

        if (!fraction.All(char.IsAsciiDigit))
            return malformed;
        if (fraction.Length > AmountRules.MaxDecimals)
            return "Como mucho 2 decimales";

        var integerDigits = integerPart;
        if (groupSep is char g && integerPart.Contains(g))
        {
            var groups = integerPart.Split(g);
            if (groups[0].Length is < 1 or > 3 || groups.Skip(1).Any(group => group.Length != 3))
                return malformed;
            integerDigits = string.Concat(groups);
        }
        if (!integerDigits.All(char.IsAsciiDigit) || (integerDigits.Length == 0 && fraction.Length == 0))
            return malformed;
        if (integerDigits.Length > MaxIntegerDigits)
            return "El importe máximo es 1.000.000 €";

        var normalized = (integerDigits.Length == 0 ? "0" : integerDigits) + (fraction.Length > 0 ? "." + fraction : "");
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
            ? null
            : malformed;
    }
}

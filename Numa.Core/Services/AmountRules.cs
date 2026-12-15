namespace Numa.Core.Services;

/// <summary>
/// Reglas comunes a todos los importes (gastos, recurrentes, presupuesto y límites por categoría).
/// </summary>
/// <remarks>
/// El máximo de 1.000.000 € es un tope de cordura para una app de gastos personales: ningún gasto ni presupuesto
/// mensual razonable lo alcanza, y sí detecta errores de tecleo (p. ej. "12,5012,50" leído como 12.501.250 €).
/// Los céntimos son la unidad mínima: <see cref="AmountParser"/> rechaza más de 2 decimales al teclear
/// y los servicios redondean a 2 al guardar.
/// </remarks>
public static class AmountRules
{
    /// <summary>Importe máximo admitido, incluido.</summary>
    public const decimal Max = 1_000_000m;

    /// <summary>Decimales admitidos (céntimos).</summary>
    public const int MaxDecimals = 2;

    /// <summary>
    /// Motivo por el que el importe no es válido, o null si lo es. Con <paramref name="allowZero"/> se admite 0
    /// (el presupuesto del mes puede ser 0); si no, debe ser mayor que 0.
    /// </summary>
    public static string? Validate(decimal amount, bool allowZero = false) => amount switch
    {
        < 0 => "El importe no puede ser negativo",
        0 when !allowZero => "El importe debe ser mayor que 0",
        > Max => "El importe máximo es 1.000.000 €",
        _ => null,
    };

    /// <summary>Lanza <see cref="ArgumentOutOfRangeException"/> si el importe no cumple <see cref="Validate"/>. No mira los decimales.</summary>
    public static void EnsureValid(decimal amount, bool allowZero, string paramName)
    {
        if (Validate(amount, allowZero) is { } error)
            throw new ArgumentOutOfRangeException(paramName, amount, error);
    }
}

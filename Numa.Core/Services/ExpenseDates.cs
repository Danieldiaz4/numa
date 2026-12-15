namespace Numa.Core.Services;

/// <summary>
/// Fechas admitidas en gastos y en el inicio de los recurrentes, para atajar errores como un año 0026 o 2206.
/// </summary>
/// <remarks>
/// Los servicios solo comprueban el intervalo fijo [<see cref="Min"/>, <see cref="Max"/>], porque no reciben el día
/// de hoy. Los formularios son más estrictos y no dejan elegir más allá de <see cref="LatestFor"/>: se puede
/// apuntar un gasto futuro (un pago ya previsto), pero no a años vista.
/// </remarks>
public static class ExpenseDates
{
    public static readonly DateOnly Min = new(2000, 1, 1);
    public static readonly DateOnly Max = new(2099, 12, 31);

    /// <summary>Años hacia delante que permiten los formularios.</summary>
    public const int MaxYearsAhead = 1;

    /// <summary>Última fecha que se puede elegir en un formulario: un año después de <paramref name="today"/>.</summary>
    public static DateOnly LatestFor(DateOnly today) => today.AddYears(MaxYearsAhead);

    public static bool IsValid(DateOnly date) => date >= Min && date <= Max;

    /// <summary>Lanza <see cref="ArgumentOutOfRangeException"/> si la fecha está fuera de [<see cref="Min"/>, <see cref="Max"/>].</summary>
    public static void EnsureValid(DateOnly date, string paramName)
    {
        if (!IsValid(date))
            throw new ArgumentOutOfRangeException(paramName, date, $"La fecha debe estar entre {Min:dd/MM/yyyy} y {Max:dd/MM/yyyy}.");
    }
}

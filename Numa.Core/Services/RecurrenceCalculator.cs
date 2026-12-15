using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Fechas de los gastos recurrentes. Cada ocurrencia se calcula desde la fecha de inicio y su índice
/// (inicio + n meses/semanas/años), nunca desde la ocurrencia anterior, para que los ajustes de fin de mes
/// no se acumulen: un mensual del 31 de enero cae el 28 (o 29) de febrero y vuelve al 31 de marzo,
/// y un anual del 29 de febrero cae el 28 de febrero en los años no bisiestos.
/// </summary>
public static class RecurrenceCalculator
{
    /// <summary>Ocurrencia número <paramref name="index"/> (la 0 es la propia fecha de inicio).</summary>
    public static DateOnly Occurrence(DateOnly start, RecurrenceFrequency frequency, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return frequency switch
        {
            RecurrenceFrequency.Weekly => start.AddDays(7 * index),
            // AddMonths/AddYears recortan al último día del mes cuando el día no existe.
            RecurrenceFrequency.Monthly => start.AddMonths(index),
            RecurrenceFrequency.Yearly => start.AddYears(index),
            _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, null),
        };
    }

    /// <summary>Primera ocurrencia estrictamente posterior a <paramref name="date"/>.</summary>
    public static DateOnly NextAfter(DateOnly start, RecurrenceFrequency frequency, DateOnly date)
    {
        if (date < start)
            return start;

        // Estimación del índice por debajo; luego se avanza hasta pasar la fecha (como mucho un par de pasos).
        var index = Math.Max(0, frequency switch
        {
            RecurrenceFrequency.Weekly => (date.DayNumber - start.DayNumber) / 7,
            RecurrenceFrequency.Monthly => (date.Year - start.Year) * 12 + date.Month - start.Month - 1,
            RecurrenceFrequency.Yearly => date.Year - start.Year - 1,
            _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, null),
        });

        while (Occurrence(start, frequency, index) <= date)
            index++;
        return Occurrence(start, frequency, index);
    }

    /// <summary>Primera ocurrencia en <paramref name="date"/> o después.</summary>
    public static DateOnly FirstOnOrAfter(DateOnly start, RecurrenceFrequency frequency, DateOnly date) =>
        date <= start ? start : NextAfter(start, frequency, date.AddDays(-1));

    /// <summary>Ocurrencias entre <paramref name="from"/> y <paramref name="to"/>, ambos incluidos, en orden.</summary>
    public static IEnumerable<DateOnly> Between(DateOnly start, RecurrenceFrequency frequency, DateOnly from, DateOnly to)
    {
        for (var date = FirstOnOrAfter(start, frequency, from); date <= to; date = NextAfter(start, frequency, date))
            yield return date;
    }
}

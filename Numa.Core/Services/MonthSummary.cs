using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Foto del mes: cuánto hay presupuestado, cuánto se ha gastado y a qué ritmo se puede seguir gastando.
/// </summary>
public sealed record MonthSummary
{
    public required YearMonth Month { get; init; }

    /// <summary>Presupuesto del mes, o null si no hay ninguno definido.</summary>
    public decimal? Budget { get; init; }

    public decimal Spent { get; init; }

    /// <summary>Lo gastado en el día de referencia (0 si el mes no es el actual).</summary>
    public decimal SpentToday { get; init; }

    /// <summary>Días que quedan del mes contando el de referencia (0 en meses pasados).</summary>
    public int DaysRemaining { get; init; }

    public bool HasBudget => Budget is not null;

    /// <summary>Presupuesto menos lo gastado; negativo si se ha excedido.</summary>
    public decimal? Remaining => Budget - Spent;

    public bool IsOverBudget => Remaining < 0;

    /// <summary>Fracción del presupuesto consumida (1 = 100 %). Puede superar 1.</summary>
    public decimal? SpentRatio => Budget switch
    {
        null => null,
        0 => Spent > 0 ? 1 : 0,
        var budget => Spent / budget,
    };

    /// <summary>
    /// Gasto diario permitido: lo que quedaba al empezar el día repartido entre los días que faltan.
    /// No cambia a lo largo del día al apuntar gastos; para eso está <see cref="AvailableToday"/>.
    /// Null si no hay presupuesto o el mes ya terminó.
    /// </summary>
    public decimal? DailyAllowance { get; init; }

    /// <summary>Lo que aún se puede gastar hoy sin salirse del ritmo. Puede ser negativo.</summary>
    public decimal? AvailableToday => DailyAllowance - SpentToday;
}

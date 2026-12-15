using Numa.Core.Models;

namespace Numa.Core.Services;

public enum BudgetStatus
{
    /// <summary>La categoría no tiene límite.</summary>
    None,
    OnTrack,

    /// <summary>Se ha consumido al menos el 80 % del límite.</summary>
    NearLimit,

    /// <summary>Se ha consumido el 100 % del límite o más.</summary>
    OverLimit,
}

/// <summary>Gasto de una categoría en un mes, con su límite si lo tiene.</summary>
public sealed record CategorySpending
{
    public required Guid CategoryId { get; init; }

    /// <summary>La categoría, o null si los gastos apuntan a una que ya no existe.</summary>
    public Category? Category { get; init; }

    public decimal Spent { get; init; }
    public decimal? Budget { get; init; }

    /// <summary>Parte del gasto total del mes (0..1).</summary>
    public decimal Share { get; init; }

    /// <summary>Fracción del límite consumida (1 = 100 %), o null sin límite. Puede superar 1.</summary>
    public decimal? BudgetRatio => Budget > 0 ? Spent / Budget : null;

    public decimal? Remaining => Budget - Spent;

    public BudgetStatus Status => CategoryBreakdown.StatusOf(Spent, Budget);
}

/// <summary>
/// Reparto del gasto del mes por categoría. Puro: no accede a almacenamiento.
/// </summary>
public static class CategoryBreakdown
{
    public const decimal WarningRatio = 0.8m;

    /// <summary>
    /// Una entrada por cada categoría con gasto o con límite en el mes, de mayor a menor gasto.
    /// </summary>
    /// <param name="budgets">Límite por categoría (ver <see cref="CategoryBudgetService.GetEffectiveAsync"/>).</param>
    /// <param name="expenses">Gastos; se ignoran los que caen fuera del mes.</param>
    public static IReadOnlyList<CategorySpending> Calculate(
        YearMonth month,
        IEnumerable<Category> categories,
        IReadOnlyDictionary<Guid, decimal> budgets,
        IEnumerable<Expense> expenses)
    {
        var byId = categories.ToDictionary(c => c.Id);
        var spentById = expenses
            .Where(e => month.Contains(e.Date))
            .GroupBy(e => e.CategoryId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        var total = spentById.Values.Sum();

        // Los límites de categorías borradas no se muestran; los gastos huérfanos sí, para que cuadre el total.
        var ids = spentById.Keys.Union(budgets.Keys.Where(byId.ContainsKey));

        return ids
            .Select(id =>
            {
                var spent = spentById.GetValueOrDefault(id);
                return new CategorySpending
                {
                    CategoryId = id,
                    Category = byId.GetValueOrDefault(id),
                    Spent = spent,
                    Budget = budgets.TryGetValue(id, out var budget) ? budget : null,
                    Share = total > 0 ? spent / total : 0,
                };
            })
            .OrderByDescending(s => s.Spent)
            .ThenBy(s => s.Category?.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static BudgetStatus StatusOf(decimal spent, decimal? budget) => budget switch
    {
        not > 0 => BudgetStatus.None,
        var limit when spent >= limit => BudgetStatus.OverLimit,
        var limit when spent >= limit * WarningRatio => BudgetStatus.NearLimit,
        _ => BudgetStatus.OnTrack,
    };

    /// <summary>
    /// El aviso que toca dar si el gasto de la categoría pasa de <paramref name="before"/> a
    /// <paramref name="after"/>: <see cref="BudgetStatus.NearLimit"/> al cruzar el 80 %,
    /// <see cref="BudgetStatus.OverLimit"/> al llegar al 100 %, o null si no cruza ningún umbral nuevo.
    /// </summary>
    public static BudgetStatus? CrossedThreshold(decimal? budget, decimal before, decimal after)
    {
        var previous = StatusOf(before, budget);
        var current = StatusOf(after, budget);
        return current > previous && current >= BudgetStatus.NearLimit ? current : null;
    }
}

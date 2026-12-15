using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>Balance de un año: totales, media, mes más caro, ahorro y gasto por categoría frente al año anterior.</summary>
public sealed record YearSummary
{
    public required int Year { get; init; }

    /// <summary>
    /// Meses que cuentan: el año entero si ya terminó, hasta el mes en curso si es el actual y ninguno si es futuro.
    /// Cada uno con su gasto y el presupuesto que le aplicaba.
    /// </summary>
    public IReadOnlyList<MonthTotal> Months { get; init; } = [];

    public decimal TotalSpent => Months.Sum(m => m.Spent);

    /// <summary>Suma de los ingresos de los meses que cuentan, o null si ninguno tiene ingresos.</summary>
    public decimal? TotalIncome { get; init; }

    /// <summary>Meses que tienen ingresos: el ahorro solo se calcula sobre ellos.</summary>
    public int IncomeMonths { get; init; }

    /// <summary>Lo gastado en los meses con ingresos.</summary>
    public decimal SpentInIncomeMonths { get; init; }

    /// <summary>Ingresos menos lo gastado en esos mismos meses, o null sin ingresos.</summary>
    public decimal? Savings => TotalIncome - SpentInIncomeMonths;

    /// <summary>Fracción de los ingresos ahorrada, o null sin ingresos.</summary>
    public decimal? SavingsRate => TotalIncome > 0 ? Savings / TotalIncome : null;

    /// <summary>Media de los meses ya cerrados con gasto (el mes en curso no cuenta), o null si no hay ninguno.</summary>
    public decimal? MonthlyAverage { get; init; }

    /// <summary>El mes con más gasto, o null si no hay gastos.</summary>
    public MonthTotal? MostExpensiveMonth => Months.Where(m => m.Spent > 0).MaxBy(m => m.Spent);

    /// <summary>
    /// Día del año anterior hasta el que se compara cuando el año está en curso (mismo día y mes que hoy);
    /// null si se comparan años completos.
    /// </summary>
    public DateOnly? ComparedUpTo { get; init; }

    /// <summary>Gasto por categoría frente al mismo periodo del año anterior, de mayor a menor gasto este año.</summary>
    public IReadOnlyList<CategoryComparison> Categories { get; init; } = [];

    public decimal PreviousTotal => Categories.Sum(c => c.Previous);

    /// <summary>La categoría que más ha subido en euros, o null si ninguna sube.</summary>
    public CategoryComparison? BiggestIncrease => Categories.Where(c => c.Difference > 0).MaxBy(c => c.Difference);

    /// <summary>La categoría que más ha bajado en euros, o null si ninguna baja.</summary>
    public CategoryComparison? BiggestDecrease => Categories.Where(c => c.Difference < 0).MinBy(c => c.Difference);
}

/// <summary>Cálculo del resumen anual. Puro: recibe los datos y el día de hoy.</summary>
public static class YearStatistics
{
    /// <param name="expenses">Gastos del año y del anterior (los demás se ignoran).</param>
    /// <param name="budgets">Presupuesto que aplica a cada mes del año.</param>
    /// <param name="incomes">Ingresos que aplican a cada mes del año.</param>
    public static YearSummary Summarize(
        int year,
        IEnumerable<Expense> expenses,
        IEnumerable<Category> categories,
        IReadOnlyDictionary<YearMonth, decimal> budgets,
        IReadOnlyDictionary<YearMonth, decimal> incomes,
        DateOnly today)
    {
        var current = YearMonth.From(today);
        var lastMonth = year < today.Year ? 12 : year == today.Year ? today.Month : 0;
        var months = Enumerable.Range(1, lastMonth).Select(m => new YearMonth(year, m)).ToList();

        var all = expenses.ToList();
        var spentByMonth = all
            .Where(e => e.Date.Year == year)
            .GroupBy(e => e.Date.Month)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        var totals = months
            .Select(m => new MonthTotal(m, spentByMonth.GetValueOrDefault(m.Month), budgets.TryGetValue(m, out var b) ? b : null))
            .ToList();

        var incomeTotals = totals.Where(t => incomes.ContainsKey(t.Month)).ToList();
        var monthIncomes = incomeTotals.Select(t => incomes[t.Month]).ToList();
        var closed = totals.Where(t => t.Month < current && t.Spent > 0).ToList();

        // Año en curso: se compara con el anterior hasta el mismo día (29/2 pasa a 28/2 si no es bisiesto).
        DateOnly? upTo = year == today.Year
            ? new DateOnly(year - 1, today.Month, Math.Min(today.Day, DateTime.DaysInMonth(year - 1, today.Month)))
            : null;
        var thisYearEnd = year == today.Year ? today : new DateOnly(year, 12, 31);
        var previousYearEnd = upTo ?? new DateOnly(year - 1, 12, 31);

        var byId = categories.ToDictionary(c => c.Id);
        var comparison = all
            .Where(e => (e.Date.Year == year && e.Date <= thisYearEnd) || (e.Date.Year == year - 1 && e.Date <= previousYearEnd))
            .GroupBy(e => e.CategoryId)
            .Select(g => new CategoryComparison
            {
                CategoryId = g.Key,
                Category = byId.GetValueOrDefault(g.Key),
                Current = g.Where(e => e.Date.Year == year).Sum(e => e.Amount),
                Previous = g.Where(e => e.Date.Year == year - 1).Sum(e => e.Amount),
            })
            .OrderByDescending(c => c.Current)
            .ThenByDescending(c => c.Previous)
            .ThenBy(c => c.Category?.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new YearSummary
        {
            Year = year,
            Months = totals,
            TotalIncome = monthIncomes.Count > 0 ? monthIncomes.Sum() : null,
            IncomeMonths = incomeTotals.Count,
            SpentInIncomeMonths = incomeTotals.Sum(t => t.Spent),
            MonthlyAverage = closed.Count > 0 ? Math.Round(closed.Average(t => t.Spent), 2) : null,
            ComparedUpTo = upTo,
            Categories = comparison,
        };
    }
}

using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>Cómo acabará el mes si se sigue gastando al ritmo actual.</summary>
public sealed record MonthProjection
{
    public required YearMonth Month { get; init; }
    public decimal? Budget { get; init; }

    /// <summary>Todo lo apuntado en el mes, incluidos gastos con fecha posterior al día de referencia.</summary>
    public decimal Spent { get; init; }

    /// <summary>Días del mes ya transcurridos contando el de referencia (0 en meses futuros).</summary>
    public int DaysElapsed { get; init; }

    public int DaysInMonth { get; init; }

    /// <summary>Gasto medio por día transcurrido, o null si el mes no ha empezado.</summary>
    public decimal? DailyPace { get; init; }

    /// <summary>Gasto estimado al terminar el mes, o null si el mes no ha empezado.</summary>
    public decimal? Projected { get; init; }

    /// <summary>El mes ya ha terminado: la proyección es el gasto real.</summary>
    public bool IsFinal => DaysElapsed == DaysInMonth;

    /// <summary>Presupuesto menos lo proyectado; negativo si se prevé excederlo.</summary>
    public decimal? ProjectedRemaining => Budget - Projected;

    public bool WillExceedBudget => ProjectedRemaining < 0;
}

/// <summary>Un día del gráfico acumulado. Cada serie es null en los días en que no se dibuja.</summary>
public sealed record CumulativePoint(int Day, decimal? Spent, decimal? Projected, decimal? Ideal);

/// <summary>Gasto total de un mes y el presupuesto que le aplicaba.</summary>
public sealed record MonthTotal(YearMonth Month, decimal Spent, decimal? Budget);

/// <summary>Gasto de una categoría en el mes frente al mes anterior.</summary>
public sealed record CategoryComparison
{
    public required Guid CategoryId { get; init; }

    /// <summary>La categoría, o null si los gastos apuntan a una que ya no existe.</summary>
    public Category? Category { get; init; }

    public decimal Current { get; init; }
    public decimal Previous { get; init; }
    public decimal Difference => Current - Previous;

    /// <summary>Variación relativa (0,25 = +25 %), o null si el mes anterior no hubo gasto.</summary>
    public decimal? ChangeRatio => Previous > 0 ? Difference / Previous : null;
}

/// <summary>Comparativa del mes con el anterior, total y por categoría.</summary>
public sealed record MonthComparison
{
    public required YearMonth Month { get; init; }
    public YearMonth PreviousMonth => Month.Previous();

    /// <summary>
    /// Día del mes hasta el que se comparan ambos meses cuando el mes está en curso, para no enfrentar
    /// medio mes con uno entero. Null si se comparan meses completos.
    /// </summary>
    public int? UpToDay { get; init; }

    /// <summary>Categorías con gasto en alguno de los dos meses, de mayor a menor diferencia.</summary>
    public IReadOnlyList<CategoryComparison> Items { get; init; } = [];

    public decimal CurrentTotal => Items.Sum(i => i.Current);
    public decimal PreviousTotal => Items.Sum(i => i.Previous);
    public decimal Difference => CurrentTotal - PreviousTotal;
    public decimal? ChangeRatio => PreviousTotal > 0 ? Difference / PreviousTotal : null;
}

/// <summary>Gasto medio de un día de la semana en el mes.</summary>
public sealed record WeekdayAverage(DayOfWeek DayOfWeek, int Days, decimal Total)
{
    public decimal Average => Days > 0 ? Math.Round(Total / Days, 2) : 0;
}

/// <summary>
/// Estadísticas del mes y de su evolución. Puro: no accede a almacenamiento ni a la hora del sistema.
/// Los meses futuros no tienen días transcurridos; los pasados se consideran completos.
/// </summary>
public static class SpendingStatistics
{
    /// <summary>Días del mes ya transcurridos a fecha de <paramref name="today"/>, contando ese día.</summary>
    public static int ElapsedDays(YearMonth month, DateOnly today)
    {
        var current = YearMonth.From(today);
        return month == current ? today.Day : month < current ? month.DaysInMonth : 0;
    }

    /// <remarks>
    /// El ritmo se calcula con lo gastado hasta hoy. Los gastos ya apuntados con fecha posterior
    /// se suman tal cual, sin extrapolarlos.
    /// </remarks>
    public static MonthProjection Project(YearMonth month, decimal? budget, IEnumerable<Expense> expenses, DateOnly today)
    {
        var inMonth = expenses.Where(e => month.Contains(e.Date)).ToList();
        var elapsed = ElapsedDays(month, today);
        var spent = inMonth.Sum(e => e.Amount);
        var spentToDate = inMonth.Where(e => e.Date.Day <= elapsed).Sum(e => e.Amount);

        decimal? pace = elapsed > 0 ? spentToDate / elapsed : null;
        decimal? projected = pace is decimal p
            ? Math.Round(spent + p * (month.DaysInMonth - elapsed), 2)
            : null;

        return new MonthProjection
        {
            Month = month,
            Budget = budget,
            Spent = spent,
            DaysElapsed = elapsed,
            DaysInMonth = month.DaysInMonth,
            DailyPace = pace is decimal value ? Math.Round(value, 2) : null,
            Projected = projected,
        };
    }

    /// <summary>
    /// Un punto por día del mes con: lo gastado acumulado hasta hoy, la proyección desde hoy hasta fin
    /// de mes (solo en el mes en curso) y la línea ideal que reparte el presupuesto a partes iguales.
    /// </summary>
    public static IReadOnlyList<CumulativePoint> Cumulative(YearMonth month, decimal? budget, IEnumerable<Expense> expenses, DateOnly today)
    {
        var byDay = expenses
            .Where(e => month.Contains(e.Date))
            .GroupBy(e => e.Date.Day)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        var days = month.DaysInMonth;
        var elapsed = ElapsedDays(month, today);
        var inProgress = elapsed > 0 && elapsed < days;
        var pace = elapsed > 0 ? byDay.Where(d => d.Key <= elapsed).Sum(d => d.Value) / elapsed : 0;

        var points = new List<CumulativePoint>(days);
        var running = 0m;
        for (var day = 1; day <= days; day++)
        {
            running += byDay.GetValueOrDefault(day);
            points.Add(new CumulativePoint(
                day,
                Spent: day <= elapsed ? running : null,
                Projected: inProgress && day >= elapsed ? Math.Round(running + pace * (day - elapsed), 2) : null,
                Ideal: budget is decimal total ? Math.Round(total * day / days, 2) : null));
        }
        return points;
    }

    /// <summary>
    /// Totales de los últimos <paramref name="maxMonths"/> meses hasta <paramref name="last"/> incluido, del más
    /// antiguo al más reciente. Se descartan los meses iniciales sin gasto mientras queden más de
    /// <paramref name="minMonths"/>, para no llenar el gráfico de barras vacías al empezar a usar la app.
    /// </summary>
    /// <param name="budgets">Presupuesto que aplica a cada mes (ver <see cref="BudgetService.GetEffectiveForMonthsAsync"/>).</param>
    public static IReadOnlyList<MonthTotal> MonthlyTotals(
        YearMonth last,
        IEnumerable<Expense> expenses,
        IReadOnlyDictionary<YearMonth, decimal> budgets,
        int maxMonths = 12,
        int minMonths = 6)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxMonths, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minMonths, maxMonths);

        var first = last.AddMonths(-(maxMonths - 1));
        var spentByMonth = expenses
            .Select(e => (Month: YearMonth.From(e.Date), e.Amount))
            .Where(e => e.Month >= first && e.Month <= last)
            .GroupBy(e => e.Month)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

        var totals = Enumerable.Range(0, maxMonths)
            .Select(i => first.AddMonths(i))
            .Select(m => new MonthTotal(m, spentByMonth.GetValueOrDefault(m), budgets.TryGetValue(m, out var b) ? b : null))
            .ToList();

        var leadingEmpty = totals.TakeWhile(t => t.Spent == 0).Count();
        return totals.Skip(Math.Min(leadingEmpty, maxMonths - minMonths)).ToList();
    }

    /// <summary>
    /// Media mensual de los meses ya cerrados con gasto, o null si no hay ninguno. El mes en curso y los
    /// futuros no cuentan porque aún no tienen su total definitivo.
    /// </summary>
    public static decimal? AverageOfClosedMonths(IEnumerable<MonthTotal> totals, DateOnly today)
    {
        var current = YearMonth.From(today);
        var closed = totals.Where(t => t.Month < current && t.Spent > 0).ToList();
        return closed.Count > 0 ? Math.Round(closed.Average(t => t.Spent), 2) : null;
    }

    /// <summary>
    /// Gasto por categoría del mes frente al anterior. Si el mes está en curso, ambos se cortan en el día de hoy
    /// (o en el último día del mes anterior si es más corto).
    /// </summary>
    public static MonthComparison CompareWithPreviousMonth(
        YearMonth month,
        IEnumerable<Category> categories,
        IEnumerable<Expense> expenses,
        DateOnly today)
    {
        var previous = month.Previous();
        int? upToDay = month == YearMonth.From(today) && today.Day < month.DaysInMonth ? today.Day : null;
        var limit = upToDay ?? 31;

        var byId = categories.ToDictionary(c => c.Id);
        var relevant = expenses.Where(e => e.Date.Day <= limit && (month.Contains(e.Date) || previous.Contains(e.Date))).ToList();

        var items = relevant
            .GroupBy(e => e.CategoryId)
            .Select(g => new CategoryComparison
            {
                CategoryId = g.Key,
                Category = byId.GetValueOrDefault(g.Key),
                Current = g.Where(e => month.Contains(e.Date)).Sum(e => e.Amount),
                Previous = g.Where(e => previous.Contains(e.Date)).Sum(e => e.Amount),
            })
            .OrderByDescending(c => Math.Abs(c.Difference))
            .ThenByDescending(c => c.Current)
            .ThenBy(c => c.Category?.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new MonthComparison { Month = month, UpToDay = upToDay, Items = items };
    }

    /// <summary>Los gastos más altos del mes; a igual importe, el más reciente primero.</summary>
    public static IReadOnlyList<Expense> TopExpenses(YearMonth month, IEnumerable<Expense> expenses, int count = 5) =>
        expenses
            .Where(e => month.Contains(e.Date))
            .OrderByDescending(e => e.Amount)
            .ThenByDescending(e => e.Date)
            .Take(count)
            .ToList();

    /// <summary>
    /// Gasto medio de cada día de la semana, de lunes a domingo, sobre los días transcurridos del mes.
    /// Un día sin gastos cuenta como 0 €, de modo que la media refleja lo habitual de ese día.
    /// </summary>
    public static IReadOnlyList<WeekdayAverage> WeekdayAverages(YearMonth month, IEnumerable<Expense> expenses, DateOnly today)
    {
        var elapsed = ElapsedDays(month, today);
        var spentByDay = expenses
            .Where(e => month.Contains(e.Date) && e.Date.Day <= elapsed)
            .GroupBy(e => e.Date.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        var daysByWeekday = Enumerable.Range(1, elapsed)
            .Select(d => new DateOnly(month.Year, month.Month, d).DayOfWeek)
            .CountBy(d => d)
            .ToDictionary();

        DayOfWeek[] mondayFirst =
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];
        return mondayFirst
            .Select(d => new WeekdayAverage(d, daysByWeekday.GetValueOrDefault(d), spentByDay.GetValueOrDefault(d)))
            .ToList();
    }
}

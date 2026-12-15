using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Cálculos del resumen mensual. Puro: no accede a almacenamiento ni a la hora del sistema.
/// </summary>
public static class BudgetCalculator
{
    /// <param name="month">Mes a resumir.</param>
    /// <param name="budget">Presupuesto del mes, o null si no hay.</param>
    /// <param name="expenses">Gastos; se ignoran los que caen fuera del mes.</param>
    /// <param name="today">Día de referencia para el ritmo diario.</param>
    public static MonthSummary Summarize(YearMonth month, decimal? budget, IEnumerable<Expense> expenses, DateOnly today)
    {
        var inMonth = expenses.Where(e => month.Contains(e.Date)).ToList();
        var spent = inMonth.Sum(e => e.Amount);

        var current = YearMonth.From(today);
        var daysRemaining = month == current
            ? month.DaysInMonth - today.Day + 1
            : month > current ? month.DaysInMonth : 0;

        var spentToday = month == current ? inMonth.Where(e => e.Date == today).Sum(e => e.Amount) : 0m;

        decimal? dailyAllowance = null;
        if (budget is decimal total && daysRemaining > 0)
        {
            // Lo de hoy no cuenta para el reparto: así el límite diario es estable durante el día.
            var leftAtStartOfDay = total - (spent - spentToday);
            dailyAllowance = Math.Round(Math.Max(0, leftAtStartOfDay) / daysRemaining, 2, MidpointRounding.ToZero);
        }

        return new MonthSummary
        {
            Month = month,
            Budget = budget,
            Spent = spent,
            SpentToday = spentToday,
            DaysRemaining = daysRemaining,
            DailyAllowance = dailyAllowance,
        };
    }
}

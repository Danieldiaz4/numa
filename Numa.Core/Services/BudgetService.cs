using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Presupuesto total de cada mes. Un mes sin presupuesto propio hereda el del último mes anterior
/// que lo tenga, para no tener que definirlo cada mes.
/// </summary>
public sealed class BudgetService(IRepository<MonthlyBudget> budgets)
{
    /// <summary>El presupuesto definido exactamente para ese mes, si lo hay.</summary>
    public async Task<MonthlyBudget?> GetOwnAsync(YearMonth month) =>
        (await budgets.GetAllAsync()).FirstOrDefault(b => b.Year == month.Year && b.Month == month.Month);

    /// <summary>El presupuesto que aplica al mes: el suyo o, si no, el heredado.</summary>
    public async Task<decimal?> GetEffectiveAsync(YearMonth month)
    {
        var applicable = (await budgets.GetAllAsync())
            .Where(b => new YearMonth(b.Year, b.Month) <= month)
            .MaxBy(b => new YearMonth(b.Year, b.Month));
        return applicable?.TotalAmount;
    }

    /// <summary>Presupuesto que aplica a cada mes del intervalo. Solo incluye los meses que tienen alguno.</summary>
    public async Task<IReadOnlyDictionary<YearMonth, decimal>> GetEffectiveForMonthsAsync(YearMonth first, YearMonth last)
    {
        var own = (await budgets.GetAllAsync())
            .Select(b => (Month: new YearMonth(b.Year, b.Month), b.TotalAmount))
            .OrderBy(b => b.Month)
            .ToList();

        var result = new Dictionary<YearMonth, decimal>();
        for (var month = first; month <= last; month = month.Next())
        {
            var index = own.FindLastIndex(b => b.Month <= month);
            if (index >= 0)
                result[month] = own[index].TotalAmount;
        }
        return result;
    }

    public async Task SetAsync(YearMonth month, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        amount = Math.Round(amount, 2);
        AmountRules.EnsureValid(amount, allowZero: true, nameof(amount));

        var budget = await GetOwnAsync(month) ?? new MonthlyBudget { Year = month.Year, Month = month.Month };
        budget.TotalAmount = amount;
        await budgets.SaveAsync(budget);
    }
}

using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Ingresos de cada mes. Como el presupuesto, un mes sin ingresos propios hereda los del último mes anterior
/// que los tenga, para no tener que apuntar la nómina cada mes.
/// </summary>
public sealed class IncomeService(IRepository<MonthlyIncome> incomes)
{
    /// <summary>Los ingresos definidos exactamente para ese mes, si los hay.</summary>
    public async Task<MonthlyIncome?> GetOwnAsync(YearMonth month) =>
        (await incomes.GetAllAsync()).FirstOrDefault(i => i.Year == month.Year && i.Month == month.Month);

    /// <summary>Los ingresos que aplican al mes: los suyos o, si no, los heredados.</summary>
    public async Task<decimal?> GetEffectiveAsync(YearMonth month) =>
        (await incomes.GetAllAsync())
            .Where(i => new YearMonth(i.Year, i.Month) <= month)
            .MaxBy(i => new YearMonth(i.Year, i.Month))
            ?.Amount;

    /// <summary>Ingresos que aplican a cada mes del intervalo. Solo incluye los meses que tienen alguno.</summary>
    public async Task<IReadOnlyDictionary<YearMonth, decimal>> GetEffectiveForMonthsAsync(YearMonth first, YearMonth last)
    {
        var own = (await incomes.GetAllAsync())
            .Select(i => (Month: new YearMonth(i.Year, i.Month), i.Amount))
            .OrderBy(i => i.Month)
            .ToList();

        var result = new Dictionary<YearMonth, decimal>();
        for (var month = first; month <= last; month = month.Next())
        {
            var index = own.FindLastIndex(i => i.Month <= month);
            if (index >= 0)
                result[month] = own[index].Amount;
        }
        return result;
    }

    public async Task SetAsync(YearMonth month, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        amount = Math.Round(amount, 2);
        AmountRules.EnsureValid(amount, allowZero: true, nameof(amount));

        var income = await GetOwnAsync(month) ?? new MonthlyIncome { Year = month.Year, Month = month.Month };
        income.Amount = amount;
        await incomes.SaveAsync(income);
    }
}

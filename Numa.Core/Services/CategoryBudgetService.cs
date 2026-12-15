using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Límites opcionales de gasto por categoría. Igual que el presupuesto total, un mes sin límite propio
/// hereda el del último mes anterior que lo tenga. Un importe de 0 significa "sin límite" y corta la herencia.
/// </summary>
public sealed class CategoryBudgetService(IRepository<CategoryBudget> budgets)
{
    /// <summary>Límite que aplica a cada categoría en el mes. Solo incluye las que tienen límite.</summary>
    public async Task<IReadOnlyDictionary<Guid, decimal>> GetEffectiveAsync(YearMonth month) =>
        (await budgets.GetAllAsync())
            .Where(b => new YearMonth(b.Year, b.Month) <= month)
            .GroupBy(b => b.CategoryId)
            .Select(g => g.MaxBy(b => new YearMonth(b.Year, b.Month))!)
            .Where(b => b.Amount > 0)
            .ToDictionary(b => b.CategoryId, b => b.Amount);

    /// <summary>
    /// Fija el límite de la categoría desde ese mes. Null o 0 lo quita.
    /// </summary>
    public async Task SetAsync(YearMonth month, Guid categoryId, decimal? amount)
    {
        if (amount is decimal value)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            AmountRules.EnsureValid(Math.Round(value, 2), allowZero: true, nameof(amount));
        }

        var all = await budgets.GetAllAsync();
        var own = all.FirstOrDefault(b => b.CategoryId == categoryId && b.Year == month.Year && b.Month == month.Month);
        var newAmount = Math.Round(amount ?? 0, 2);

        if (newAmount == 0)
        {
            var inherited = all
                .Where(b => b.CategoryId == categoryId && new YearMonth(b.Year, b.Month) < month)
                .MaxBy(b => new YearMonth(b.Year, b.Month));

            // Sin nada que heredar basta con borrar el propio; si no, se guarda un 0 que corta la herencia.
            if (inherited is not { Amount: > 0 })
            {
                if (own is not null)
                    await budgets.DeleteAsync(own.Id);
                return;
            }
        }

        own ??= new CategoryBudget { Year = month.Year, Month = month.Month, CategoryId = categoryId };
        own.Amount = newAmount;
        await budgets.SaveAsync(own);
    }
}

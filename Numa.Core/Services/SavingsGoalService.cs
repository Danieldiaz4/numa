using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>Objetivos de ahorro: alta, edición, aportaciones y borrado.</summary>
public sealed class SavingsGoalService(IRepository<SavingsGoal> goals)
{
    public const int MaxNameLength = 40;

    /// <summary>Primero los pendientes por fecha límite (los que no tienen, al final) y después los conseguidos.</summary>
    public async Task<IReadOnlyList<SavingsGoal>> GetAllAsync() =>
        (await goals.GetAllAsync())
            .OrderBy(g => g.SavedAmount >= g.TargetAmount)
            .ThenBy(g => g.Deadline ?? DateOnly.MaxValue)
            .ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>
    /// Valida y normaliza: nombre sin espacios sobrantes y no vacío, meta mayor que 0, lo ahorrado entre 0 y el máximo
    /// de <see cref="AmountRules"/> (puede superar la meta) y fecha límite dentro de <see cref="ExpenseDates"/>.
    /// </summary>
    public Task SaveAsync(SavingsGoal goal)
    {
        goal.Name = goal.Name?.Trim() ?? string.Empty;
        if (goal.Name.Length == 0)
            throw new ArgumentException("El objetivo necesita un nombre.", nameof(goal));
        if (goal.Name.Length > MaxNameLength)
            goal.Name = goal.Name[..MaxNameLength];

        goal.TargetAmount = Math.Round(goal.TargetAmount, 2);
        AmountRules.EnsureValid(goal.TargetAmount, allowZero: false, nameof(goal));
        goal.SavedAmount = Math.Round(goal.SavedAmount, 2);
        AmountRules.EnsureValid(goal.SavedAmount, allowZero: true, nameof(goal));
        if (goal.Deadline is { } deadline)
            ExpenseDates.EnsureValid(deadline, nameof(goal));
        return goals.SaveAsync(goal);
    }

    /// <summary>
    /// Suma <paramref name="amount"/> a lo ahorrado (negativo para retirar, sin bajar de 0) y devuelve el objetivo actualizado.
    /// </summary>
    public async Task<SavingsGoal> ContributeAsync(Guid id, decimal amount)
    {
        var goal = await goals.GetByIdAsync(id) ?? throw new InvalidOperationException("El objetivo no existe.");
        goal.SavedAmount = Math.Max(0, goal.SavedAmount + amount);
        await SaveAsync(goal);
        return goal;
    }

    public Task DeleteAsync(Guid id) => goals.DeleteAsync(id);
}

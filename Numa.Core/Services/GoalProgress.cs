using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>Situación de un objetivo de ahorro en una fecha: cuánto falta y a qué ritmo hay que ahorrar.</summary>
public sealed record GoalProgress
{
    public required SavingsGoal Goal { get; init; }

    /// <summary>Lo que falta para la meta (0 si ya se ha alcanzado).</summary>
    public decimal Remaining => Math.Max(0, Goal.TargetAmount - Goal.SavedAmount);

    /// <summary>Fracción conseguida (1 = 100 %), sin pasar de 1.</summary>
    public decimal Ratio => Goal.TargetAmount > 0 ? Math.Min(1, Goal.SavedAmount / Goal.TargetAmount) : 1;

    public bool IsReached => Remaining == 0;

    /// <summary>
    /// Meses para ahorrar lo que falta contando el actual (hasta el de la fecha límite, incluido).
    /// Null sin fecha límite; 0 si ya pasó.
    /// </summary>
    public int? MonthsLeft { get; init; }

    public bool IsOverdue => MonthsLeft == 0 && !IsReached;

    /// <summary>Lo que habría que apartar cada mes para llegar a tiempo, o null si no aplica.</summary>
    public decimal? MonthlyNeeded => MonthsLeft is int months and > 0 && !IsReached
        ? Math.Ceiling(Remaining / months * 100) / 100
        : null;

    public static GoalProgress For(SavingsGoal goal, DateOnly today)
    {
        int? monthsLeft = goal.Deadline is { } deadline
            ? deadline < today ? 0 : MonthsBetween(YearMonth.From(today), YearMonth.From(deadline)) + 1
            : null;
        return new GoalProgress { Goal = goal, MonthsLeft = monthsLeft };
    }

    private static int MonthsBetween(YearMonth from, YearMonth to) => (to.Year - from.Year) * 12 + to.Month - from.Month;
}

using Numa.Core.Models;
using Numa.Core.Services;

namespace Numa.Tests.Services;

public class BudgetCalculatorTests
{
    private static readonly YearMonth October = new(2026, 10);

    private static Expense Spend(decimal amount, int year, int month, int day) =>
        new() { Amount = amount, Date = new DateOnly(year, month, day) };

    private static Expense Spend(decimal amount, int day) => Spend(amount, 2026, 10, day);

    [Fact]
    public void Summarize_SumsOnlyExpensesOfTheMonth()
    {
        Expense[] expenses = [Spend(10, 1), Spend(20.5m, 15), Spend(99, 2026, 9, 30), Spend(99, 2026, 11, 1)];

        var summary = BudgetCalculator.Summarize(October, 1000, expenses, new DateOnly(2026, 10, 20));

        Assert.Equal(30.5m, summary.Spent);
        Assert.Equal(969.5m, summary.Remaining);
    }

    [Fact]
    public void Summarize_CurrentMonth_SplitsRemainingAcrossDaysLeftIncludingToday()
    {
        // 31 días; el 22 quedan 10 días (22..31). Gastado antes de hoy: 400.
        Expense[] expenses = [Spend(400, 5)];

        var summary = BudgetCalculator.Summarize(October, 1000, expenses, new DateOnly(2026, 10, 22));

        Assert.Equal(10, summary.DaysRemaining);
        Assert.Equal(60m, summary.DailyAllowance);
        Assert.Equal(60m, summary.AvailableToday);
    }

    [Fact]
    public void Summarize_SpendingToday_DoesNotChangeDailyAllowanceButReducesAvailableToday()
    {
        Expense[] expenses = [Spend(400, 5), Spend(25, 22)];

        var summary = BudgetCalculator.Summarize(October, 1000, expenses, new DateOnly(2026, 10, 22));

        Assert.Equal(60m, summary.DailyAllowance);
        Assert.Equal(25m, summary.SpentToday);
        Assert.Equal(35m, summary.AvailableToday);
        Assert.Equal(575m, summary.Remaining);
    }

    [Fact]
    public void Summarize_LastDayOfMonth_AllowanceIsWhateverIsLeft()
    {
        Expense[] expenses = [Spend(900, 10)];

        var summary = BudgetCalculator.Summarize(October, 1000, expenses, new DateOnly(2026, 10, 31));

        Assert.Equal(1, summary.DaysRemaining);
        Assert.Equal(100m, summary.DailyAllowance);
    }

    [Fact]
    public void Summarize_FirstDayOfMonth_SplitsWholeBudget()
    {
        var summary = BudgetCalculator.Summarize(October, 310, [], new DateOnly(2026, 10, 1));

        Assert.Equal(31, summary.DaysRemaining);
        Assert.Equal(10m, summary.DailyAllowance);
    }

    [Fact]
    public void Summarize_AllowanceIsRoundedDownToCents()
    {
        // 100 / 3 = 33,333... → 33,33 (redondear hacia arriba haría pasarse del presupuesto).
        var summary = BudgetCalculator.Summarize(October, 100, [], new DateOnly(2026, 10, 29));

        Assert.Equal(33.33m, summary.DailyAllowance);
    }

    [Fact]
    public void Summarize_OverBudget_AllowanceIsZeroAndRemainingNegative()
    {
        Expense[] expenses = [Spend(1200, 3)];

        var summary = BudgetCalculator.Summarize(October, 1000, expenses, new DateOnly(2026, 10, 10));

        Assert.True(summary.IsOverBudget);
        Assert.Equal(-200m, summary.Remaining);
        Assert.Equal(0m, summary.DailyAllowance);
        Assert.Equal(1.2m, summary.SpentRatio);
    }

    [Fact]
    public void Summarize_PastMonth_HasNoDaysLeftNorAllowance()
    {
        Expense[] expenses = [Spend(300, 2026, 9, 12)];

        var summary = BudgetCalculator.Summarize(new YearMonth(2026, 9), 1000, expenses, new DateOnly(2026, 10, 10));

        Assert.Equal(0, summary.DaysRemaining);
        Assert.Null(summary.DailyAllowance);
        Assert.Equal(0m, summary.SpentToday);
        Assert.Equal(700m, summary.Remaining);
    }

    [Fact]
    public void Summarize_FutureMonth_SplitsAcrossWholeMonth()
    {
        var summary = BudgetCalculator.Summarize(new YearMonth(2026, 11), 600, [], new DateOnly(2026, 10, 10));

        Assert.Equal(30, summary.DaysRemaining);
        Assert.Equal(20m, summary.DailyAllowance);
    }

    [Fact]
    public void Summarize_WithoutBudget_OnlyReportsSpent()
    {
        Expense[] expenses = [Spend(42, 3)];

        var summary = BudgetCalculator.Summarize(October, null, expenses, new DateOnly(2026, 10, 10));

        Assert.False(summary.HasBudget);
        Assert.Equal(42m, summary.Spent);
        Assert.Null(summary.Remaining);
        Assert.Null(summary.SpentRatio);
        Assert.Null(summary.DailyAllowance);
        Assert.Null(summary.AvailableToday);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 1)]
    public void Summarize_ZeroBudget_RatioIsZeroOrFull(decimal spent, decimal expectedRatio)
    {
        Expense[] expenses = spent > 0 ? [Spend(spent, 3)] : [];

        var summary = BudgetCalculator.Summarize(October, 0, expenses, new DateOnly(2026, 10, 10));

        Assert.Equal(expectedRatio, summary.SpentRatio);
    }

    [Fact]
    public void Summarize_LeapFebruary_CountsTwentyNineDays()
    {
        var summary = BudgetCalculator.Summarize(new YearMonth(2028, 2), 290, [], new DateOnly(2028, 2, 1));

        Assert.Equal(29, summary.DaysRemaining);
        Assert.Equal(10m, summary.DailyAllowance);
    }
}

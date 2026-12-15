using Numa.Core.Models;
using Numa.Core.Services;

namespace Numa.Tests.Services;

public class CategoryBreakdownTests
{
    private static readonly YearMonth October = new(2026, 10);

    private static readonly Category Food = new() { Name = "Comida" };
    private static readonly Category Transport = new() { Name = "Transporte" };
    private static readonly Category Leisure = new() { Name = "Ocio" };
    private static readonly Category[] Categories = [Food, Transport, Leisure];

    private static readonly Dictionary<Guid, decimal> NoBudgets = [];

    private static Expense Spend(Category category, decimal amount, int month = 10) =>
        new() { CategoryId = category.Id, Amount = amount, Date = new DateOnly(2026, month, 5) };

    [Fact]
    public void Calculate_GroupsSpendingOfTheMonthByCategory_LargestFirst()
    {
        Expense[] expenses = [Spend(Food, 30), Spend(Transport, 50), Spend(Food, 40), Spend(Food, 999, month: 9)];

        var result = CategoryBreakdown.Calculate(October, Categories, NoBudgets, expenses);

        Assert.Collection(result,
            s => { Assert.Equal(Food, s.Category); Assert.Equal(70m, s.Spent); },
            s => { Assert.Equal(Transport, s.Category); Assert.Equal(50m, s.Spent); });
    }

    [Fact]
    public void Calculate_SharesAddUpToOne()
    {
        Expense[] expenses = [Spend(Food, 75), Spend(Transport, 25)];

        var result = CategoryBreakdown.Calculate(October, Categories, NoBudgets, expenses);

        Assert.Equal(0.75m, result[0].Share);
        Assert.Equal(0.25m, result[1].Share);
    }

    [Fact]
    public void Calculate_IncludesCategoriesWithBudgetButNoSpending()
    {
        var budgets = new Dictionary<Guid, decimal> { [Leisure.Id] = 100 };

        var result = CategoryBreakdown.Calculate(October, Categories, budgets, [Spend(Food, 10)]);

        var leisure = Assert.Single(result, s => s.Category == Leisure);
        Assert.Equal(0m, leisure.Spent);
        Assert.Equal(100m, leisure.Budget);
        Assert.Equal(0m, leisure.Share);
        Assert.Equal(BudgetStatus.OnTrack, leisure.Status);
    }

    [Fact]
    public void Calculate_ExpensesOfDeletedCategory_AppearWithoutCategory()
    {
        var orphan = new Expense { CategoryId = Guid.NewGuid(), Amount = 12, Date = new DateOnly(2026, 10, 1) };

        var result = CategoryBreakdown.Calculate(October, Categories, NoBudgets, [orphan]);

        var entry = Assert.Single(result);
        Assert.Null(entry.Category);
        Assert.Equal(12m, entry.Spent);
    }

    [Fact]
    public void Calculate_IgnoresBudgetsOfDeletedCategories()
    {
        var budgets = new Dictionary<Guid, decimal> { [Guid.NewGuid()] = 100 };

        Assert.Empty(CategoryBreakdown.Calculate(October, Categories, budgets, []));
    }

    [Fact]
    public void Calculate_ComputesRatioAndRemaining()
    {
        var budgets = new Dictionary<Guid, decimal> { [Food.Id] = 200 };

        var food = CategoryBreakdown.Calculate(October, Categories, budgets, [Spend(Food, 150)]).Single();

        Assert.Equal(0.75m, food.BudgetRatio);
        Assert.Equal(50m, food.Remaining);
    }

    [Theory]
    [InlineData(0, null, BudgetStatus.None)]
    [InlineData(50, null, BudgetStatus.None)]
    [InlineData(50, 0.0, BudgetStatus.None)]
    [InlineData(0, 100.0, BudgetStatus.OnTrack)]
    [InlineData(79.99, 100.0, BudgetStatus.OnTrack)]
    [InlineData(80, 100.0, BudgetStatus.NearLimit)]
    [InlineData(99.99, 100.0, BudgetStatus.NearLimit)]
    [InlineData(100, 100.0, BudgetStatus.OverLimit)]
    [InlineData(150, 100.0, BudgetStatus.OverLimit)]
    public void StatusOf_UsesEightyAndHundredPercentThresholds(double spent, double? budget, BudgetStatus expected)
    {
        Assert.Equal(expected, CategoryBreakdown.StatusOf((decimal)spent, (decimal?)budget));
    }

    [Theory]
    [InlineData(10, 50, null)]
    [InlineData(70, 85, BudgetStatus.NearLimit)]
    [InlineData(85, 90, null)]
    [InlineData(85, 100.0, BudgetStatus.OverLimit)]
    [InlineData(10, 120, BudgetStatus.OverLimit)]
    [InlineData(120, 130, null)]
    [InlineData(120, 50, null)]
    public void CrossedThreshold_WarnsOnlyWhenEnteringANewLevel(double before, double after, BudgetStatus? expected)
    {
        Assert.Equal(expected, CategoryBreakdown.CrossedThreshold(100, (decimal)before, (decimal)after));
    }

    [Fact]
    public void CrossedThreshold_WithoutBudget_IsNull()
    {
        Assert.Null(CategoryBreakdown.CrossedThreshold(null, 0, 1000));
    }
}

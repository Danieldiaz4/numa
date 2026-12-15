using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

public class BudgetServiceTests
{
    private readonly InMemoryRepository<MonthlyBudget> _budgets = new();

    private BudgetService CreateService() => new(_budgets);

    [Fact]
    public async Task GetEffectiveAsync_NoBudgets_ReturnsNull()
    {
        Assert.Null(await CreateService().GetEffectiveAsync(new YearMonth(2026, 10)));
    }

    [Fact]
    public async Task SetAsync_ThenGet_ReturnsAmount()
    {
        var service = CreateService();

        await service.SetAsync(new YearMonth(2026, 10), 1500);

        Assert.Equal(1500m, await service.GetEffectiveAsync(new YearMonth(2026, 10)));
    }

    [Fact]
    public async Task SetAsync_SameMonthTwice_UpdatesInsteadOfDuplicating()
    {
        var service = CreateService();

        await service.SetAsync(new YearMonth(2026, 10), 1500);
        await service.SetAsync(new YearMonth(2026, 10), 1200);

        Assert.Equal(1, await _budgets.CountAsync());
        Assert.Equal(1200m, await service.GetEffectiveAsync(new YearMonth(2026, 10)));
    }

    [Fact]
    public async Task GetEffectiveAsync_MonthWithoutBudget_InheritsLatestPrevious()
    {
        var service = CreateService();
        await service.SetAsync(new YearMonth(2025, 11), 900);
        await service.SetAsync(new YearMonth(2026, 3), 1100);

        Assert.Equal(1100m, await service.GetEffectiveAsync(new YearMonth(2026, 10)));
        Assert.Equal(900m, await service.GetEffectiveAsync(new YearMonth(2026, 1)));
        Assert.Null(await service.GetEffectiveAsync(new YearMonth(2025, 10)));
        Assert.Null(await service.GetOwnAsync(new YearMonth(2026, 10)));
    }

    [Fact]
    public async Task SetAsync_NegativeAmount_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreateService().SetAsync(new YearMonth(2026, 10), -1));
    }
}

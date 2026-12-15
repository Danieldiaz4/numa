using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

public class CategoryBudgetServiceTests
{
    private static readonly Guid Food = Guid.NewGuid();
    private static readonly Guid Leisure = Guid.NewGuid();

    private readonly InMemoryRepository<CategoryBudget> _budgets = new();

    private CategoryBudgetService CreateService() => new(_budgets);

    [Fact]
    public async Task GetEffectiveAsync_NoBudgets_IsEmpty()
    {
        Assert.Empty(await CreateService().GetEffectiveAsync(new YearMonth(2026, 10)));
    }

    [Fact]
    public async Task SetAsync_ThenGet_ReturnsAmountPerCategory()
    {
        var service = CreateService();

        await service.SetAsync(new YearMonth(2026, 10), Food, 300);
        await service.SetAsync(new YearMonth(2026, 10), Leisure, 80);

        var effective = await service.GetEffectiveAsync(new YearMonth(2026, 10));
        Assert.Equal(300m, effective[Food]);
        Assert.Equal(80m, effective[Leisure]);
    }

    [Fact]
    public async Task SetAsync_SameMonthTwice_UpdatesInsteadOfDuplicating()
    {
        var service = CreateService();

        await service.SetAsync(new YearMonth(2026, 10), Food, 300);
        await service.SetAsync(new YearMonth(2026, 10), Food, 250);

        Assert.Equal(1, await _budgets.CountAsync());
        Assert.Equal(250m, (await service.GetEffectiveAsync(new YearMonth(2026, 10)))[Food]);
    }

    [Fact]
    public async Task GetEffectiveAsync_InheritsLatestPreviousPerCategory()
    {
        var service = CreateService();
        await service.SetAsync(new YearMonth(2026, 1), Food, 200);
        await service.SetAsync(new YearMonth(2026, 6), Food, 300);
        await service.SetAsync(new YearMonth(2026, 3), Leisure, 50);

        var october = await service.GetEffectiveAsync(new YearMonth(2026, 10));
        var february = await service.GetEffectiveAsync(new YearMonth(2026, 2));

        Assert.Equal(300m, october[Food]);
        Assert.Equal(50m, october[Leisure]);
        Assert.Equal(200m, february[Food]);
        Assert.False(february.ContainsKey(Leisure));
    }

    [Fact]
    public async Task SetAsync_Null_WithNothingToInherit_RemovesOwnBudget()
    {
        var service = CreateService();
        await service.SetAsync(new YearMonth(2026, 10), Food, 300);

        await service.SetAsync(new YearMonth(2026, 10), Food, null);

        Assert.Equal(0, await _budgets.CountAsync());
        Assert.Empty(await service.GetEffectiveAsync(new YearMonth(2026, 10)));
    }

    [Fact]
    public async Task SetAsync_Zero_StopsInheritanceFromThatMonthOn()
    {
        var service = CreateService();
        await service.SetAsync(new YearMonth(2026, 6), Food, 300);

        await service.SetAsync(new YearMonth(2026, 10), Food, 0);

        Assert.False((await service.GetEffectiveAsync(new YearMonth(2026, 10))).ContainsKey(Food));
        Assert.False((await service.GetEffectiveAsync(new YearMonth(2026, 12))).ContainsKey(Food));
        Assert.Equal(300m, (await service.GetEffectiveAsync(new YearMonth(2026, 9)))[Food]);
    }

    [Fact]
    public async Task SetAsync_NegativeAmount_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreateService().SetAsync(new YearMonth(2026, 10), Food, -1));
    }
}

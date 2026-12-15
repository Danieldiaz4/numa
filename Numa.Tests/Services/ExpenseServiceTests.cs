using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

public class ExpenseServiceTests
{
    private readonly InMemoryRepository<Expense> _expenses = new();

    private ExpenseService CreateService() => new(_expenses);

    [Fact]
    public async Task GetForMonthAsync_ReturnsOnlyThatMonthNewestFirst()
    {
        var service = CreateService();
        await service.SaveAsync(new Expense { Amount = 1, Date = new DateOnly(2026, 10, 3) });
        await service.SaveAsync(new Expense { Amount = 2, Date = new DateOnly(2026, 10, 20) });
        await service.SaveAsync(new Expense { Amount = 3, Date = new DateOnly(2026, 9, 30) });

        var october = await service.GetForMonthAsync(new YearMonth(2026, 10));

        Assert.Equal([2m, 1m], october.Select(e => e.Amount));
    }

    [Fact]
    public async Task SaveAsync_RoundsAmountAndNormalizesNote()
    {
        var expense = new Expense { Amount = 12.345m, Date = new DateOnly(2026, 10, 1), Note = "   " };

        await CreateService().SaveAsync(expense);

        var stored = await _expenses.GetByIdAsync(expense.Id);
        Assert.Equal(12.34m, stored!.Amount);
        Assert.Null(stored.Note);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task SaveAsync_NonPositiveAmount_Throws(decimal amount)
    {
        var expense = new Expense { Amount = amount, Date = new DateOnly(2026, 10, 1) };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreateService().SaveAsync(expense));
    }

    [Fact]
    public async Task SaveAsync_ExistingId_ReplacesExpense()
    {
        var service = CreateService();
        var expense = new Expense { Amount = 10, Date = new DateOnly(2026, 10, 1) };
        await service.SaveAsync(expense);

        expense.Amount = 15;
        await service.SaveAsync(expense);

        Assert.Equal(1, await _expenses.CountAsync());
        Assert.Equal(15m, (await _expenses.GetByIdAsync(expense.Id))!.Amount);
    }

    [Fact]
    public async Task DeleteAsync_RemovesExpense()
    {
        var service = CreateService();
        var expense = new Expense { Amount = 10, Date = new DateOnly(2026, 10, 1) };
        await service.SaveAsync(expense);

        await service.DeleteAsync(expense.Id);

        Assert.Equal(0, await _expenses.CountAsync());
    }
}

using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

/// <summary>Validaciones de importe y fecha en los servicios de escritura.</summary>
public class ValidationServiceTests
{
    private static readonly Guid Food = Guid.NewGuid();

    [Fact]
    public async Task ExpenseSave_AmountAboveMax_Throws()
    {
        var service = new ExpenseService(new InMemoryRepository<Expense>());
        var expense = new Expense { Amount = 1000000.01m, Date = new DateOnly(2026, 10, 1) };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SaveAsync(expense));
    }

    [Fact]
    public async Task ExpenseSave_DateBeforeMin_Throws()
    {
        var service = new ExpenseService(new InMemoryRepository<Expense>());
        var expense = new Expense { Amount = 10, Date = new DateOnly(1999, 12, 31) };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SaveAsync(expense));
    }

    [Fact]
    public async Task ExpenseSave_NoteLongerThanMax_IsTruncated()
    {
        var expenses = new InMemoryRepository<Expense>();
        var expense = new Expense { Amount = 10, Date = new DateOnly(2026, 10, 1), Note = new string('a', 300) };

        await new ExpenseService(expenses).SaveAsync(expense);

        var stored = await expenses.GetByIdAsync(expense.Id);
        Assert.Equal(ExpenseService.MaxNoteLength, stored!.Note!.Length);
    }

    [Fact]
    public async Task RecurringSave_AmountAboveMax_Throws()
    {
        var service = new RecurringExpenseService(new InMemoryRepository<RecurringExpense>(), new InMemoryRepository<Expense>());
        var item = new RecurringExpense { Amount = 1000000.01m, CategoryId = Food, StartDate = new DateOnly(2026, 1, 15) };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SaveAsync(item));
    }

    [Fact]
    public async Task RecurringSave_StartDateOutOfRange_Throws()
    {
        var service = new RecurringExpenseService(new InMemoryRepository<RecurringExpense>(), new InMemoryRepository<Expense>());
        var item = new RecurringExpense { Amount = 10, CategoryId = Food, StartDate = new DateOnly(2100, 1, 1) };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SaveAsync(item));
    }

    [Fact]
    public async Task BudgetSet_AboveMax_Throws()
    {
        var service = new BudgetService(new InMemoryRepository<MonthlyBudget>());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SetAsync(new YearMonth(2026, 10), 1000000.01m));
    }

    [Fact]
    public async Task CategoryBudgetSet_AboveMax_Throws()
    {
        var service = new CategoryBudgetService(new InMemoryRepository<CategoryBudget>());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.SetAsync(new YearMonth(2026, 10), Food, 1000000.01m));
    }
}

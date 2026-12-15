using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

public class RecurringExpenseServiceTests
{
    private readonly InMemoryRepository<RecurringExpense> _recurring = new();
    private readonly InMemoryRepository<Expense> _expenses = new();

    private RecurringExpenseService CreateService() => new(_recurring, _expenses);

    private static RecurringExpense NewRecurring(DateOnly start, RecurrenceFrequency frequency = RecurrenceFrequency.Monthly) => new()
    {
        Amount = 45.5m,
        CategoryId = Guid.NewGuid(),
        Frequency = frequency,
        StartDate = start,
        NextDate = start,
        Note = "Suscripción",
        PaymentMethod = PaymentMethod.Cash,
    };

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task SaveAsync_NonPositiveAmount_Throws(decimal amount)
    {
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        item.Amount = amount;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreateService().SaveAsync(item));
    }

    [Fact]
    public async Task SaveAsync_RoundsAmountToTwoDecimals()
    {
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        item.Amount = 12.346m;

        await CreateService().SaveAsync(item);

        Assert.Equal(12.35m, (await _recurring.GetByIdAsync(item.Id))!.Amount);
    }

    [Fact]
    public async Task SaveAsync_TrimsNote()
    {
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        item.Note = "  Alquiler  ";

        await CreateService().SaveAsync(item);

        Assert.Equal("Alquiler", (await _recurring.GetByIdAsync(item.Id))!.Note);
    }

    [Fact]
    public async Task SaveAsync_BlankNote_BecomesNull()
    {
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        item.Note = "   ";

        await CreateService().SaveAsync(item);

        Assert.Null((await _recurring.GetByIdAsync(item.Id))!.Note);
    }

    [Fact]
    public async Task SaveAsync_NoteLongerThanMax_IsTruncated()
    {
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        item.Note = new string('x', RecurringExpenseService.MaxNoteLength + 50);

        await CreateService().SaveAsync(item);

        Assert.Equal(RecurringExpenseService.MaxNoteLength, (await _recurring.GetByIdAsync(item.Id))!.Note!.Length);
    }

    [Fact]
    public async Task SaveAsync_NewItem_NextDateIsStartDateIgnoringIncomingValue()
    {
        var item = NewRecurring(new DateOnly(2026, 2, 10));
        item.NextDate = new DateOnly(2020, 1, 1);

        await CreateService().SaveAsync(item);

        Assert.Equal(new DateOnly(2026, 2, 10), (await _recurring.GetByIdAsync(item.Id))!.NextDate);
    }

    [Fact]
    public async Task GenerateDueAsync_OverdueOccurrences_AllAreGenerated()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);

        var generated = await service.GenerateDueAsync(new DateOnly(2026, 3, 15));

        Assert.Equal(3, generated);
        var dates = (await _expenses.GetAllAsync()).Select(e => e.Date).OrderBy(d => d);
        Assert.Equal([new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 15), new DateOnly(2026, 3, 15)], dates);
    }

    [Fact]
    public async Task GenerateDueAsync_CopiesFieldsAndLinksExpenseToRecurring()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);

        await service.GenerateDueAsync(new DateOnly(2026, 1, 15));

        var expense = (await _expenses.GetAllAsync()).Single();
        Assert.Equal(45.5m, expense.Amount);
        Assert.Equal(item.CategoryId, expense.CategoryId);
        Assert.Equal("Suscripción", expense.Note);
        Assert.Equal(PaymentMethod.Cash, expense.PaymentMethod);
        Assert.Equal(item.Id, expense.RecurringId);
    }

    [Fact]
    public async Task GenerateDueAsync_AdvancesNextDateBeyondToday()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);

        await service.GenerateDueAsync(new DateOnly(2026, 3, 15));

        Assert.Equal(new DateOnly(2026, 4, 15), (await _recurring.GetByIdAsync(item.Id))!.NextDate);
    }

    [Fact]
    public async Task GenerateDueAsync_PausedItem_GeneratesNothing()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);
        await service.SetActiveAsync(item.Id, false, new DateOnly(2026, 1, 20));

        var generated = await service.GenerateDueAsync(new DateOnly(2026, 3, 15));

        Assert.Equal(0, generated);
        Assert.Equal(0, await _expenses.CountAsync());
    }

    [Fact]
    public async Task GenerateDueAsync_FutureNextDate_GeneratesNothing()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 6, 1));
        await service.SaveAsync(item);

        var generated = await service.GenerateDueAsync(new DateOnly(2026, 3, 15));

        Assert.Equal(0, generated);
        Assert.Equal(0, await _expenses.CountAsync());
    }

    [Fact]
    public async Task GenerateDueAsync_CalledTwiceSameDay_DoesNotDuplicate()
    {
        var service = CreateService();
        var today = new DateOnly(2026, 3, 15);
        await service.SaveAsync(NewRecurring(new DateOnly(2026, 1, 15)));

        var first = await service.GenerateDueAsync(today);
        var second = await service.GenerateDueAsync(today);

        Assert.Equal(3, first);
        Assert.Equal(0, second);
        Assert.Equal(3, await _expenses.CountAsync());
    }

    [Fact]
    public async Task SetActiveAsync_Pause_SetsActiveFalse()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);

        await service.SetActiveAsync(item.Id, false, new DateOnly(2026, 1, 20));

        Assert.False((await _recurring.GetByIdAsync(item.Id))!.Active);
    }

    [Fact]
    public async Task SetActiveAsync_Resume_DoesNotRecoverPausedOccurrences()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);
        await service.SetActiveAsync(item.Id, false, new DateOnly(2026, 1, 20));

        await service.SetActiveAsync(item.Id, true, new DateOnly(2026, 4, 10));

        var stored = await _recurring.GetByIdAsync(item.Id);
        Assert.True(stored!.Active);
        Assert.Equal(new DateOnly(2026, 4, 15), stored.NextDate);

        var generated = await service.GenerateDueAsync(new DateOnly(2026, 4, 10));
        Assert.Equal(0, generated);
        Assert.Equal(0, await _expenses.CountAsync());
    }

    [Fact]
    public async Task SetActiveAsync_UnknownId_Throws()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetActiveAsync(Guid.NewGuid(), false, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public async Task DeleteAsync_RemovesRecurringKeepsGeneratedExpenses()
    {
        var service = CreateService();
        var item = NewRecurring(new DateOnly(2026, 1, 15));
        await service.SaveAsync(item);
        await service.GenerateDueAsync(new DateOnly(2026, 2, 15));

        await service.DeleteAsync(item.Id);

        Assert.Null(await _recurring.GetByIdAsync(item.Id));
        Assert.Equal(2, await _expenses.CountAsync());
        Assert.True((await _expenses.GetAllAsync()).All(e => e.RecurringId == item.Id));
    }

    [Fact]
    public async Task GetAllAsync_ActiveFirstThenByNextDate()
    {
        var service = CreateService();
        var today = new DateOnly(2026, 1, 1);

        var a = NewRecurring(new DateOnly(2026, 3, 1));
        await service.SaveAsync(a);

        var b = NewRecurring(new DateOnly(2026, 1, 1));
        await service.SaveAsync(b);
        await service.SetActiveAsync(b.Id, false, today);

        var c = NewRecurring(new DateOnly(2026, 2, 1));
        await service.SaveAsync(c);

        var d = NewRecurring(new DateOnly(2026, 1, 10));
        await service.SaveAsync(d);

        var result = await service.GetAllAsync();

        Assert.Equal([d.Id, c.Id, a.Id, b.Id], result.Select(r => r.Id));
    }
}

using System.Globalization;
using System.Text.Json;
using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

public class BackupServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 15, 10, 30, 0, TimeSpan.FromHours(1));

    private readonly InMemoryRepository<Category> _categories = new();
    private readonly InMemoryRepository<MonthlyBudget> _monthlyBudgets = new();
    private readonly InMemoryRepository<CategoryBudget> _categoryBudgets = new();
    private readonly InMemoryRepository<Expense> _expenses = new();
    private readonly InMemoryRepository<RecurringExpense> _recurring = new();

    private BackupService CreateService() =>
        new(_categories, _monthlyBudgets, _categoryBudgets, _expenses, _recurring);

    /// <summary>Datos válidos y coherentes; los tests los modifican para provocar cada rechazo.</summary>
    private static BackupData SampleData()
    {
        var food = new Category { Name = "Comida", Icon = "restaurant", Color = "#FF9800" };
        var transport = new Category { Name = "Transporte", Icon = "directions_bus", Color = "#2196F3" };
        var bus = new RecurringExpense
        {
            Amount = 45m,
            CategoryId = transport.Id,
            Frequency = RecurrenceFrequency.Monthly,
            StartDate = new DateOnly(2026, 10, 1),
            NextDate = new DateOnly(2026, 12, 1),
            Active = true,
            Note = "Abono",
            PaymentMethod = PaymentMethod.Transfer,
        };
        return new BackupData
        {
            ExportedAt = Now,
            Categories = [food, transport],
            MonthlyBudgets =
            [
                new MonthlyBudget { Year = 2026, Month = 10, TotalAmount = 1500 },
                new MonthlyBudget { Year = 2026, Month = 11, TotalAmount = 1600.5m },
            ],
            CategoryBudgets = [new CategoryBudget { Year = 2026, Month = 11, CategoryId = food.Id, Amount = 400 }],
            Expenses =
            [
                new Expense { Amount = 45m, CategoryId = transport.Id, Date = new DateOnly(2026, 10, 1), RecurringId = bus.Id, PaymentMethod = PaymentMethod.Transfer },
                new Expense { Amount = 12.5m, CategoryId = food.Id, Date = new DateOnly(2026, 11, 3), Note = "Pan; leche \"fresca\"", PaymentMethod = PaymentMethod.Cash },
            ],
            RecurringExpenses = [bus],
        };
    }

    private static string Json(BackupData data) => JsonSerializer.Serialize(data, BackupService.JsonOptions);

    private static void AssertRejected(BackupReadResult result)
    {
        Assert.False(result.IsValid);
        Assert.Null(result.Data);
        Assert.Null(result.Summary);
        Assert.NotNull(result.Error);
    }

    private async Task SeedAsync(BackupData data)
    {
        await _categories.SaveManyAsync(data.Categories);
        await _monthlyBudgets.SaveManyAsync(data.MonthlyBudgets);
        await _categoryBudgets.SaveManyAsync(data.CategoryBudgets);
        await _expenses.SaveManyAsync(data.Expenses);
        await _recurring.SaveManyAsync(data.RecurringExpenses);
    }

    private static async Task<List<T>> All<T>(InMemoryRepository<T> repository) where T : class, IEntity =>
        [.. await repository.GetAllAsync()];

    /// <summary>FileName formatea la fecha con la cultura actual: se fija es-ES para que el test no dependa de la máquina.</summary>
    private static string InSpanish(Func<string> action)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
        try
        {
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task ExportAsync_WritesFormatAndVersion()
    {
        var json = await CreateService().ExportAsync(Now);

        Assert.Contains("\"format\": \"numa-backup\"", json);
        Assert.Contains($"\"version\": {BackupService.CurrentVersion}", json);
    }

    [Fact]
    public async Task ExportAsync_ThenParse_KeepsAllData()
    {
        var sample = SampleData();
        await SeedAsync(sample);

        var result = BackupService.Parse(await CreateService().ExportAsync(Now));

        Assert.True(result.IsValid, result.Error);
        var data = result.Data!;
        Assert.Equivalent(sample.Categories, data.Categories);
        Assert.Equivalent(sample.MonthlyBudgets, data.MonthlyBudgets);
        Assert.Equivalent(sample.CategoryBudgets, data.CategoryBudgets);
        Assert.Equivalent(sample.Expenses, data.Expenses);
        Assert.Equivalent(sample.RecurringExpenses, data.RecurringExpenses);
    }

    [Fact]
    public async Task ExportAsync_ThenParse_SummaryMatchesStoredCounts()
    {
        await SeedAsync(SampleData());
        var service = CreateService();

        var result = BackupService.Parse(await service.ExportAsync(Now));

        var stored = await service.GetCurrentSummaryAsync();
        Assert.Equal(new BackupSummary(Now, stored.Categories, stored.MonthlyBudgets, stored.CategoryBudgets, stored.Expenses, stored.RecurringExpenses), result.Summary);
        Assert.Equal(new BackupSummary(Now, 2, 2, 1, 2, 1), result.Summary);
    }

    [Fact]
    public async Task ExportAsync_OrdersExpensesByDate()
    {
        var sample = SampleData();
        sample.Expenses.Reverse();
        await SeedAsync(sample);

        var result = BackupService.Parse(await CreateService().ExportAsync(Now));

        Assert.Equal(
            [new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 3)],
            result.Data!.Expenses.Select(e => e.Date));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyContent_Fails(string? json)
    {
        var result = BackupService.Parse(json);

        AssertRejected(result);
        Assert.Equal("El archivo está vacío.", result.Error);
    }

    [Theory]
    [InlineData("{ esto no es json")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{\"expenses\": 5}")]
    public void Parse_MalformedJson_Fails(string json) => AssertRejected(BackupService.Parse(json));

    [Fact]
    public void Parse_WrongFormat_Fails()
    {
        var data = SampleData();
        data.Format = "otra-app";

        var result = BackupService.Parse(Json(data));

        AssertRejected(result);
        Assert.Equal("El archivo no es una copia de seguridad de Numa.", result.Error);
    }

    [Fact]
    public void Parse_VersionZero_Fails()
    {
        var data = SampleData();
        data.Version = 0;

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Fact]
    public void Parse_VersionNewerThanCurrent_Fails()
    {
        var data = SampleData();
        data.Version = BackupService.CurrentVersion + 1;

        var result = BackupService.Parse(Json(data));

        AssertRejected(result);
        Assert.Contains("más nueva", result.Error);
    }

    [Fact]
    public void Parse_RepeatedIds_Fails()
    {
        var data = SampleData();
        data.Categories.Add(new Category { Id = data.Categories[0].Id, Name = "Otra" });

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Fact]
    public void Parse_CategoryWithoutName_Fails()
    {
        var data = SampleData();
        data.Categories[0].Name = "   ";

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Parse_ExpenseWithNonPositiveAmount_Fails(decimal amount)
    {
        var data = SampleData();
        data.Expenses[0].Amount = amount;

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Fact]
    public void Parse_ExpenseWithUnknownCategory_Fails()
    {
        var data = SampleData();
        data.Expenses[0].CategoryId = Guid.NewGuid();

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Fact]
    public void Parse_TwoBudgetsForSameMonth_Fails()
    {
        var data = SampleData();
        data.MonthlyBudgets.Add(new MonthlyBudget { Year = 2026, Month = 11, TotalAmount = 1 });

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Fact]
    public void Parse_CategoryBudgetForUnknownCategory_Fails()
    {
        var data = SampleData();
        data.CategoryBudgets[0].CategoryId = Guid.NewGuid();

        AssertRejected(BackupService.Parse(Json(data)));
    }

    [Fact]
    public void Parse_MissingLists_CountAsEmpty()
    {
        var result = BackupService.Parse("{\"format\":\"numa-backup\",\"version\":1}");

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(new BackupSummary(default, 0, 0, 0, 0, 0), result.Summary);
    }

    [Fact]
    public void Parse_NullLists_CountAsEmpty()
    {
        var result = BackupService.Parse("{\"format\":\"numa-backup\",\"version\":1,\"categories\":null,\"expenses\":null}");

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(new BackupSummary(default, 0, 0, 0, 0, 0), result.Summary);
    }

    [Fact]
    public async Task ImportAsync_ReplacesStoredDataWithBackupContent()
    {
        var sample = SampleData();
        var old = new Category { Name = "Antigua" };
        await _categories.SaveAsync(old);
        await _monthlyBudgets.SaveAsync(new MonthlyBudget { Year = 2026, Month = 9, TotalAmount = 100 });
        await _categoryBudgets.SaveAsync(new CategoryBudget { Year = 2026, Month = 9, CategoryId = old.Id, Amount = 50 });
        await _expenses.SaveAsync(new Expense { Amount = 5, CategoryId = old.Id, Date = new DateOnly(2026, 9, 1) });
        // Mismo Id que un gasto de la copia: debe quedar con el contenido de la copia.
        await _expenses.SaveAsync(new Expense { Id = sample.Expenses[1].Id, Amount = 999, CategoryId = old.Id, Date = new DateOnly(2026, 9, 2) });
        await _recurring.SaveAsync(new RecurringExpense { Amount = 1, CategoryId = old.Id, StartDate = new DateOnly(2026, 9, 1), NextDate = new DateOnly(2026, 10, 1) });

        await CreateService().ImportAsync(sample);

        Assert.Equivalent(sample.Categories, await All(_categories));
        Assert.Equivalent(sample.MonthlyBudgets, await All(_monthlyBudgets));
        Assert.Equivalent(sample.CategoryBudgets, await All(_categoryBudgets));
        Assert.Equivalent(sample.Expenses, await All(_expenses));
        Assert.Equivalent(sample.RecurringExpenses, await All(_recurring));
        Assert.Equal(new BackupSummary(default, 2, 2, 1, 2, 1), await CreateService().GetCurrentSummaryAsync());
    }

    [Fact]
    public async Task ImportAsync_InvalidData_ThrowsAndKeepsStoredData()
    {
        var old = new Category { Name = "Antigua" };
        await _categories.SaveAsync(old);
        await _expenses.SaveAsync(new Expense { Amount = 5, CategoryId = old.Id, Date = new DateOnly(2026, 9, 1) });
        var invalid = SampleData();
        invalid.Expenses[0].CategoryId = Guid.NewGuid();

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().ImportAsync(invalid));

        Assert.Equal([old.Id], (await All(_categories)).Select(c => c.Id));
        Assert.Equal(1, await _expenses.CountAsync());
        Assert.Equal(0, await _monthlyBudgets.CountAsync());
        Assert.Equal(0, await _recurring.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_NullData_Throws() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateService().ImportAsync(null!));

    [Fact]
    public async Task ImportAsync_TrimsCategoryNames()
    {
        var data = new BackupData { Categories = [new Category { Name = "  Comida  " }] };

        await CreateService().ImportAsync(data);

        Assert.Equal("Comida", Assert.Single(await All(_categories)).Name);
    }

    [Fact]
    public void FileName_UsesDate() =>
        Assert.Equal("numa-copia-2026-11-15.json", InSpanish(() => BackupService.FileName(new DateOnly(2026, 11, 15))));
}

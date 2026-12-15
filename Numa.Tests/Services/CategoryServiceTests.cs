using Numa.Core.Models;
using Numa.Core.Services;
using Numa.Tests.Fakes;

namespace Numa.Tests.Services;

public class CategoryServiceTests
{
    private readonly InMemoryRepository<Category> _categories = new();
    private readonly InMemoryRepository<Expense> _expenses = new();
    private readonly InMemoryRepository<RecurringExpense> _recurring = new();
    private readonly InMemoryRepository<CategoryBudget> _budgets = new();

    private CategoryService CreateService() => new(_categories, _expenses, _recurring, _budgets);

    private async Task<Category> AddCategoryAsync(string name)
    {
        var category = new Category { Name = name, Icon = "home", Color = "#000000" };
        await _categories.SaveAsync(category);
        return category;
    }

    [Fact]
    public async Task GetAllAsync_SortsByNameIgnoringCase()
    {
        await AddCategoryAsync("ocio");
        await AddCategoryAsync("Comida");
        await AddCategoryAsync("Transporte");

        var names = (await CreateService().GetAllAsync()).Select(c => c.Name);

        Assert.Equal(["Comida", "ocio", "Transporte"], names);
    }

    [Fact]
    public async Task SaveAsync_TrimsName()
    {
        var category = new Category { Name = "  Mascotas  " };

        await CreateService().SaveAsync(category);

        Assert.Equal("Mascotas", (await _categories.GetByIdAsync(category.Id))!.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Un nombre larguísimo que no cabe")]
    public async Task SaveAsync_InvalidName_Throws(string name)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().SaveAsync(new Category { Name = name }));
    }

    [Fact]
    public async Task SaveAsync_DuplicateNameIgnoringCase_Throws()
    {
        await AddCategoryAsync("Comida");

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SaveAsync(new Category { Name = " comida" }));
    }

    [Fact]
    public async Task SaveAsync_RenamingKeepingSameName_IsAllowed()
    {
        var category = await AddCategoryAsync("Comida");
        category.Color = "#FFFFFF";

        await CreateService().SaveAsync(category);

        Assert.Equal("#FFFFFF", (await _categories.GetByIdAsync(category.Id))!.Color);
    }

    [Fact]
    public async Task CountUsagesAsync_CountsExpensesAndRecurring()
    {
        var food = await AddCategoryAsync("Comida");
        var other = await AddCategoryAsync("Otros");
        await _expenses.SaveManyAsync([new Expense { CategoryId = food.Id }, new Expense { CategoryId = food.Id }, new Expense { CategoryId = other.Id }]);
        await _recurring.SaveAsync(new RecurringExpense { CategoryId = food.Id });

        Assert.Equal(3, await CreateService().CountUsagesAsync(food.Id));
    }

    [Fact]
    public async Task DeleteAsync_UnusedCategory_DeletesItAndItsBudgets()
    {
        var food = await AddCategoryAsync("Comida");
        var other = await AddCategoryAsync("Otros");
        await _budgets.SaveManyAsync([
            new CategoryBudget { CategoryId = food.Id, Year = 2026, Month = 10, Amount = 100 },
            new CategoryBudget { CategoryId = other.Id, Year = 2026, Month = 10, Amount = 50 },
        ]);

        await CreateService().DeleteAsync(food.Id);

        Assert.Null(await _categories.GetByIdAsync(food.Id));
        Assert.Equal(other.Id, Assert.Single(await _budgets.GetAllAsync()).CategoryId);
    }

    [Fact]
    public async Task DeleteAsync_UsedCategoryWithoutDestination_ThrowsAndKeepsEverything()
    {
        var food = await AddCategoryAsync("Comida");
        await _expenses.SaveAsync(new Expense { CategoryId = food.Id });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().DeleteAsync(food.Id));

        Assert.NotNull(await _categories.GetByIdAsync(food.Id));
    }

    [Fact]
    public async Task DeleteAsync_UsedCategory_MovesExpensesAndRecurringToDestination()
    {
        var food = await AddCategoryAsync("Comida");
        var other = await AddCategoryAsync("Otros");
        await _expenses.SaveManyAsync([new Expense { CategoryId = food.Id }, new Expense { CategoryId = other.Id }]);
        await _recurring.SaveAsync(new RecurringExpense { CategoryId = food.Id });

        await CreateService().DeleteAsync(food.Id, other.Id);

        Assert.Null(await _categories.GetByIdAsync(food.Id));
        Assert.All(await _expenses.GetAllAsync(), e => Assert.Equal(other.Id, e.CategoryId));
        Assert.All(await _recurring.GetAllAsync(), r => Assert.Equal(other.Id, r.CategoryId));
    }

    [Fact]
    public async Task DeleteAsync_MovingToItself_Throws()
    {
        var food = await AddCategoryAsync("Comida");

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().DeleteAsync(food.Id, food.Id));
    }

    [Fact]
    public async Task DeleteAsync_MovingToMissingCategory_Throws()
    {
        var food = await AddCategoryAsync("Comida");

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().DeleteAsync(food.Id, Guid.NewGuid()));
    }
}

using Numa.Core.Data;
using Numa.Core.Models;
using Numa.Tests.Fakes;

namespace Numa.Tests.Data;

public class CategorySeederTests
{
    private readonly InMemoryRepository<Category> _categories = new();
    private readonly InMemorySettingsStore _settings = new();

    private CategorySeeder CreateSeeder() => new(_categories, _settings);

    [Fact]
    public async Task SeedAsync_EmptyStore_AddsDefaultCategories()
    {
        await CreateSeeder().SeedAsync();

        var all = await _categories.GetAllAsync();
        Assert.Equal(DefaultCategories.Create().Count, all.Count);
        Assert.Contains(all, c => c.Name == "Comida");
    }

    [Fact]
    public async Task SeedAsync_RunTwice_DoesNotDuplicate()
    {
        await CreateSeeder().SeedAsync();
        await CreateSeeder().SeedAsync();

        Assert.Equal(DefaultCategories.Create().Count, await _categories.CountAsync());
    }

    [Fact]
    public async Task SeedAsync_AfterUserDeletedAll_DoesNotReseed()
    {
        await CreateSeeder().SeedAsync();
        foreach (var category in await _categories.GetAllAsync())
            await _categories.DeleteAsync(category.Id);

        await CreateSeeder().SeedAsync();

        Assert.Equal(0, await _categories.CountAsync());
    }

    [Fact]
    public async Task SeedAsync_ExistingCategories_KeepsThemUntouched()
    {
        var own = new Category { Name = "Mascotas" };
        await _categories.SaveAsync(own);

        await CreateSeeder().SeedAsync();

        var all = await _categories.GetAllAsync();
        Assert.Single(all);
        Assert.Equal(own.Id, all[0].Id);
        Assert.NotNull(await _settings.GetAsync(CategorySeeder.SeededKey));
    }

    [Fact]
    public void DefaultCategories_HaveUniqueIdsAndNamesAndAreComplete()
    {
        var defaults = DefaultCategories.Create();

        Assert.Equal(defaults.Count, defaults.Select(c => c.Id).Distinct().Count());
        Assert.Equal(defaults.Count, defaults.Select(c => c.Name).Distinct().Count());
        Assert.All(defaults, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.Icon));
            Assert.Matches("^#[0-9A-F]{6}$", c.Color);
        });
    }

    [Fact]
    public void DefaultCategories_ReturnsNewInstancesEachCall()
    {
        Assert.NotSame(DefaultCategories.Create()[0], DefaultCategories.Create()[0]);
    }
}

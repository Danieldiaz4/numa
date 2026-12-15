using Numa.Core.Models;

namespace Numa.Core.Data;

/// <summary>
/// Precarga las categorías por defecto una sola vez. Si el usuario las borra después,
/// no se vuelven a crear.
/// </summary>
public sealed class CategorySeeder(IRepository<Category> categories, ISettingsStore settings)
{
    public const string SeededKey = "seed.categories";

    public async Task SeedAsync()
    {
        if (await settings.GetAsync(SeededKey) is not null)
            return;

        if (await categories.CountAsync() == 0)
            await categories.SaveManyAsync(DefaultCategories.Create());

        await settings.SetAsync(SeededKey, "1");
    }
}

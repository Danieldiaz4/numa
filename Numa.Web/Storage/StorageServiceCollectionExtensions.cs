using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Web.Storage;

public static class StorageServiceCollectionExtensions
{
    /// <summary>
    /// Registra los repositorios sobre IndexedDB. Los nombres de almacén deben coincidir con STORES en numaDb.js.
    /// </summary>
    public static IServiceCollection AddIndexedDbStorage(this IServiceCollection services)
    {
        services.AddSingleton<IndexedDb>();
        services.AddSingleton<ISettingsStore, IndexedDbSettingsStore>();

        services.AddRepository<Category>("categories");
        services.AddRepository<MonthlyBudget>("monthlyBudgets");
        services.AddRepository<CategoryBudget>("categoryBudgets");
        services.AddRepository<Expense>("expenses");
        services.AddRepository<RecurringExpense>("recurringExpenses");
        services.AddRepository<MonthlyIncome>("monthlyIncomes");
        services.AddRepository<SavingsGoal>("savingsGoals");

        services.AddSingleton<CategorySeeder>();
        return services;
    }

    private static void AddRepository<T>(this IServiceCollection services, string storeName)
        where T : class, IEntity =>
        services.AddSingleton<IRepository<T>>(sp =>
            new IndexedDbRepository<T>(sp.GetRequiredService<IndexedDb>(), storeName));
}

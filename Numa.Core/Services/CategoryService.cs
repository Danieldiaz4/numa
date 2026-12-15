using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Alta, edición y borrado de categorías. Al borrar una categoría en uso, sus gastos se mueven a otra
/// para que ninguno quede huérfano.
/// </summary>
public sealed class CategoryService(
    IRepository<Category> categories,
    IRepository<Expense> expenses,
    IRepository<RecurringExpense> recurring,
    IRepository<CategoryBudget> categoryBudgets)
{
    public const int MaxNameLength = 30;

    /// <summary>Categorías ordenadas alfabéticamente.</summary>
    public async Task<IReadOnlyList<Category>> GetAllAsync() =>
        (await categories.GetAllAsync()).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Si ya existe otra categoría con ese nombre (sin distinguir mayúsculas).</summary>
    public async Task<bool> IsNameTakenAsync(string name, Guid exceptId)
    {
        var trimmed = name.Trim();
        return (await categories.GetAllAsync())
            .Any(c => c.Id != exceptId && string.Equals(c.Name.Trim(), trimmed, StringComparison.CurrentCultureIgnoreCase));
    }

    public async Task SaveAsync(Category category)
    {
        var name = category.Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
            throw new ArgumentException("La categoría necesita un nombre.");
        if (name.Length > MaxNameLength)
            throw new ArgumentException($"El nombre no puede pasar de {MaxNameLength} caracteres.");
        if (await IsNameTakenAsync(name, category.Id))
            throw new InvalidOperationException($"Ya existe una categoría llamada «{name}».");

        category.Name = name;
        await categories.SaveAsync(category);
    }

    /// <summary>Gastos (puntuales y recurrentes) que usan la categoría.</summary>
    public async Task<int> CountUsagesAsync(Guid categoryId) =>
        (await expenses.GetAllAsync()).Count(e => e.CategoryId == categoryId)
        + (await recurring.GetAllAsync()).Count(r => r.CategoryId == categoryId);

    /// <summary>
    /// Borra la categoría y sus presupuestos. Si está en uso hay que indicar <paramref name="moveTo"/>,
    /// la categoría que recibirá sus gastos.
    /// </summary>
    public async Task DeleteAsync(Guid id, Guid? moveTo = null)
    {
        if (moveTo == id)
            throw new ArgumentException("Los gastos no pueden moverse a la misma categoría que se borra.", nameof(moveTo));
        if (moveTo is Guid target && await categories.GetByIdAsync(target) is null)
            throw new ArgumentException("La categoría de destino no existe.", nameof(moveTo));

        var affectedExpenses = (await expenses.GetAllAsync()).Where(e => e.CategoryId == id).ToList();
        var affectedRecurring = (await recurring.GetAllAsync()).Where(r => r.CategoryId == id).ToList();

        if (affectedExpenses.Count + affectedRecurring.Count > 0)
        {
            if (moveTo is not Guid destination)
                throw new InvalidOperationException("La categoría tiene gastos: indica a qué categoría moverlos.");

            // Primero se mueven los gastos: si algo falla a medias, la categoría sigue existiendo.
            affectedExpenses.ForEach(e => e.CategoryId = destination);
            affectedRecurring.ForEach(r => r.CategoryId = destination);
            await expenses.SaveManyAsync(affectedExpenses);
            await recurring.SaveManyAsync(affectedRecurring);
        }

        foreach (var budget in (await categoryBudgets.GetAllAsync()).Where(b => b.CategoryId == id).ToList())
            await categoryBudgets.DeleteAsync(budget.Id);

        await categories.DeleteAsync(id);
    }
}

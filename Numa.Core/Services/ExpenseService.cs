using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

public sealed class ExpenseService(IRepository<Expense> expenses)
{
    public const int MaxNoteLength = 200;

    /// <summary>Gastos del mes, del más reciente al más antiguo.</summary>
    public async Task<IReadOnlyList<Expense>> GetForMonthAsync(YearMonth month) =>
        (await expenses.GetAllAsync())
            .Where(e => month.Contains(e.Date))
            .OrderByDescending(e => e.Date)
            .ToList();

    /// <summary>
    /// Gastos de los meses entre <paramref name="first"/> y <paramref name="last"/>, ambos incluidos,
    /// del más reciente al más antiguo.
    /// </summary>
    public async Task<IReadOnlyList<Expense>> GetForMonthsAsync(YearMonth first, YearMonth last) =>
        (await expenses.GetAllAsync())
            .Where(e => e.Date >= first.FirstDay && e.Date <= last.LastDay)
            .OrderByDescending(e => e.Date)
            .ToList();

    /// <summary>Todos los gastos, del más reciente al más antiguo.</summary>
    public async Task<IReadOnlyList<Expense>> GetAllAsync() =>
        (await expenses.GetAllAsync()).OrderByDescending(e => e.Date).ToList();

    /// <summary>
    /// Valida y normaliza: importe redondeado a céntimos dentro de <see cref="AmountRules"/>, fecha dentro de
    /// <see cref="ExpenseDates"/> y nota sin espacios sobrantes, recortada a <see cref="MaxNoteLength"/>.
    /// </summary>
    public Task SaveAsync(Expense expense)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expense.Amount);
        expense.Amount = Math.Round(expense.Amount, 2);
        AmountRules.EnsureValid(expense.Amount, allowZero: false, nameof(expense));
        ExpenseDates.EnsureValid(expense.Date, nameof(expense));
        expense.Note = string.IsNullOrWhiteSpace(expense.Note) ? null : expense.Note.Trim();
        if (expense.Note?.Length > MaxNoteLength)
            expense.Note = expense.Note[..MaxNoteLength];
        return expenses.SaveAsync(expense);
    }

    public Task DeleteAsync(Guid id) => expenses.DeleteAsync(id);
}

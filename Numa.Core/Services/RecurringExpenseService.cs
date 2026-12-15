using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Gastos recurrentes y generación de sus gastos vencidos. Al borrar un recurrente, los gastos que ya
/// generó se conservan (con su <see cref="Expense.RecurringId"/>, que solo indica de dónde salieron).
/// </summary>
public sealed class RecurringExpenseService(IRepository<RecurringExpense> recurring, IRepository<Expense> expenses)
{
    public const int MaxNoteLength = 200;

    /// <summary>Recurrentes: primero los activos, por próxima fecha.</summary>
    public async Task<IReadOnlyList<RecurringExpense>> GetAllAsync() =>
        (await recurring.GetAllAsync())
            .OrderByDescending(r => r.Active)
            .ThenBy(r => r.NextDate)
            .ToList();

    /// <summary>
    /// Valida, normaliza y guarda. En uno nuevo, <see cref="RecurringExpense.NextDate"/> pasa a ser la fecha de inicio
    /// (si es pasada, <see cref="GenerateDueAsync"/> apuntará las ocurrencias atrasadas). Al editar, si cambian el
    /// inicio o la frecuencia, se toma la primera ocurrencia nueva que no sea anterior a la próxima fecha que tenía,
    /// para no repetir periodos ya generados.
    /// </summary>
    public async Task SaveAsync(RecurringExpense item)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(item.Amount);
        if (!Enum.IsDefined(item.Frequency))
            throw new ArgumentOutOfRangeException(nameof(item), item.Frequency, "Frecuencia no válida.");

        item.Amount = Math.Round(item.Amount, 2);
        AmountRules.EnsureValid(item.Amount, allowZero: false, nameof(item));
        ExpenseDates.EnsureValid(item.StartDate, nameof(item));
        item.Note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim();
        if (item.Note?.Length > MaxNoteLength)
            item.Note = item.Note[..MaxNoteLength];

        var existing = await recurring.GetByIdAsync(item.Id);
        item.NextDate = existing switch
        {
            null => item.StartDate,
            _ when existing.StartDate == item.StartDate && existing.Frequency == item.Frequency =>
                RecurrenceCalculator.FirstOnOrAfter(item.StartDate, item.Frequency, existing.NextDate),
            _ => RecurrenceCalculator.FirstOnOrAfter(item.StartDate, item.Frequency,
                existing.NextDate > item.StartDate ? existing.NextDate : item.StartDate),
        };

        await recurring.SaveAsync(item);
    }

    public Task DeleteAsync(Guid id) => recurring.DeleteAsync(id);

    /// <summary>
    /// Pausa o reanuda. Al reanudar no se recuperan las ocurrencias del tiempo en pausa: la próxima fecha pasa a ser
    /// la primera ocurrencia desde <paramref name="today"/> (incluido) si la que tenía ya quedó atrás.
    /// </summary>
    public async Task SetActiveAsync(Guid id, bool active, DateOnly today)
    {
        var item = await recurring.GetByIdAsync(id) ?? throw new InvalidOperationException("El gasto recurrente no existe.");
        if (item.Active == active)
            return;

        item.Active = active;
        if (active && item.NextDate < today)
            item.NextDate = RecurrenceCalculator.FirstOnOrAfter(item.StartDate, item.Frequency, today);
        await recurring.SaveAsync(item);
    }

    /// <summary>
    /// Crea un gasto por cada ocurrencia con fecha hasta <paramref name="today"/> (incluido) de los recurrentes activos,
    /// avanza su próxima fecha y devuelve cuántos gastos ha creado. Es idempotente: una segunda llamada el mismo día
    /// no genera nada, y los ids de los gastos son deterministas (recurrente + fecha), así que si se corta a medias
    /// y se repite, se sobrescriben en lugar de duplicarse.
    /// </summary>
    public async Task<int> GenerateDueAsync(DateOnly today)
    {
        var generated = 0;
        foreach (var item in (await recurring.GetAllAsync()).Where(r => r.Active && r.NextDate <= today && r.Amount > 0))
        {
            var due = RecurrenceCalculator.Between(item.StartDate, item.Frequency, item.NextDate, today)
                .Select(date => new Expense
                {
                    Id = ExpenseIdFor(item.Id, date),
                    Amount = item.Amount,
                    CategoryId = item.CategoryId,
                    Date = date,
                    Note = item.Note,
                    PaymentMethod = item.PaymentMethod,
                    RecurringId = item.Id,
                })
                .ToList();

            // Primero los gastos y después la próxima fecha: si algo falla entre medias, se regeneran los mismos ids.
            if (due.Count > 0)
                await expenses.SaveManyAsync(due);
            item.NextDate = RecurrenceCalculator.NextAfter(item.StartDate, item.Frequency, today);
            await recurring.SaveAsync(item);
            generated += due.Count;
        }
        return generated;
    }

    /// <summary>Id estable para la ocurrencia de <paramref name="date"/>: el del recurrente mezclado con el día.</summary>
    private static Guid ExpenseIdFor(Guid recurringId, DateOnly date)
    {
        Span<byte> bytes = stackalloc byte[16];
        recurringId.TryWriteBytes(bytes);
        var day = date.DayNumber;
        for (var i = 0; i < 4; i++)
            bytes[i] ^= (byte)(day >> (8 * i));
        return new Guid(bytes);
    }
}

using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>Gasto habitual que se ofrece al escribir la nota: se rellena con un toque.</summary>
public sealed record ExpenseSuggestion(string Note, decimal Amount, Guid CategoryId, PaymentMethod PaymentMethod);

/// <summary>Sugerencias de gastos repetidos a partir de la nota que se está escribiendo.</summary>
public static class ExpenseSuggestions
{
    public const int MinLength = 2;

    /// <summary>
    /// Gastos anteriores cuya nota contiene <paramref name="text"/> (sin distinguir mayúsculas), uno por nota
    /// distinta y tomando el más reciente, ordenados de más a menos usados. Vacío si el texto tiene menos de
    /// <see cref="MinLength"/> caracteres.
    /// </summary>
    public static IReadOnlyList<ExpenseSuggestion> ForNote(IEnumerable<Expense> expenses, string? text, int max = 3)
    {
        var query = text?.Trim();
        if (string.IsNullOrEmpty(query) || query.Length < MinLength)
            return [];

        return expenses
            .Where(e => e.Note is not null && e.Note.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .GroupBy(e => e.Note!.Trim(), StringComparer.CurrentCultureIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Max(e => e.Date))
            .Take(max)
            .Select(g => g.MaxBy(e => e.Date)!)
            .Select(e => new ExpenseSuggestion(e.Note!.Trim(), e.Amount, e.CategoryId, e.PaymentMethod))
            .ToList();
    }
}

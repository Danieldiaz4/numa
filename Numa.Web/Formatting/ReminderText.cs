using Numa.Core.Models;

namespace Numa.Web.Formatting;

/// <summary>Texto de la notificación de cargos de mañana. Debe coincidir con el de <c>js/numaReminders.js</c>.</summary>
public static class ReminderText
{
    private const int MaxLines = 4;

    public static (string Title, string Body) ForTomorrow(IReadOnlyList<RecurringExpense> due, IReadOnlyDictionary<Guid, Category> categories)
    {
        var lines = due.Take(MaxLines)
            .Select(r => $"{r.Note ?? categories.GetValueOrDefault(r.CategoryId)?.Name ?? "Gasto recurrente"} · {Format.Money(r.Amount)}")
            .ToList();
        if (due.Count > MaxLines)
            lines.Add($"y {due.Count - MaxLines} más");
        var title = due.Count == 1 ? "Mañana se cobra un gasto recurrente" : $"Mañana se cobran {due.Count} gastos recurrentes";
        return (title, string.Join('\n', lines));
    }
}

using System.Globalization;
using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Recordatorio de los gastos recurrentes que se cobran al día siguiente, como mucho uno al día.
/// </summary>
/// <remarks>
/// Las claves las comparte el service worker (<c>js/numaReminders.js</c>), que hace la misma comprobación en segundo
/// plano donde el navegador lo permite: si se cambian aquí, hay que cambiarlas también allí.
/// </remarks>
public sealed class ReminderService(ISettingsStore settings, IRepository<RecurringExpense> recurring)
{
    public const string EnabledKey = "notifications.enabled";
    public const string LastNotifiedKey = "notifications.lastUpcoming";

    public async Task<bool> IsEnabledAsync() => await settings.GetAsync(EnabledKey) == "1";

    public Task SetEnabledAsync(bool enabled) => settings.SetAsync(EnabledKey, enabled ? "1" : "0");

    /// <summary>Recurrentes activos cuya próxima fecha es mañana, de mayor a menor importe.</summary>
    public static IReadOnlyList<RecurringExpense> DueTomorrow(IEnumerable<RecurringExpense> items, DateOnly today) =>
        items.Where(r => r.Active && r.Amount > 0 && r.NextDate == today.AddDays(1))
            .OrderByDescending(r => r.Amount)
            .ToList();

    /// <summary>
    /// Lo que hay que recordar hoy: vacío si los avisos están desactivados, si ya se avisó hoy o si mañana no se cobra nada.
    /// </summary>
    public async Task<IReadOnlyList<RecurringExpense>> GetPendingAsync(DateOnly today)
    {
        if (!await IsEnabledAsync() || await settings.GetAsync(LastNotifiedKey) == Key(today))
            return [];
        return DueTomorrow(await recurring.GetAllAsync(), today);
    }

    public Task MarkNotifiedAsync(DateOnly today) => settings.SetAsync(LastNotifiedKey, Key(today));

    private static string Key(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

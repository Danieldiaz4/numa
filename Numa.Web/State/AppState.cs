using Numa.Core.Models;

namespace Numa.Web.State;

/// <summary>
/// Estado compartido entre páginas: el mes seleccionado y el aviso de que los datos han cambiado
/// (por ejemplo, al añadir un gasto desde el botón flotante).
/// </summary>
public sealed class AppState(TimeProvider time)
{
    private YearMonth? _month;

    public DateOnly Today => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    public YearMonth Month => _month ?? YearMonth.From(Today);

    public bool IsCurrentMonth => Month == YearMonth.From(Today);

    /// <summary>Última categoría usada, para preseleccionarla en el siguiente gasto.</summary>
    public Guid? LastCategoryId { get; set; }

    /// <summary>Se dispara al cambiar de mes o al modificarse presupuestos o gastos.</summary>
    public event Action? Changed;

    public void SetMonth(YearMonth month)
    {
        if (month == Month)
            return;
        _month = month;
        Changed?.Invoke();
    }

    public void NotifyDataChanged() => Changed?.Invoke();

    /// <summary>Fecha por defecto para un gasto nuevo: hoy si estamos en el mes actual, si no el día 1 del mes visto.</summary>
    public DateOnly DefaultExpenseDate => Month.Contains(Today) ? Today : Month.FirstDay;
}

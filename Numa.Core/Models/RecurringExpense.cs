namespace Numa.Core.Models;

/// <summary>
/// Gasto que se repite. Las ocurrencias se calculan siempre desde <see cref="StartDate"/>
/// (ver <c>RecurrenceCalculator</c>); <see cref="NextDate"/> es la primera que aún no se ha generado.
/// </summary>
public class RecurringExpense : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public decimal Amount { get; set; }
    public Guid CategoryId { get; set; }
    public RecurrenceFrequency Frequency { get; set; } = RecurrenceFrequency.Monthly;
    public DateOnly StartDate { get; set; }
    public DateOnly NextDate { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>Nota que se copia a cada gasto generado. Puede faltar en registros antiguos.</summary>
    public string? Note { get; set; }

    /// <summary>Forma de pago de los gastos generados. Los registros antiguos sin ella quedan en tarjeta.</summary>
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Card;
}

namespace Numa.Core.Models;

public class Expense : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public decimal Amount { get; set; }
    public Guid CategoryId { get; set; }
    public DateOnly Date { get; set; }
    public string? Note { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Card;
    public Guid? RecurringId { get; set; }
}

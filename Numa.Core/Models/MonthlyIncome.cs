namespace Numa.Core.Models;

/// <summary>Ingresos previstos de un mes (nómina y similares), para calcular el ahorro.</summary>
public class MonthlyIncome : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Amount { get; set; }
}

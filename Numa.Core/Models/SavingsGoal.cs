namespace Numa.Core.Models;

/// <summary>Meta de ahorro ("Vacaciones: 1.200 €") con lo apartado hasta ahora y una fecha límite opcional.</summary>
public class SavingsGoal : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public decimal SavedAmount { get; set; }

    /// <summary>Fecha para la que se quiere tener el dinero; null si no hay prisa.</summary>
    public DateOnly? Deadline { get; set; }
}

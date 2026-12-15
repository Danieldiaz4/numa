namespace Numa.Core.Services;

/// <summary>Ahorro del mes: ingresos menos lo gastado.</summary>
public sealed record MonthSavings(decimal Income, decimal Spent)
{
    /// <summary>Lo que sobra; negativo si se ha gastado más de lo ingresado.</summary>
    public decimal Savings => Income - Spent;

    /// <summary>Fracción de los ingresos que se ahorra (0,25 = 25 %). Null si no hay ingresos.</summary>
    public decimal? Rate => Income > 0 ? Savings / Income : null;
}

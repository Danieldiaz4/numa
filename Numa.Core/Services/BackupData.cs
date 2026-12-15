using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Contenido de una copia de seguridad: todos los datos del usuario más la versión del formato.
/// Las preferencias (tema) y las marcas internas no se incluyen.
/// </summary>
public sealed class BackupData
{
    /// <summary>Marca que identifica un archivo como copia de Numa.</summary>
    public const string FormatId = "numa-backup";

    public string? Format { get; set; } = FormatId;
    public int Version { get; set; } = BackupService.CurrentVersion;
    public DateTimeOffset ExportedAt { get; set; }

    public List<Category> Categories { get; set; } = [];
    public List<MonthlyBudget> MonthlyBudgets { get; set; } = [];
    public List<CategoryBudget> CategoryBudgets { get; set; } = [];
    public List<Expense> Expenses { get; set; } = [];
    public List<RecurringExpense> RecurringExpenses { get; set; } = [];
    public List<MonthlyIncome> MonthlyIncomes { get; set; } = [];
    public List<SavingsGoal> SavingsGoals { get; set; } = [];
}

/// <summary>Recuento de lo que trae una copia, para la confirmación previa a importarla.</summary>
public sealed record BackupSummary(
    DateTimeOffset ExportedAt,
    int Categories,
    int MonthlyBudgets,
    int CategoryBudgets,
    int Expenses,
    int RecurringExpenses,
    int MonthlyIncomes = 0,
    int SavingsGoals = 0)
{
    public static BackupSummary From(BackupData data) => new(
        data.ExportedAt, data.Categories.Count, data.MonthlyBudgets.Count,
        data.CategoryBudgets.Count, data.Expenses.Count, data.RecurringExpenses.Count, data.MonthlyIncomes.Count,
        data.SavingsGoals.Count);
}

/// <summary>Resultado de leer una copia: los datos validados o un mensaje de error comprensible.</summary>
public sealed record BackupReadResult(BackupData? Data, string? Error)
{
    public bool IsValid => Data is not null;

    public BackupSummary? Summary => Data is null ? null : BackupSummary.From(Data);

    public static BackupReadResult Success(BackupData data) => new(data, null);
    public static BackupReadResult Failure(string error) => new(null, error);
}

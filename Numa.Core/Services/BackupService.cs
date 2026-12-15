using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Numa.Core.Data;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Copia de seguridad en JSON de todos los datos: exportar, leer y validar, e importar reemplazando lo existente.
/// </summary>
public sealed class BackupService(
    IRepository<Category> categories,
    IRepository<MonthlyBudget> monthlyBudgets,
    IRepository<CategoryBudget> categoryBudgets,
    IRepository<Expense> expenses,
    IRepository<RecurringExpense> recurring,
    IRepository<MonthlyIncome>? incomes = null,
    IRepository<SavingsGoal>? goals = null)
{
    /// <summary>
    /// Versión del formato que se escribe. Se leen copias de esta versión o anteriores.
    /// 2: añade los ingresos mensuales y los objetivos de ahorro (en las copias de la versión 1 no hay ninguno).
    /// </summary>
    public const int CurrentVersion = 2;

    /// <summary>
    /// Opciones fijas del formato: propiedades en camelCase, enums como texto (se aceptan también números),
    /// <see cref="DateOnly"/> como "AAAA-MM-DD" e importes como números JSON.
    /// </summary>
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>"numa-copia-2026-11-15.json".</summary>
    public static string FileName(DateOnly date) => FormattableString.Invariant($"numa-copia-{date:yyyy-MM-dd}.json");

    /// <summary>Todos los datos en JSON, con la versión del formato y la fecha de exportación.</summary>
    public async Task<string> ExportAsync(DateTimeOffset now)
    {
        var data = new BackupData
        {
            ExportedAt = now,
            Categories = [.. await categories.GetAllAsync()],
            MonthlyBudgets = [.. (await monthlyBudgets.GetAllAsync()).OrderBy(b => b.Year).ThenBy(b => b.Month)],
            CategoryBudgets = [.. (await categoryBudgets.GetAllAsync()).OrderBy(b => b.Year).ThenBy(b => b.Month)],
            Expenses = [.. (await expenses.GetAllAsync()).OrderBy(e => e.Date)],
            RecurringExpenses = [.. await recurring.GetAllAsync()],
            MonthlyIncomes = incomes is null ? [] : [.. (await incomes.GetAllAsync()).OrderBy(i => i.Year).ThenBy(i => i.Month)],
            SavingsGoals = goals is null ? [] : [.. await goals.GetAllAsync()],
        };
        return JsonSerializer.Serialize(data, JsonOptions);
    }

    /// <summary>Recuento de los datos guardados ahora mismo (<see cref="BackupSummary.ExportedAt"/> queda vacío).</summary>
    public async Task<BackupSummary> GetCurrentSummaryAsync() => new(
        default, await categories.CountAsync(), await monthlyBudgets.CountAsync(),
        await categoryBudgets.CountAsync(), await expenses.CountAsync(), await recurring.CountAsync(),
        incomes is null ? 0 : await incomes.CountAsync(), goals is null ? 0 : await goals.CountAsync());

    /// <summary>CSV de todos los gastos o, si se indica <paramref name="month"/>, solo de ese mes.</summary>
    public Task<string> ExportCsvAsync(YearMonth? month = null) =>
        month is { } m ? ExportCsvAsync(m.FirstDay, m.LastDay) : ExportCsvAsync(null, null);

    /// <summary>CSV de los gastos entre <paramref name="from"/> y <paramref name="to"/>, ambos incluidos; null = sin límite.</summary>
    public async Task<string> ExportCsvAsync(DateOnly? from, DateOnly? to)
    {
        var selected = (await expenses.GetAllAsync())
            .Where(e => (from is null || e.Date >= from) && (to is null || e.Date <= to));
        return CsvExporter.Export(selected, await categories.GetAllAsync());
    }

    /// <summary>Lee y valida una copia sin tocar los datos guardados.</summary>
    public static BackupReadResult Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return BackupReadResult.Failure("El archivo está vacío.");

        BackupData? data;
        try
        {
            // La marca de formato debe venir en el archivo: sin ella, un JSON cualquiera (p. ej. "{}") pasaría por copia vacía.
            using (var document = JsonDocument.Parse(json))
            {
                if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("format", out _))
                    return BackupReadResult.Failure("El archivo no es una copia de seguridad de Numa.");
            }
            data = JsonSerializer.Deserialize<BackupData>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return BackupReadResult.Failure("El archivo no es una copia válida: el contenido JSON está dañado o no tiene el formato esperado.");
        }
        catch (NotSupportedException)
        {
            return BackupReadResult.Failure("El archivo no es una copia válida: el contenido JSON no tiene el formato esperado.");
        }

        if (data is null)
            return BackupReadResult.Failure("El archivo no contiene ninguna copia.");

        // Las listas ausentes o nulas cuentan como vacías.
        data.Categories ??= [];
        data.MonthlyBudgets ??= [];
        data.CategoryBudgets ??= [];
        data.Expenses ??= [];
        data.RecurringExpenses ??= [];
        data.MonthlyIncomes ??= [];
        data.SavingsGoals ??= [];

        var error = Validate(data);
        return error is null ? BackupReadResult.Success(data) : BackupReadResult.Failure(error);
    }

    /// <summary>
    /// Comprueba que la copia es de Numa, de una versión soportada y coherente.
    /// Devuelve null si es válida o el motivo del rechazo. Normaliza textos nulos de las categorías.
    /// </summary>
    public static string? Validate(BackupData data)
    {
        if (data.Format != BackupData.FormatId)
            return "El archivo no es una copia de seguridad de Numa.";
        if (data.Version < 1)
            return "La copia no indica una versión de formato válida.";
        if (data.Version > CurrentVersion)
            return "La copia se hizo con una versión más nueva de Numa. Actualiza la app e inténtalo de nuevo.";

        if (data.Categories.Any(c => c is null) || data.MonthlyBudgets.Any(b => b is null)
            || data.CategoryBudgets.Any(b => b is null) || data.Expenses.Any(e => e is null)
            || data.RecurringExpenses.Any(r => r is null) || data.MonthlyIncomes.Any(i => i is null)
            || data.SavingsGoals.Any(g => g is null))
            return "La copia contiene elementos vacíos.";

        if (HasInvalidIds(data.Categories) || HasInvalidIds(data.MonthlyBudgets) || HasInvalidIds(data.CategoryBudgets)
            || HasInvalidIds(data.Expenses) || HasInvalidIds(data.RecurringExpenses) || HasInvalidIds(data.MonthlyIncomes)
            || HasInvalidIds(data.SavingsGoals))
            return "La copia contiene identificadores vacíos o repetidos.";

        if (data.Categories.Any(c => string.IsNullOrWhiteSpace(c.Name)))
            return "La copia contiene categorías sin nombre.";

        var categoryIds = data.Categories.Select(c => c.Id).ToHashSet();

        if (data.MonthlyBudgets.Any(b => !IsValidMonth(b.Year, b.Month) || b.TotalAmount < 0))
            return "La copia contiene presupuestos mensuales con mes o importe no válidos.";
        if (data.MonthlyBudgets.GroupBy(b => (b.Year, b.Month)).Any(g => g.Count() > 1))
            return "La copia contiene más de un presupuesto para el mismo mes.";

        if (data.CategoryBudgets.Any(b => !IsValidMonth(b.Year, b.Month) || b.Amount < 0))
            return "La copia contiene límites por categoría con mes o importe no válidos.";
        if (data.CategoryBudgets.Any(b => !categoryIds.Contains(b.CategoryId)))
            return "La copia contiene límites de categorías que no existen.";

        if (data.Expenses.Any(e => e.Amount <= 0 || e.Date == default || !Enum.IsDefined(e.PaymentMethod)))
            return "La copia contiene gastos con importe, fecha o método de pago no válidos.";
        if (data.Expenses.Any(e => !categoryIds.Contains(e.CategoryId)))
            return "La copia contiene gastos de categorías que no existen.";

        if (data.RecurringExpenses.Any(r => r.Amount <= 0 || r.StartDate == default || r.NextDate == default
                                            || !Enum.IsDefined(r.Frequency)))
            return "La copia contiene gastos recurrentes con importe, fechas o frecuencia no válidos.";
        if (data.RecurringExpenses.Any(r => !categoryIds.Contains(r.CategoryId)))
            return "La copia contiene gastos recurrentes de categorías que no existen.";

        if (data.MonthlyIncomes.Any(i => !IsValidMonth(i.Year, i.Month) || i.Amount < 0))
            return "La copia contiene ingresos con mes o importe no válidos.";
        if (data.MonthlyIncomes.GroupBy(i => (i.Year, i.Month)).Any(g => g.Count() > 1))
            return "La copia contiene más de un ingreso para el mismo mes.";

        if (data.SavingsGoals.Any(g => string.IsNullOrWhiteSpace(g.Name) || g.TargetAmount <= 0 || g.SavedAmount < 0))
            return "La copia contiene objetivos de ahorro sin nombre o con importes no válidos.";

        foreach (var category in data.Categories)
        {
            category.Name = category.Name.Trim();
            category.Icon ??= string.Empty;
            category.Color ??= string.Empty;
        }
        return null;
    }

    /// <summary>
    /// Reemplaza todos los datos por los de la copia. Se valida todo antes de escribir nada; después se guardan
    /// los datos nuevos y por último se borra lo que no venía en la copia.
    /// </summary>
    public async Task ImportAsync(BackupData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (Validate(data) is { } error)
            throw new InvalidOperationException(error);

        // Primero se escribe todo (sobrescribe por Id): si algo falla, no se ha borrado nada.
        await categories.SaveManyAsync(data.Categories);
        await monthlyBudgets.SaveManyAsync(data.MonthlyBudgets);
        await categoryBudgets.SaveManyAsync(data.CategoryBudgets);
        await recurring.SaveManyAsync(data.RecurringExpenses);
        await expenses.SaveManyAsync(data.Expenses);
        if (incomes is not null)
            await incomes.SaveManyAsync(data.MonthlyIncomes);
        if (goals is not null)
            await goals.SaveManyAsync(data.SavingsGoals);

        // Después se borra lo que no estaba en la copia; las categorías al final para no dejar huérfanos.
        if (incomes is not null)
            await DeleteMissingAsync(incomes, data.MonthlyIncomes);
        if (goals is not null)
            await DeleteMissingAsync(goals, data.SavingsGoals);
        await DeleteMissingAsync(expenses, data.Expenses);
        await DeleteMissingAsync(recurring, data.RecurringExpenses);
        await DeleteMissingAsync(categoryBudgets, data.CategoryBudgets);
        await DeleteMissingAsync(monthlyBudgets, data.MonthlyBudgets);
        await DeleteMissingAsync(categories, data.Categories);
    }

    private static async Task DeleteMissingAsync<T>(IRepository<T> repository, IEnumerable<T> keep) where T : class, IEntity
    {
        var keepIds = keep.Select(e => e.Id).ToHashSet();
        foreach (var entity in (await repository.GetAllAsync()).Where(e => !keepIds.Contains(e.Id)).ToList())
            await repository.DeleteAsync(entity.Id);
    }

    private static bool HasInvalidIds<T>(IEnumerable<T> entities) where T : IEntity
    {
        var seen = new HashSet<Guid>();
        return entities.Any(e => e.Id == Guid.Empty || !seen.Add(e.Id));
    }

    private static bool IsValidMonth(int year, int month) => year is >= 1 and <= 9999 && month is >= 1 and <= 12;
}

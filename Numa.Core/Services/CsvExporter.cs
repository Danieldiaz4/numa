using System.Globalization;
using System.Text;
using Numa.Core.Models;

namespace Numa.Core.Services;

/// <summary>
/// Exporta gastos a CSV pensado para Excel en español: separador ";", coma decimal, fechas dd/MM/aaaa,
/// BOM UTF-8 al principio y saltos de línea CRLF.
/// </summary>
public static class CsvExporter
{
    public const char Separator = ';';

    /// <summary>Marca de orden de bytes: hace que Excel lea el archivo como UTF-8.</summary>
    public const string Bom = "﻿";

    public const string UnknownCategory = "Sin categoría";

    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    private static readonly string[] Header = ["Fecha", "Importe", "Categoría", "Nota", "Método de pago"];

    /// <summary>"numa-gastos-2026-11-15.csv", o "numa-gastos-2026-11.csv" si se exporta un solo mes.</summary>
    public static string FileName(DateOnly today, YearMonth? month = null) =>
        month is { } m ? $"numa-gastos-{m}.csv" : FormattableString.Invariant($"numa-gastos-{today:yyyy-MM-dd}.csv");

    /// <summary>"numa-gastos-2026.csv" si es el año completo, o "numa-gastos-2026-01-15_2026-03-31.csv".</summary>
    public static string FileName(DateOnly from, DateOnly to) =>
        from == new DateOnly(from.Year, 1, 1) && to == new DateOnly(from.Year, 12, 31)
            ? FormattableString.Invariant($"numa-gastos-{from.Year}.csv")
            : FormattableString.Invariant($"numa-gastos-{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.csv");

    /// <summary>
    /// CSV (con BOM) de los gastos ordenados por fecha ascendente. La categoría se escribe por nombre.
    /// </summary>
    public static string Export(IEnumerable<Expense> expenses, IEnumerable<Category> categories)
    {
        var names = categories.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name);
        var csv = new StringBuilder(Bom);
        AppendRow(csv, Header);

        foreach (var expense in expenses.OrderBy(e => e.Date))
        {
            AppendRow(csv,
            [
                expense.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                expense.Amount.ToString("0.00", Spanish),
                NeutralizeFormula(names.GetValueOrDefault(expense.CategoryId, UnknownCategory)),
                NeutralizeFormula(expense.Note),
                PaymentMethodName(expense.PaymentMethod),
            ]);
        }
        return csv.ToString();
    }

    /// <summary>Nombre en español del método de pago.</summary>
    public static string PaymentMethodName(PaymentMethod method) => method switch
    {
        PaymentMethod.Card => "Tarjeta",
        PaymentMethod.Cash => "Efectivo",
        PaymentMethod.Transfer => "Transferencia",
        _ => "Otro",
    };

    /// <summary>
    /// Escapa un campo: lo entrecomilla si contiene separador, comillas o saltos de línea, duplicando las comillas.
    /// </summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        return value.IndexOfAny([Separator, '"', '\r', '\n']) >= 0
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }

    /// <summary>
    /// Neutraliza texto libre que Excel interpretaría como fórmula (empieza por =, +, -, @, tabulador o retorno)
    /// anteponiendo un apóstrofo. Solo se aplica a textos, nunca a importes.
    /// </summary>
    public static string NeutralizeFormula(string? value) =>
        string.IsNullOrEmpty(value) || value[0] is not ('=' or '+' or '-' or '@' or '\t' or '\r')
            ? value ?? string.Empty
            : "'" + value;

    private static void AppendRow(StringBuilder csv, IEnumerable<string> fields)
    {
        csv.AppendJoin(Separator, fields.Select(Escape));
        csv.Append("\r\n");
    }
}

using System.Globalization;
using Numa.Core.Models;
using Numa.Core.Services;

namespace Numa.Web.Formatting;

/// <summary>Formatos de presentación con la cultura actual (es-ES por defecto).</summary>
public static class Format
{
    public static string Money(decimal amount) => amount.ToString("C", CultureInfo.CurrentCulture);

    /// <summary>"15 de noviembre de 2026, 10:30" en hora local.</summary>
    public static string Timestamp(DateTimeOffset moment) =>
        moment.ToLocalTime().ToString("d 'de' MMMM 'de' yyyy, HH:mm", CultureInfo.CurrentCulture);

    /// <summary>"Octubre 2026".</summary>
    public static string MonthName(YearMonth month) =>
        Capitalize(month.FirstDay.ToString("MMMM yyyy", CultureInfo.CurrentCulture));

    /// <summary>"Dic 2026".</summary>
    public static string ShortMonthYear(YearMonth month) =>
        Capitalize(month.FirstDay.ToString("MMM yyyy", CultureInfo.CurrentCulture).Replace(".", ""));

    /// <summary>Importe con signo explícito: "+12,50 €" o "-3,00 €".</summary>
    public static string SignedMoney(decimal amount) => (amount > 0 ? "+" : "") + Money(amount);

    /// <summary>"Oct" para los ejes de los gráficos; en enero añade el año ("Ene 26") para ubicar el cambio de año.</summary>
    public static string ShortMonth(YearMonth month) =>
        Capitalize(month.FirstDay.ToString(month.Month == 1 ? "MMM yy" : "MMM", CultureInfo.CurrentCulture).Replace(".", ""));

    /// <summary>"Octubre".</summary>
    public static string MonthOnly(YearMonth month) =>
        Capitalize(month.FirstDay.ToString("MMMM", CultureInfo.CurrentCulture));

    /// <summary>"Hoy", "Ayer" o "Jueves, 8 de octubre".</summary>
    public static string Day(DateOnly date, DateOnly today) =>
        date == today ? "Hoy"
        : date == today.AddDays(-1) ? "Ayer"
        : Capitalize(date.ToString("dddd, d 'de' MMMM", CultureInfo.CurrentCulture));

    /// <summary>"Tarjeta", "Efectivo"...</summary>
    public static string PaymentMethodName(PaymentMethod method) => CsvExporter.PaymentMethodName(method);

    /// <summary>"25 %" (fracción 0,25).</summary>
    public static string Percent(decimal ratio) => ratio.ToString("P0", CultureInfo.CurrentCulture);

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];
}

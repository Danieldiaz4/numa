using System.Globalization;
using Numa.Core.Models;
using Numa.Core.Services;

namespace Numa.Tests.Services;

public class CsvExporterTests
{
    private static readonly Category Food = new() { Name = "Comida" };
    private static readonly Category[] Categories = [Food];

    private static Expense Spend(decimal amount, DateOnly date, string? note = null, PaymentMethod method = PaymentMethod.Card) =>
        new() { Amount = amount, CategoryId = Food.Id, Date = date, Note = note, PaymentMethod = method };

    /// <summary>Filas del CSV sin el BOM.</summary>
    private static string[] Lines(string csv) =>
        csv[CsvExporter.Bom.Length..].Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

    /// <summary>FileName formatea la fecha con la cultura actual: se fija es-ES para que el test no dependa de la máquina.</summary>
    private static string InSpanish(Func<string> action)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
        try
        {
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Export_StartsWithUtf8Bom()
    {
        var csv = CsvExporter.Export([], Categories);

        Assert.StartsWith("﻿", csv);
    }

    [Fact]
    public void Export_WritesHeaderAsFirstLine()
    {
        var lines = Lines(CsvExporter.Export([], Categories));

        Assert.Equal("Fecha;Importe;Categoría;Nota;Método de pago", Assert.Single(lines));
    }

    [Fact]
    public void Export_UsesCrlfLineEndings()
    {
        var csv = CsvExporter.Export([Spend(10, new DateOnly(2026, 11, 1))], Categories);

        Assert.EndsWith("\r\n", csv);
        Assert.DoesNotMatch("(?<!\r)\n", csv);
    }

    [Fact]
    public void Export_OrdersRowsByDateAscending()
    {
        Expense[] expenses =
        [
            Spend(1, new DateOnly(2026, 11, 20)),
            Spend(2, new DateOnly(2026, 10, 3)),
            Spend(3, new DateOnly(2026, 11, 1)),
        ];

        var dates = Lines(CsvExporter.Export(expenses, Categories)).Skip(1).Select(l => l.Split(';')[0]);

        Assert.Equal(["03/10/2026", "01/11/2026", "20/11/2026"], dates);
    }

    [Fact]
    public void Export_FormatsDateAsDdMmYyyy()
    {
        var row = Lines(CsvExporter.Export([Spend(10, new DateOnly(2026, 3, 5))], Categories))[1];

        Assert.Equal("05/03/2026", row.Split(';')[0]);
    }

    [Fact]
    public void Export_FormatsAmountWithCommaAndTwoDecimals()
    {
        var lines = Lines(CsvExporter.Export([Spend(12.5m, new DateOnly(2026, 3, 5)), Spend(1234m, new DateOnly(2026, 3, 6))], Categories));

        Assert.Equal("12,50", lines[1].Split(';')[1]);
        Assert.Equal("1234,00", lines[2].Split(';')[1]);
    }

    [Fact]
    public void Export_AmountIgnoresCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var row = Lines(CsvExporter.Export([Spend(12.5m, new DateOnly(2026, 3, 5))], Categories))[1];

            Assert.Equal("12,50", row.Split(';')[1]);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Export_AmountIsNotNeutralized()
    {
        var row = Lines(CsvExporter.Export([Spend(-5, new DateOnly(2026, 3, 5))], Categories))[1];

        Assert.Equal("-5,00", row.Split(';')[1]);
    }

    [Fact]
    public void Export_CategoryMissingFromList_WritesSinCategoria()
    {
        var expense = new Expense { Amount = 5, CategoryId = Guid.NewGuid(), Date = new DateOnly(2026, 3, 5) };

        var row = Lines(CsvExporter.Export([expense], Categories))[1];

        Assert.Equal("Sin categoría", row.Split(';')[2]);
    }

    [Fact]
    public void Export_WritesCategoryNameAndPaymentMethodName()
    {
        var row = Lines(CsvExporter.Export([Spend(5, new DateOnly(2026, 3, 5), method: PaymentMethod.Cash)], Categories))[1];

        Assert.Equal("05/03/2026;5,00;Comida;;Efectivo", row);
    }

    [Fact]
    public void Export_NullNote_WritesEmptyField()
    {
        var row = Lines(CsvExporter.Export([Spend(5, new DateOnly(2026, 3, 5), note: null)], Categories))[1];

        Assert.Equal(string.Empty, row.Split(';')[3]);
    }

    [Fact]
    public void Export_NoteWithSeparator_IsQuoted()
    {
        var row = Lines(CsvExporter.Export([Spend(10, new DateOnly(2026, 11, 1), "pan; leche")], Categories))[1];

        Assert.Equal("01/11/2026;10,00;Comida;\"pan; leche\";Tarjeta", row);
    }

    [Fact]
    public void Export_NoteStartingWithEquals_IsNeutralized()
    {
        var row = Lines(CsvExporter.Export([Spend(10, new DateOnly(2026, 11, 1), "=SUMA(A1:A2)")], Categories))[1];

        Assert.Equal("01/11/2026;10,00;Comida;'=SUMA(A1:A2);Tarjeta", row);
    }

    [Theory]
    [InlineData("Comida")]
    [InlineData("pan y leche")]
    [InlineData("a,b")]
    public void Escape_PlainText_LeftUntouched(string input) =>
        Assert.Equal(input, CsvExporter.Escape(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Escape_NullOrEmpty_ReturnsEmpty(string? input) =>
        Assert.Equal(string.Empty, CsvExporter.Escape(input));

    [Theory]
    [InlineData("pan; leche", "\"pan; leche\"")]
    [InlineData("linea1\rlinea2", "\"linea1\rlinea2\"")]
    [InlineData("linea1\nlinea2", "\"linea1\nlinea2\"")]
    public void Escape_SeparatorOrLineBreak_Quotes(string input, string expected) =>
        Assert.Equal(expected, CsvExporter.Escape(input));

    [Fact]
    public void Escape_Quotes_WrapsAndDuplicatesThem() =>
        Assert.Equal("\"dice \"\"hola\"\"\"", CsvExporter.Escape("dice \"hola\""));

    [Theory]
    [InlineData("=SUMA(A1)")]
    [InlineData("+34")]
    [InlineData("-5")]
    [InlineData("@usuario")]
    [InlineData("\tcelda")]
    [InlineData("\rcelda")]
    public void NeutralizeFormula_LeadingFormulaCharacter_PrefixesApostrophe(string input) =>
        Assert.Equal("'" + input, CsvExporter.NeutralizeFormula(input));

    [Theory]
    [InlineData("Comida")]
    [InlineData("Compra = 3 uds")]
    [InlineData("pan-leche")]
    [InlineData("")]
    public void NeutralizeFormula_OtherText_LeftUntouched(string input) =>
        Assert.Equal(input, CsvExporter.NeutralizeFormula(input));

    [Fact]
    public void NeutralizeFormula_Null_ReturnsEmpty() =>
        Assert.Equal(string.Empty, CsvExporter.NeutralizeFormula(null));

    [Theory]
    [InlineData(PaymentMethod.Card, "Tarjeta")]
    [InlineData(PaymentMethod.Cash, "Efectivo")]
    [InlineData(PaymentMethod.Transfer, "Transferencia")]
    [InlineData(PaymentMethod.Other, "Otro")]
    public void PaymentMethodName_ReturnsSpanishName(PaymentMethod method, string expected) =>
        Assert.Equal(expected, CsvExporter.PaymentMethodName(method));

    [Fact]
    public void FileName_WithoutMonth_UsesFullDate() =>
        Assert.Equal("numa-gastos-2026-11-15.csv", InSpanish(() => CsvExporter.FileName(new DateOnly(2026, 11, 15))));

    [Fact]
    public void FileName_WithMonth_UsesYearMonth() =>
        Assert.Equal("numa-gastos-2026-11.csv", InSpanish(() => CsvExporter.FileName(new DateOnly(2026, 11, 15), new YearMonth(2026, 11))));
}

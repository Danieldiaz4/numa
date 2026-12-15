using Numa.Core.Services;

namespace Numa.Tests.Services;

public class AmountParserParseTests
{
    [Theory]
    [InlineData("12")]
    [InlineData("12,5")]
    [InlineData("12,50")]
    [InlineData("12.5")]
    [InlineData("0,99")]
    [InlineData(",5")]
    [InlineData("1.500")]
    [InlineData("1.234,56")]
    [InlineData("1,234.56")]
    [InlineData("1.000.000")]
    [InlineData(" 12,50 € ")]
    [InlineData("€12,50")]
    public void TryParse_AcceptsWellFormedAmounts(string text)
    {
        Assert.True(AmountParser.TryParse(text, out _));
    }

    [Theory]
    [InlineData("1.500", 1500)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("1.000.000", 1000000)]
    [InlineData(" 12,50 € ", 12.50)]
    [InlineData("€12,50", 12.50)]
    public void TryParse_ReadsExpectedValue(string text, decimal expected)
    {
        Assert.True(AmountParser.TryParse(text, out var amount));
        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData("12,5012,50")]
    [InlineData("12.345.67")]
    [InlineData("1,23.4")]
    [InlineData("12 50")]
    [InlineData("12€50")]
    [InlineData("-5")]
    [InlineData("+5")]
    [InlineData("abc")]
    [InlineData("1,500")]
    [InlineData("12,501")]
    [InlineData("1.2345")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void TryParse_RejectsMalformedAmounts(string? text)
    {
        Assert.False(AmountParser.TryParse(text, out _));
    }

    [Fact]
    public void Parse_AcceptsMaxAmount()
    {
        var result = AmountParser.Parse("1.000.000");

        Assert.True(result.IsValid);
        Assert.Equal(1000000m, result.Amount);
        Assert.Null(result.Error);
    }

    [Theory]
    [InlineData("1.234.567")]
    [InlineData("1.000.000,01")]
    public void Parse_AboveMax_ReturnsError(string text)
    {
        var result = AmountParser.Parse(text);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
        Assert.Null(result.Amount);
    }

    [Fact]
    public void Parse_Zero_IsInvalidByDefault()
    {
        var result = AmountParser.Parse("0");

        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void Parse_Zero_IsValidWhenAllowZero()
    {
        var result = AmountParser.Parse("0", allowZero: true);

        Assert.True(result.IsValid);
        Assert.Equal(0m, result.Amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12,5012,50")]
    [InlineData("abc")]
    public void Parse_Invalid_ReturnsNonNullError(string? text)
    {
        var result = AmountParser.Parse(text);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Error);
    }
}

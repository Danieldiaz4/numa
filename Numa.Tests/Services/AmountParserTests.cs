using Numa.Core.Services;

namespace Numa.Tests.Services;

public class AmountParserTests
{
    [Theory]
    [InlineData("12", 12)]
    [InlineData("12,5", 12.5)]
    [InlineData("12,50", 12.50)]
    [InlineData("12.5", 12.5)]
    [InlineData("0,99", 0.99)]
    [InlineData(",5", 0.5)]
    [InlineData("1.500", 1500)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("1.234.567", 1234567)]
    [InlineData(" 12,50 € ", 12.50)]
    [InlineData("1 500", 1500)]
    public void TryParse_AcceptsCommonFormats(string text, decimal expected)
    {
        Assert.True(AmountParser.TryParse(text, out var amount));
        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("€")]
    [InlineData("abc")]
    [InlineData("12,5x")]
    public void TryParse_RejectsInvalidText(string? text)
    {
        Assert.False(AmountParser.TryParse(text, out _));
    }
}

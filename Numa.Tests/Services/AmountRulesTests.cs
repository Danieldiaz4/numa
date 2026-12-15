using Numa.Core.Services;

namespace Numa.Tests.Services;

public class AmountRulesTests
{
    [Theory]
    [InlineData(1000000.00)]
    [InlineData(0.01)]
    [InlineData(999999.99)]
    public void Validate_WithinRange_ReturnsNull(double amount)
    {
        Assert.Null(AmountRules.Validate((decimal)amount));
    }

    [Fact]
    public void Validate_MaxIsIncluded()
    {
        Assert.Null(AmountRules.Validate(AmountRules.Max));
    }

    [Fact]
    public void Validate_JustAboveMax_ReturnsError()
    {
        Assert.NotNull(AmountRules.Validate(1000000.01m));
    }

    [Fact]
    public void Validate_Zero_ReturnsErrorByDefault()
    {
        Assert.NotNull(AmountRules.Validate(0m));
    }

    [Fact]
    public void Validate_Zero_IsValidWhenAllowZero()
    {
        Assert.Null(AmountRules.Validate(0m, allowZero: true));
    }

    [Fact]
    public void Validate_Negative_ReturnsErrorEvenWhenAllowZero()
    {
        Assert.NotNull(AmountRules.Validate(-0.01m, allowZero: true));
    }

    [Fact]
    public void EnsureValid_AtMax_DoesNotThrow()
    {
        AmountRules.EnsureValid(AmountRules.Max, allowZero: false, "amount");
    }

    [Fact]
    public void EnsureValid_JustAboveMax_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AmountRules.EnsureValid(1000000.01m, allowZero: false, "amount"));
    }
}

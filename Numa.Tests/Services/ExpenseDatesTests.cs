using Numa.Core.Services;

namespace Numa.Tests.Services;

public class ExpenseDatesTests
{
    [Fact]
    public void IsValid_MinIsIncluded()
    {
        Assert.True(ExpenseDates.IsValid(new DateOnly(2000, 1, 1)));
    }

    [Fact]
    public void IsValid_DayBeforeMin_IsFalse()
    {
        Assert.False(ExpenseDates.IsValid(new DateOnly(1999, 12, 31)));
    }

    [Fact]
    public void IsValid_MaxIsIncluded()
    {
        Assert.True(ExpenseDates.IsValid(new DateOnly(2099, 12, 31)));
    }

    [Fact]
    public void IsValid_DayAfterMax_IsFalse()
    {
        Assert.False(ExpenseDates.IsValid(new DateOnly(2100, 1, 1)));
    }

    [Fact]
    public void EnsureValid_DayBeforeMin_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ExpenseDates.EnsureValid(new DateOnly(1999, 12, 31), "date"));
    }

    [Fact]
    public void LatestFor_IsOneYearAfterToday()
    {
        Assert.Equal(new DateOnly(2027, 12, 6), ExpenseDates.LatestFor(new DateOnly(2026, 12, 6)));
    }

    [Fact]
    public void LatestFor_LeapDay_ClampsToFebruary28()
    {
        Assert.Equal(new DateOnly(2029, 2, 28), ExpenseDates.LatestFor(new DateOnly(2028, 2, 29)));
    }
}

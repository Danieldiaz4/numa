using Numa.Core.Models;

namespace Numa.Tests.Models;

public class YearMonthTests
{
    [Theory]
    [InlineData(2026, 1, 31)]
    [InlineData(2026, 2, 28)]
    [InlineData(2028, 2, 29)]
    [InlineData(2026, 4, 30)]
    public void DaysInMonth_HandlesMonthLengthsAndLeapYears(int year, int month, int expected)
    {
        Assert.Equal(expected, new YearMonth(year, month).DaysInMonth);
    }

    [Fact]
    public void Next_FromDecember_GoesToJanuaryOfNextYear()
    {
        Assert.Equal(new YearMonth(2027, 1), new YearMonth(2026, 12).Next());
    }

    [Fact]
    public void Previous_FromJanuary_GoesToDecemberOfPreviousYear()
    {
        Assert.Equal(new YearMonth(2025, 12), new YearMonth(2026, 1).Previous());
    }

    [Fact]
    public void FirstAndLastDay_CoverWholeMonth()
    {
        var month = new YearMonth(2026, 2);

        Assert.Equal(new DateOnly(2026, 2, 1), month.FirstDay);
        Assert.Equal(new DateOnly(2026, 2, 28), month.LastDay);
    }

    [Fact]
    public void Contains_OnlyDatesOfThatMonthAndYear()
    {
        var month = new YearMonth(2026, 10);

        Assert.True(month.Contains(new DateOnly(2026, 10, 1)));
        Assert.True(month.Contains(new DateOnly(2026, 10, 31)));
        Assert.False(month.Contains(new DateOnly(2026, 9, 30)));
        Assert.False(month.Contains(new DateOnly(2025, 10, 15)));
    }

    [Fact]
    public void Comparison_OrdersByYearThenMonth()
    {
        Assert.True(new YearMonth(2025, 12) < new YearMonth(2026, 1));
        Assert.True(new YearMonth(2026, 3) > new YearMonth(2026, 2));
        Assert.True(new YearMonth(2026, 3) <= new YearMonth(2026, 3));
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(0, 5)]
    public void Constructor_RejectsInvalidValues(int year, int month)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new YearMonth(year, month));
    }
}

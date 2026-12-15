using Numa.Core.Models;
using Numa.Core.Services;

namespace Numa.Tests.Services;

public class RecurrenceCalculatorTests
{
    [Fact]
    public void Occurrence_Weekly_AddsSevenDaysPerIndex()
    {
        var start = new DateOnly(2026, 3, 5);

        Assert.Equal(new DateOnly(2026, 3, 19), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Weekly, 2));
    }

    [Fact]
    public void Occurrence_Monthly_AddsOneMonthPerIndex()
    {
        var start = new DateOnly(2026, 3, 15);

        Assert.Equal(new DateOnly(2026, 6, 15), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, 3));
    }

    [Fact]
    public void Occurrence_Yearly_AddsOneYearPerIndex()
    {
        var start = new DateOnly(2020, 7, 10);

        Assert.Equal(new DateOnly(2025, 7, 10), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Yearly, 5));
    }

    [Theory]
    [InlineData(RecurrenceFrequency.Weekly)]
    [InlineData(RecurrenceFrequency.Monthly)]
    [InlineData(RecurrenceFrequency.Yearly)]
    public void Occurrence_IndexZero_ReturnsStart(RecurrenceFrequency frequency)
    {
        var start = new DateOnly(2026, 1, 31);

        Assert.Equal(start, RecurrenceCalculator.Occurrence(start, frequency, 0));
    }

    [Fact]
    public void Occurrence_NegativeIndex_Throws()
    {
        var start = new DateOnly(2026, 1, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, -1));
    }

    [Fact]
    public void Occurrence_MonthlyFrom31Jan_DoesNotDrift()
    {
        var start = new DateOnly(2026, 1, 31);
        DateOnly[] expected =
        [
            new(2026, 1, 31),
            new(2026, 2, 28),
            new(2026, 3, 31),
            new(2026, 4, 30),
            new(2026, 5, 31),
        ];

        var actual = Enumerable.Range(0, expected.Length)
            .Select(i => RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, i));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Occurrence_MonthlyFrom31JanInLeapYear_FebruaryIs29()
    {
        var start = new DateOnly(2028, 1, 31);

        Assert.Equal(new DateOnly(2028, 2, 29), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, 1));
        Assert.Equal(new DateOnly(2028, 3, 31), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, 2));
    }

    [Fact]
    public void Occurrence_YearlyFrom29Feb_FallsOn28FebInCommonYears()
    {
        var start = new DateOnly(2028, 2, 29);
        DateOnly[] expected =
        [
            new(2028, 2, 29),
            new(2029, 2, 28),
            new(2030, 2, 28),
            new(2031, 2, 28),
            new(2032, 2, 29),
        ];

        var actual = Enumerable.Range(0, expected.Length)
            .Select(i => RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Yearly, i));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void NextAfter_DateBeforeStart_ReturnsStart()
    {
        var start = new DateOnly(2026, 5, 10);

        Assert.Equal(start, RecurrenceCalculator.NextAfter(start, RecurrenceFrequency.Monthly, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void NextAfter_DateOnStart_ReturnsSecondOccurrence()
    {
        var start = new DateOnly(2026, 5, 10);

        Assert.Equal(new DateOnly(2026, 6, 10), RecurrenceCalculator.NextAfter(start, RecurrenceFrequency.Monthly, start));
    }

    [Fact]
    public void NextAfter_Weekly_ReturnsNextOccurrenceAfterDate()
    {
        var start = new DateOnly(2026, 3, 5);

        Assert.Equal(new DateOnly(2026, 3, 12), RecurrenceCalculator.NextAfter(start, RecurrenceFrequency.Weekly, new DateOnly(2026, 3, 10)));
    }

    [Fact]
    public void NextAfter_Yearly_ReturnsNextOccurrenceAfterDate()
    {
        var start = new DateOnly(2020, 7, 10);

        Assert.Equal(new DateOnly(2025, 7, 10), RecurrenceCalculator.NextAfter(start, RecurrenceFrequency.Yearly, new DateOnly(2024, 8, 1)));
    }

    [Fact]
    public void NextAfter_MonthlyFrom31Jan_OnMarch31_ReturnsApril30()
    {
        var start = new DateOnly(2026, 1, 31);

        Assert.Equal(new DateOnly(2026, 4, 30), RecurrenceCalculator.NextAfter(start, RecurrenceFrequency.Monthly, new DateOnly(2026, 3, 31)));
    }

    [Fact]
    public void FirstOnOrAfter_DateIsOccurrence_ReturnsSameDate()
    {
        var start = new DateOnly(2026, 1, 31);

        Assert.Equal(new DateOnly(2026, 3, 31), RecurrenceCalculator.FirstOnOrAfter(start, RecurrenceFrequency.Monthly, new DateOnly(2026, 3, 31)));
        Assert.Equal(new DateOnly(2026, 2, 28), RecurrenceCalculator.FirstOnOrAfter(start, RecurrenceFrequency.Monthly, new DateOnly(2026, 2, 28)));
    }

    [Fact]
    public void FirstOnOrAfter_DateBeforeStart_ReturnsStart()
    {
        var start = new DateOnly(2026, 5, 10);

        Assert.Equal(start, RecurrenceCalculator.FirstOnOrAfter(start, RecurrenceFrequency.Weekly, new DateOnly(2026, 4, 1)));
    }

    [Fact]
    public void FirstOnOrAfter_DateNotOccurrence_ReturnsNextOccurrence()
    {
        var start = new DateOnly(2026, 3, 5);

        Assert.Equal(new DateOnly(2026, 3, 12), RecurrenceCalculator.FirstOnOrAfter(start, RecurrenceFrequency.Weekly, new DateOnly(2026, 3, 6)));
    }

    [Fact]
    public void Between_IncludesBothEnds()
    {
        var start = new DateOnly(2026, 3, 5);

        var actual = RecurrenceCalculator.Between(start, RecurrenceFrequency.Weekly, new DateOnly(2026, 3, 5), new DateOnly(2026, 3, 19));

        Assert.Equal([new DateOnly(2026, 3, 5), new DateOnly(2026, 3, 12), new DateOnly(2026, 3, 19)], actual);
    }

    [Fact]
    public void Between_NoOccurrencesInRange_ReturnsEmpty()
    {
        var start = new DateOnly(2026, 3, 5);

        var actual = RecurrenceCalculator.Between(start, RecurrenceFrequency.Weekly, new DateOnly(2026, 3, 6), new DateOnly(2026, 3, 11));

        Assert.Empty(actual);
    }

    [Fact]
    public void Between_CrossesYearBoundary()
    {
        var start = new DateOnly(2025, 11, 15);

        var actual = RecurrenceCalculator.Between(start, RecurrenceFrequency.Monthly, new DateOnly(2025, 12, 1), new DateOnly(2026, 2, 20));

        Assert.Equal([new DateOnly(2025, 12, 15), new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 15)], actual);
    }

    [Fact]
    public void Between_MonthlyFrom31Jan_ReturnsOrderedOccurrences()
    {
        var start = new DateOnly(2026, 1, 31);

        var actual = RecurrenceCalculator.Between(start, RecurrenceFrequency.Monthly, new DateOnly(2026, 1, 1), new DateOnly(2026, 5, 31));

        Assert.Equal(
            [new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30), new DateOnly(2026, 5, 31)],
            actual);
    }

    [Fact]
    public void Between_RangeStartsBeforeStartDate_OnlyReturnsFromStart()
    {
        var start = new DateOnly(2026, 3, 5);

        var actual = RecurrenceCalculator.Between(start, RecurrenceFrequency.Monthly, new DateOnly(2026, 1, 1), new DateOnly(2026, 4, 10));

        Assert.Equal([new DateOnly(2026, 3, 5), new DateOnly(2026, 4, 5)], actual);
    }
}

using Flexora.Domain.ValueObjects;
using Xunit;

namespace Flexora.UnitTests.Domain.ValueObjects;

public class WorkingHoursTests
{
    [Fact]
    public void Constructor_WithValidHours_ShouldCreateWorkingHours()
    {
        var hours = new WorkingHours(
            DayOfWeek.Monday,
            new TimeOnly(9, 0),
            new TimeOnly(18, 0));

        Assert.Equal(DayOfWeek.Monday, hours.Day);
        Assert.Equal(new TimeOnly(9, 0), hours.OpeningTime);
        Assert.Equal(new TimeOnly(18, 0), hours.ClosingTime);
        Assert.False(hours.IsClosed);
    }

    [Fact]
    public void Constructor_WithClosedDay_ShouldClearTimes()
    {
        var hours = new WorkingHours(
            DayOfWeek.Sunday,
            null,
            null,
            true);

        Assert.True(hours.IsClosed);
        Assert.Null(hours.OpeningTime);
        Assert.Null(hours.ClosingTime);
    }

    [Fact]
    public void Constructor_WithClosedDay_ShouldIgnoreProvidedTimes()
    {
        var hours = new WorkingHours(
            DayOfWeek.Sunday,
            new TimeOnly(9, 0),
            new TimeOnly(18, 0),
            true);

        Assert.True(hours.IsClosed);
        Assert.Null(hours.OpeningTime);
        Assert.Null(hours.ClosingTime);
    }

    [Fact]
    public void Constructor_WithMissingOpeningTime_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new WorkingHours(
                DayOfWeek.Monday,
                null,
                new TimeOnly(18, 0)));
    }

    [Fact]
    public void Constructor_WithMissingClosingTime_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new WorkingHours(
                DayOfWeek.Monday,
                new TimeOnly(9, 0),
                null));
    }

    [Fact]
    public void Constructor_WithSameOpeningAndClosingTime_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new WorkingHours(
                DayOfWeek.Monday,
                new TimeOnly(9, 0),
                new TimeOnly(9, 0)));
    }

    [Fact]
    public void Constructor_WithClosingBeforeOpening_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
            new WorkingHours(
                DayOfWeek.Monday,
                new TimeOnly(18, 0),
                new TimeOnly(9, 0)));
    }

    [Fact]
    public void Constructor_WithInvalidDay_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkingHours(
                (DayOfWeek)99,
                new TimeOnly(9, 0),
                new TimeOnly(18, 0)));
    }
}
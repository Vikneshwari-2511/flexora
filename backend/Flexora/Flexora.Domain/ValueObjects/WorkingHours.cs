namespace Flexora.Domain.ValueObjects;

public sealed record WorkingHours
{
    public DayOfWeek Day { get; private init; }

    public TimeOnly? OpeningTime { get; private init; }

    public TimeOnly? ClosingTime { get; private init; }

    public bool IsClosed { get; private init; }

    public WorkingHours(
        DayOfWeek day,
        TimeOnly? openingTime,
        TimeOnly? closingTime,
        bool isClosed = false)
    {
        if (!Enum.IsDefined(day))
        {
            throw new ArgumentOutOfRangeException(nameof(day));
        }

        Day = day;
        IsClosed = isClosed;

        if (isClosed)
        {
            OpeningTime = null;
            ClosingTime = null;

            return;
        }

        if (!openingTime.HasValue || !closingTime.HasValue)
        {
            throw new ArgumentException(
                "Opening and closing times are required.");
        }

        if (openingTime.Value >= closingTime.Value)
        {
            throw new ArgumentException(
                "Closing time must be after opening time.");
        }

        OpeningTime = openingTime;
        ClosingTime = closingTime;
    }
}
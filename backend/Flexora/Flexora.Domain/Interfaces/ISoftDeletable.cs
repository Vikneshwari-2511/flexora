namespace Flexora.Domain.Interfaces;

public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; }

    Guid? DeletedBy { get; }

    void SoftDelete(Guid? userId);

    void Restore();
}
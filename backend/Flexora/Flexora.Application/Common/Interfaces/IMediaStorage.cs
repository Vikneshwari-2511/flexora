namespace Flexora.Application.Common.Interfaces;

public interface IMediaStorage
{
    Task SaveAsync(Guid tenant, Guid id, byte[] content, CancellationToken ct);
    Stream? Open(Guid tenant, Guid id);
    void Delete(Guid tenant, Guid id);
}

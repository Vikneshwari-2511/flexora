using Flexora.Application.Common.Interfaces;

namespace Flexora.Infrastructure.Storage;

public sealed class LocalMediaStorage(string root) : IMediaStorage
{
    private string PathFor(Guid tenant, Guid id) =>
        Path.Combine(root, tenant.ToString("N"), id.ToString("N") + ".webp");

    public async Task SaveAsync(Guid tenant, Guid id, byte[] content, CancellationToken ct)
    {
        var path = PathFor(tenant, id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await file.WriteAsync(content, ct);
    }

    public Stream? Open(Guid tenant, Guid id)
    {
        try
        {
            return new FileStream(PathFor(tenant, id), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public void Delete(Guid tenant, Guid id)
    {
        var path = PathFor(tenant, id);
        if (File.Exists(path)) File.Delete(path);
    }
}

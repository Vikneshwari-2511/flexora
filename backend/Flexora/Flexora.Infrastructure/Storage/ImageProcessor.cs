using SkiaSharp;

namespace Flexora.Infrastructure.Storage;

public static class ImageProcessor
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private static readonly SemaphoreSlim Slots = new(2);

    public static async Task<byte[]?> ConvertAsync(Stream stream, int maxSide, CancellationToken ct)
    {
        await Slots.WaitAsync(ct);
        try
        {
            using var codec = SKCodec.Create(stream);
            if (codec is null || codec.EncodedFormat is not
                (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
                return null;
            int w = codec.Info.Width, h = codec.Info.Height;
            if (w <= 0 || h <= 0 || w > 8192 || h > 8192 || (long)w * h > 12_000_000 ||
                codec.FrameCount > 1) return null;
            using var pixels = new SKBitmap(w, h);
            if (codec.GetPixels(pixels.Info, pixels.GetPixels()) != SKCodecResult.Success) return null;
            using var image = SKImage.FromBitmap(pixels);
            var scale = Math.Min(1d, (double)maxSide / Math.Max(w, h));
            var width = Math.Max(1, (int)Math.Round(w * scale));
            var height = Math.Max(1, (int)Math.Round(h * scale));
            using var surface = SKSurface.Create(new SKImageInfo(width, height));
            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.DrawImage(image, SKRect.Create(width, height), new SKSamplingOptions(SKFilterMode.Linear));
            using var resized = surface.Snapshot();
            using var encoded = resized.Encode(SKEncodedImageFormat.Webp, 85);
            return encoded is not null && encoded.Size <= MaxBytes ? encoded.ToArray() : null;
        }
        finally { Slots.Release(); }
    }
}

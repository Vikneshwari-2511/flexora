using Flexora.Infrastructure.Storage;
using SkiaSharp;

namespace Flexora.IntegrationTests;

public sealed class ImageProcessorTests
{
    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public async Task ResizesAndReencodesStillImages(SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(1024, 256);
        bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(format, 90);
        using var input = new MemoryStream(encoded.ToArray());
        var bytes = await ImageProcessor.ConvertAsync(input, 512, CancellationToken.None);
        Assert.NotNull(bytes);
        using var codec = SKCodec.Create(new MemoryStream(bytes));
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(512, codec.Info.Width);
        Assert.Equal(128, codec.Info.Height);
    }
}

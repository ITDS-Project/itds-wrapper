using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace ITDSWrapper.Core;

public static class Extensions
{
    public static void CopyFromAvaloniaBitmap(this SKBitmap skBitmap, Bitmap bitmap)
    {
        LockedFramebuffer fb = new(skBitmap.GetPixels(), bitmap.PixelSize, skBitmap.RowBytes, bitmap.Dpi,
            PixelFormat.Rgba8888, AlphaFormat.Opaque, null);
        bitmap.CopyPixels(fb);
    }

    public static Bitmap GetAvaloniaBitmap(this SKBitmap skBitmap)
    {
        using MemoryStream stream = new();
        skBitmap.Encode(stream, SKEncodedImageFormat.Png, 100);
        stream.Seek(0, SeekOrigin.Begin);
        return new(stream);
    }
}
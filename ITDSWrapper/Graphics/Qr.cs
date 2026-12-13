using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using ITDSWrapper.Core;
using QRCoder.Core.Generators;
using QRCoder.Core.Models;
using QRCoder.Core.Renderers;
using SkiaSharp;

namespace ITDSWrapper.Graphics;

public class Qr
{
    private QRCodeData _data;
    
    public Qr(byte[] data)
    {
        _data = QRCodeGenerator.GenerateQrCode(data, QRCodeGenerator.ECCLevel.L);
    }

    public Bitmap RenderBitmap()
    {
        QRCode code = new(_data);
        SKBitmap bitmap = code.GetGraphic(new QRCodeGraphicOptions
        {
            DarkSKColor = SKColors.Black,
            LightSKColor = SKColors.White,
            DrawQuietZones = true,
            PixelsPerModule = 10,
        });
        return bitmap.GetAvaloniaBitmap();
    }
}
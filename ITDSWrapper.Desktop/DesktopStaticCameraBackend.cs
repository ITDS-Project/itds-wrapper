using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ITDSWrapper.Assets;
using ITDSWrapper.AudioVideo;
using SkiaSharp;
using Buffer = System.Buffer;

namespace ITDSWrapper.Desktop;

public class DesktopStaticCameraBackend : ICameraBackend
{
    private SKBitmap? _currentFrame;
    private bool _currentlyPickingImage, _pickedImage, _sentImage;

    public bool IsActive { get; private set; }

    public bool Start(TopLevel? topLevel = null)
    {
        if (topLevel is null)
            return false;

        if (_pickedImage)
        {
            _pickedImage = false;
            return true;
        }
        
        _sentImage = false;

        if (!_currentlyPickingImage)
        {
            Dispatcher.UIThread.Invoke(async () => await GetImageAsync(topLevel));
            _currentlyPickingImage = true;
        }
        return _currentFrame is not null;
    }

    private async Task GetImageAsync(TopLevel topLevel)
    {
        IStorageFile? file = (await topLevel.StorageProvider.OpenFilePickerAsync(new()
        {
            AllowMultiple = false,
            FileTypeFilter = [new(Strings.FilePickerImageFiles) { Patterns = ["*.png", "*.jpg", "*.bmp", "*.webp"] }]
        })).FirstOrDefault();
        if (file is not null)
        {
            _currentFrame = SKBitmap.Decode(await file.OpenReadAsync());
        }
        _currentlyPickingImage = false;
        _pickedImage = true;
        IsActive = true;
    }

    public void Stop()
    {
        _currentFrame = null;
        IsActive = false;
    }

    public uint[] GetFrame(out uint width, out uint height)
    {
        width = (uint)(_currentFrame?.Width ?? 0);
        height = (uint)(_currentFrame?.Height ?? 0);
        if (_currentFrame is null || _sentImage)
        {
            return [];
        }

        byte[] pixels = [.. _currentFrame.GetPixelSpan()];
        uint[] pixelsUint = new uint[pixels.Length / 4];
        Buffer.BlockCopy(pixels, 0, pixelsUint, 0, pixels.Length);
        return pixelsUint;
    }
}
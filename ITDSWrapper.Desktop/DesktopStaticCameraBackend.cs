using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ITDSWrapper.Assets;
using ITDSWrapper.AudioVideo;
using SkiaSharp;

namespace ITDSWrapper.Desktop;

public class DesktopStaticCameraBackend : ICameraBackend
{
    private SKBitmap? _currentFrame;
    private bool _currentlyPickingImage, _pickedImage;
    
    public bool Start(TopLevel? topLevel = null)
    {
        if (topLevel is null)
            return false;

        if (_pickedImage)
        {
            _pickedImage = false;
            return true;
        }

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
    }

    public void Stop()
    {
        _currentFrame = null;
    }

    public uint[] GetFrame()
    {
        if (_currentFrame is null)
        {
            return [];
        }

        return Marshal.PtrToStructure<uint[]>(_currentFrame.GetPixels()) ?? [];
    }
}
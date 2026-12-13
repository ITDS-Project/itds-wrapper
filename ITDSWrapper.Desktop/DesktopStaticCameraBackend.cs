using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using ITDSWrapper.AudioVideo;
using ITDSWrapper.Desktop.DesktopAvalonia.ViewModels;
using ITDSWrapper.Desktop.Views;
using Buffer = System.Buffer;

namespace ITDSWrapper.Desktop;

public class DesktopStaticCameraBackend : ICameraBackend
{
    private bool _currentlyPickingImage, _pickedImage, _sentImage;
    private StaticCameraWindowViewModel? _windowViewModel;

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
        return _windowViewModel?.Image is not null;
    }

    private async Task GetImageAsync(TopLevel topLevel)
    {
        _windowViewModel = new();
        StaticCameraWindowView window = new()
        {
            DataContext = _windowViewModel,
        };
        await window.ShowDialog((Window)topLevel);
        _currentlyPickingImage = false;
        _pickedImage = true;
        IsActive = true;
    }

    public void Stop()
    {
        IsActive = false;
    }

    public uint[] GetFrame(out uint width, out uint height)
    {
        width = (uint)(_windowViewModel?.Image?.Width ?? 0);
        height = (uint)(_windowViewModel?.Image?.Height ?? 0);
        if (_windowViewModel?.Image is null || _sentImage)
        {
            return [];
        }

        byte[] pixels = [.. _windowViewModel.Image.GetPixelSpan()];
        uint[] pixelsUint = new uint[pixels.Length / 4];
        Buffer.BlockCopy(pixels, 0, pixelsUint, 0, pixels.Length);
        return pixelsUint;
    }
}
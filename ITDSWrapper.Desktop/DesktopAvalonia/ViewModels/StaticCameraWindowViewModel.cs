using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using ITDSWrapper.Assets;
using ITDSWrapper.Desktop.Views;
using ITDSWrapper.ViewModels;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;

namespace ITDSWrapper.Desktop.DesktopAvalonia.ViewModels;

public partial class StaticCameraWindowViewModel : ViewModelBase
{
    public ICommand FromFileCommand { get; }
    public ICommand FromClipboardCommand { get; }

    public SKBitmap? Image { get; private set; }
    [Reactive] public partial string Message { get; set; } = Strings.StaticCameraSelect;

    public StaticCameraWindowViewModel()
    {
        FromFileCommand = ReactiveCommand.CreateFromTask<StaticCameraWindowView>(FromFile);
        FromClipboardCommand = ReactiveCommand.CreateFromTask<StaticCameraWindowView>(FromClipboard);
    }

    private async Task FromFile(StaticCameraWindowView window)
    {
        IStorageFile? file = (await window.StorageProvider.OpenFilePickerAsync(new()
        {
            AllowMultiple = false,
            FileTypeFilter = [new(Strings.FilePickerImageFiles) { Patterns = ["*.png", "*.jpg", "*.bmp", "*.webp"] }]
        })).FirstOrDefault();
        if (file is not null)
        {
            Image = SKBitmap.Decode(await file.OpenReadAsync());
        }
        window.Close();
    }

    private async Task FromClipboard(StaticCameraWindowView window)
    {
        IClipboard? clipboard = window.Clipboard;
        if (clipboard is not null)
        {
            Bitmap? image = await clipboard.TryGetBitmapAsync();
            if (image is not null)
            {
                Image = new(image.PixelSize.Width, image.PixelSize.Height);
                LockedFramebuffer fb = new(Image.GetPixels(), image.PixelSize, Image.RowBytes, image.Dpi,
                    PixelFormat.Rgba8888, AlphaFormat.Opaque, null);
                image.CopyPixels(fb);
                window.Close();
                return;
            }
        }

        Message = Strings.StaticCameraNoClipboardData;
    }
}
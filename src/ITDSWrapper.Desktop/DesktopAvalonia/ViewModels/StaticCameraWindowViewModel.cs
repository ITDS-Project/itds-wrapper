using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using ITDSWrapper.Assets;
using ITDSWrapper.Core;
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
        FromFileCommand = ReactiveCommand.CreateFromTask<StaticCameraWindowView>(FromFileAsync);
        FromClipboardCommand = ReactiveCommand.CreateFromTask<StaticCameraWindowView>(FromClipboardAsync);
    }

    private async Task FromFileAsync(StaticCameraWindowView window)
    {
        IStorageFile? file = (await window.StorageProvider.OpenFilePickerAsync(new()
        {
            AllowMultiple = false,
            FileTypeFilter = [new(Strings.FilePickerImageFiles) { Patterns = ["*.png", "*.jpg", "*.bmp", "*.webp"] }]
        })).FirstOrDefault();
        if (file is not null)
        {
            Image = SKBitmap.Decode(await file.OpenReadAsync());
            if ((double)Image.Width / Image.Height < 4.0 / 3.0)
                Image = PillarboxImage(Image);
        }
        window.Close();
    }

    private async Task FromClipboardAsync(StaticCameraWindowView window)
    {
        IClipboard? clipboard = window.Clipboard;
        if (clipboard is not null)
        {
            Bitmap? image = await clipboard.TryGetBitmapAsync();
            if (image is not null)
            {
                Image = new(image.PixelSize.Width, image.PixelSize.Height);
                Image.CopyFromAvaloniaBitmap(image);
                if ((double)Image.Width / Image.Height < 4.0 / 3.0)
                    Image = PillarboxImage(Image);
                window.Close();
                return;
            }
        }

        Message = Strings.StaticCameraNoClipboardData;
    }

    private static SKBitmap PillarboxImage(SKBitmap bitmap)
    {
        SKBitmap newBitmap = new((int)(bitmap.Height * 4.0 / 3.0), bitmap.Height);
        using SKCanvas canvas = new(newBitmap);
        canvas.DrawColor(SKColors.White);
        canvas.DrawBitmap(bitmap, (int)(newBitmap.Width / 2.0 - bitmap.Width / 2.0), 0, new SKSamplingOptions(SKFilterMode.Nearest));
        canvas.Flush();
        return newBitmap;
    }
}
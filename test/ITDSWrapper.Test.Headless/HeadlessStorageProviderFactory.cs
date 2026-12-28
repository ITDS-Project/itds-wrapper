using System.IO;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Platform.Storage;
using Moq;

namespace ITDSWrapper.Test.Headless;

public class HeadlessStorageProviderFactory : IStorageProviderFactory
{
    public static string PickedFile { get; set; } = string.Empty;

    public IStorageProvider CreateProvider(TopLevel topLevel)
    {
        Mock<IStorageFile> fileMock = new();
        fileMock.Setup(f => f.OpenReadAsync()).ReturnsAsync(() => File.OpenRead(PickedFile));
        fileMock.Setup(f => f.OpenWriteAsync()).ReturnsAsync(() => File.Create(PickedFile));

        Mock<IStorageProvider> providerMock = new();
        providerMock.Setup(p => p.OpenFilePickerAsync(It.IsAny<FilePickerOpenOptions>()))
            .ReturnsAsync([fileMock.Object]);
        providerMock.Setup(p => p.SaveFilePickerAsync(It.IsAny<FilePickerSaveOptions>()))
            .ReturnsAsync(fileMock.Object);
        return providerMock.Object;
    }
}

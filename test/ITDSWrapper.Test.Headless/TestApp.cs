using Avalonia;
using Avalonia.Controls.Platform;
using Avalonia.Headless;
using ReactiveUI.Avalonia;

[assembly: AvaloniaTestApplication(typeof(ITDSWrapper.Test.Headless.TestAppBuilder))]
namespace ITDSWrapper.Test.Headless;

public class TestApp : App
{
    public override void OnFrameworkInitializationCompleted()
    {
    }
}

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>()
        .UseSkia()
        .UseReactiveUI(b => b.WithAvalonia())
        .With<IStorageProviderFactory>(new HeadlessStorageProviderFactory())
        .UseHeadless(new() { UseHeadlessDrawing = false });
}

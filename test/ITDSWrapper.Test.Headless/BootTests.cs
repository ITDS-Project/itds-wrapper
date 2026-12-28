using System.Linq;
using Avalonia;
using Avalonia.Headless.NUnit;
using ITDSWrapper.Core;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class BootTests : WrapperTestBase
{
    [AvaloniaTest]
    public void Boot_ReachesTitleScreen()
    {
        string? border = null;
        bool heardAudio = false;

        OpenWrapper();
        LogInterpreter!.SetNextBorder += b => border = b;

        Assert.That(Helpers.WaitFor(() =>
        {
            heardAudio |= Audio!.CurrentSamples.Any(s => s != 0);
            return border == "TITLE_BG" && heardAudio && IsShowingPicture();
        }, 30), Is.True);
        CaptureFrame();

        Assert.Multiple(() =>
        {
            Assert.That(LogInterpreter?.StartupReceived, Is.True);
            Assert.That(LogInterpreter?.LangReceived, Is.True);
            Assert.That(MainVm?.Wrapper.Fps, Is.EqualTo(59.83).Within(0.01));
            Assert.That(Audio?.CurrentDevice, Is.EqualTo("headless 1"));
        });
    }

    [AvaloniaTest]
    public void Boot_CanCloseAndReopen()
    {
        OpenWrapper();
        Assert.That(Helpers.WaitFor(IsShowingPicture), Is.True);

        CloseWrapper();
        Assert.That(ScreenReader?.IsDisposed, Is.True);

        OpenWrapper();
        Assert.That(Helpers.WaitFor(IsShowingPicture), Is.True);
        CaptureFrame();
    }

    [AvaloniaTest]
    public void Boot_ShowsGameWhenWindowOpensBeforeFirstFrame()
    {
        OpenWrapper(startPaused: true);
        Assert.That(IsShowingPicture(), Is.False);

        PauseDriver?.PushPauseState(false);
        Assert.That(Helpers.WaitFor(IsShowingPicture), Is.True);
        CaptureFrame();
    }

    [AvaloniaTest]
    [TestCase(ScreenLayoutSetting.TOP_BOTTOM, ScreenLayout.TOP_BOTTOM, 256, 384)]
    [TestCase(ScreenLayoutSetting.LEFT_RIGHT, ScreenLayout.LEFT_RIGHT, 512, 192)]
    [TestCase(ScreenLayoutSetting.RIGHT_LEFT, ScreenLayout.RIGHT_LEFT, 512, 192)]
    public void Boot_RestoresSavedScreenLayout(ScreenLayoutSetting savedLayout, ScreenLayout expectedLayout,
        int expectedWidth, int expectedHeight)
    {
        OpenWrapper(new() { BordersEnabled = false, CurrentScreenLayout = savedLayout });
        Assert.That(Helpers.WaitFor(IsShowingPicture), Is.True);
        CaptureFrame();

        Assert.Multiple(() =>
        {
            Assert.That(MainVm?.TargetScreenLayoutIdx, Is.EqualTo((int)expectedLayout));
            Assert.That(MainVm?.CurrentFrame?.Size, Is.EqualTo(new Size(expectedWidth, expectedHeight)));
        });
    }
}

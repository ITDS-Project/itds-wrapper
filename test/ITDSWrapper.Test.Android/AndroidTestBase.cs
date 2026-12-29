using System.Xml.Linq;
using NUnit.Framework;
using SkiaSharp;

namespace ITDSWrapper.Test.Android;

public abstract class AndroidTestBase
{
    private const string Package = "com.intothedreamspring.itdswrapper";

    private int _currentFrame;

    protected static string ProcessId => Helpers.Shell($"pidof {Package}");

    [SetUp]
    public void SetUpApp()
    {
        _currentFrame = 0;
        Helpers.Shell($"pm clear {Package}");
        OpenApp();
    }

    [TearDown]
    public void TearDownApp()
    {
        CaptureFrame();
        CloseApp();
    }

    protected static void LaunchActivity()
    {
        Helpers.Shell($"monkey -p {Package} -c android.intent.category.LAUNCHER 1");
    }

    protected static void OpenApp()
    {
        Helpers.Adb("logcat", "-c");
        LaunchActivity();
        Assert.That(Helpers.WaitFor(ReachedTitleScreen, 180), Is.True, "Game did not reach the title screen");
        DismissAccountPicker();
        Assert.That(Helpers.WaitFor(IsShowingLogo, 60), Is.True, "Title screen is not showing");
    }

    protected static void CloseApp()
    {
        Helpers.Shell($"am force-stop {Package}");
    }

    private static void DismissAccountPicker()
    {
        Assert.That(Helpers.WaitFor(IsShowingAccountPicker, 60), Is.True, "Account picker did not open");
        Assert.That(Helpers.WaitFor(() =>
        {
            if (IsShowingAccountPicker())
            {
                Helpers.Shell("input keyevent BACK");
            }

            return IsFocused();
        }), Is.True, "Account picker did not close");
    }

    private static bool IsShowingAccountPicker()
    {
        string window = GetFocusedWindow();
        return window.Contains(".accounts.") || window.Contains(".auth.");
    }

    private static string GetFocusedWindow()
    {
        return Helpers.Shell("dumpsys window | grep mCurrentFocus");
    }

    protected static bool IsFocused()
    {
        return GetFocusedWindow().Contains($"{Package}/");
    }

    private static bool ReachedTitleScreen()
    {
        return Helpers.Adb("logcat", "-d", "-s", "DOTNET").Contains("BORDER_SET: TITLE_BG");
    }

    private static XElement GetView()
    {
        string view = Helpers.Shell("rm -f /sdcard/view.xml; uiautomator dump /sdcard/view.xml > /dev/null; cat /sdcard/view.xml");
        return string.IsNullOrEmpty(view) ? new("hierarchy") : XElement.Parse(view);
    }

    protected static XElement? FindText(string text)
    {
        return GetView().Descendants().FirstOrDefault(e => e.GetAttribute("text") == text);
    }

    protected static void TapText(string text)
    {
        XElement? element = null;
        Assert.That(Helpers.WaitFor(() => (element = FindText(text)) is not null), Is.True, $"Could not find {text}");
        element?.Tap();
    }

    private static string TakeScreenshot()
    {
        string file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.png");
        Helpers.Shell("screencap -p /sdcard/screen.png");
        Helpers.Adb("pull", "/sdcard/screen.png", file);
        return file;
    }

    private static SKColor[] GetGamePixels(bool middleOnly = false)
    {
        XElement? screen = GetView().Descendants().FirstOrDefault(e => e.GetAttribute("resource-id") == "DsScreen");
        if (screen is null)
            return [];

        SKRectI bounds = screen.GetBounds();
        if (middleOnly)
        {
            bounds.Inflate(-bounds.Width / 4, -bounds.Height / 4);
        }

        string file = TakeScreenshot();
        using SKBitmap screenshot = SKBitmap.Decode(file);
        using SKBitmap game = new();
        screenshot.ExtractSubset(game, bounds);
        File.Delete(file);
        return game.Pixels;
    }

    protected static bool IsShowingLogo()
    {
        SKColor[] pixels = GetGamePixels();
        return pixels.Count(p => p is { Red: > 200, Green: > 200, Blue: > 200 }) > pixels.Length / 50;
    }

    protected static bool IsGameRunning()
    {
        // Basically -- two successive screenshots not being equal to each other means the game is running
        return !GetGamePixels(middleOnly: true).SequenceEqual(GetGamePixels(middleOnly: true));
    }

    protected void CaptureFrame()
    {
        string testDir = Path.Combine(TestContext.CurrentContext.TestDirectory, "artifacts",
            TestContext.CurrentContext.Test.Name);
        Directory.CreateDirectory(testDir);
        string file = Path.Combine(testDir, $"{_currentFrame++:D2}.png");
        File.Move(TakeScreenshot(), file, true);
        TestContext.AddTestAttachment(file, $"{_currentFrame}");
    }
}

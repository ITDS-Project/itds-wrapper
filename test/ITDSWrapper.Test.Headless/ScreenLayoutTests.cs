using System.Linq;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using ITDSWrapper.Core;
using ITDSWrapper.Graphics;
using Libretro.NET.Bindings;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class ScreenLayoutTests : WrapperTestBase
{
    private void OpenToTitleScreen(ScreenLayoutSetting layout)
    {
        OpenWrapper(new() { BordersEnabled = false, CurrentScreenLayout = layout });
        AssertLayout(layout == ScreenLayoutSetting.AUTO ? ScreenLayout.TOP_BOTTOM : (ScreenLayout)(layout - 1));
    }

    private void SelectLayout(ScreenLayoutSetting layout)
    {
        Window!.PressKey(PhysicalKey.Escape);
        while (MainVm!.TargetScreenLayoutOptionIdx != (int)layout)
        {
            MainVm.ChangeScreenLayoutCommand.Execute(true);
        }
        Window!.PressKey(PhysicalKey.Escape);
    }

    private void RecommendLayout(string layout)
    {
        LogInterpreter!.SendCommand("RECOMMENDED_SCREEN_LAYOUT", layout);
    }

    private bool IsLogoOnTopScreen(ScreenLayout layout)
    {
        byte[] frame = MainVm!.CurrentFrame!.Frame;
        int topScreenPixels = 0, touchScreenPixels = 0;
        for (int i = 0; i < frame.Length; i += 4)
        {
            if (frame[i] < 200 || frame[i + 1] < 200 || frame[i + 2] < 200)
                continue;

            bool firstScreen = layout == ScreenLayout.TOP_BOTTOM ? i < frame.Length / 2 : i / 4 % 512 < 256;
            if (firstScreen == (layout != ScreenLayout.RIGHT_LEFT))
                topScreenPixels++;
            else
                touchScreenPixels++;
        }

        return topScreenPixels > 2000 && touchScreenPixels < 1000;
    }

    private void AssertLayout(ScreenLayout layout)
    {
        Assert.That(Helpers.WaitFor(() => IsLogoOnTopScreen(layout), 20), Is.True, $"Game is not in {layout}");
        CaptureFrame();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.TargetScreenLayoutIdx, Is.EqualTo((int)layout));
            Assert.That(MainVm?.CurrentFrame?.Size,
                Is.EqualTo(layout == ScreenLayout.TOP_BOTTOM ? new Size(256, 384) : new Size(512, 192)));
        }
    }

    private short GetPointerInput(uint id)
    {
        return MainVm!.Wrapper.OnCheckInput(0, RetroBindings.RETRO_DEVICE_POINTER, 0, id);
    }

    private Point GetScreenPoint(double x, double y)
    {
        EmuImage screen = Window!.GetVisualDescendants().OfType<EmuImage>().First();
        return screen.TranslatePoint(new(screen.Bounds.Width * x, screen.Bounds.Height * y), Window!)!.Value;
    }

    [AvaloniaTest]
    public void ScreenLayout_CanSwitchBetweenAllLayouts()
    {
        OpenToTitleScreen(ScreenLayoutSetting.TOP_BOTTOM);

        SelectLayout(ScreenLayoutSetting.LEFT_RIGHT);
        AssertLayout(ScreenLayout.LEFT_RIGHT);

        SelectLayout(ScreenLayoutSetting.RIGHT_LEFT);
        AssertLayout(ScreenLayout.RIGHT_LEFT);

        SelectLayout(ScreenLayoutSetting.TOP_BOTTOM);
        AssertLayout(ScreenLayout.TOP_BOTTOM);

        SelectLayout(ScreenLayoutSetting.RIGHT_LEFT);
        AssertLayout(ScreenLayout.RIGHT_LEFT);
    }

    [AvaloniaTest]
    public void ScreenLayout_AutoFollowsGame()
    {
        OpenToTitleScreen(ScreenLayoutSetting.AUTO);

        RecommendLayout("Horizontal");
        AssertLayout(ScreenLayout.LEFT_RIGHT);

        RecommendLayout("Vertical");
        AssertLayout(ScreenLayout.TOP_BOTTOM);
        Assert.That(MainVm?.WrapperSettings.CurrentScreenLayout, Is.EqualTo(ScreenLayoutSetting.AUTO));
    }

    [AvaloniaTest]
    public void ScreenLayout_IgnoresGameUntilSwitchedToAuto()
    {
        OpenToTitleScreen(ScreenLayoutSetting.RIGHT_LEFT);

        RecommendLayout("Horizontal");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Helpers.WaitFor(() => LogInterpreter?.RecommendedScreenLayout == ScreenLayout.LEFT_RIGHT), Is.True);
            Assert.That(Helpers.WaitFor(() => IsLogoOnTopScreen(ScreenLayout.LEFT_RIGHT), 1), Is.False);
        }
        AssertLayout(ScreenLayout.RIGHT_LEFT);

        SelectLayout(ScreenLayoutSetting.AUTO);
        AssertLayout(ScreenLayout.LEFT_RIGHT);
    }

    [AvaloniaTest]
    public void ScreenLayout_AutoFollowsGameAfterSwitchingFromMatchingLayout()
    {
        OpenToTitleScreen(ScreenLayoutSetting.AUTO);
        SelectLayout(ScreenLayoutSetting.LEFT_RIGHT);
        AssertLayout(ScreenLayout.LEFT_RIGHT);

        RecommendLayout("Horizontal");
        Assert.That(Helpers.WaitFor(() => LogInterpreter?.RecommendedScreenLayout == ScreenLayout.LEFT_RIGHT), Is.True);
        SelectLayout(ScreenLayoutSetting.AUTO);
        AssertLayout(ScreenLayout.LEFT_RIGHT);

        RecommendLayout("Vertical");
        AssertLayout(ScreenLayout.TOP_BOTTOM);
    }

    [AvaloniaTest]
    [TestCase(ScreenLayoutSetting.TOP_BOTTOM, 0.25, 0.75, 0.25, 0.25)]
    [TestCase(ScreenLayoutSetting.LEFT_RIGHT, 0.75, 0.25, 0.25, 0.25)]
    [TestCase(ScreenLayoutSetting.RIGHT_LEFT, 0.25, 0.25, 0.75, 0.25)]
    public void ScreenLayout_TouchOnlyRegistersOnTouchScreen(ScreenLayoutSetting layout, double touchX, double touchY,
        double topX, double topY)
    {
        OpenToTitleScreen(layout);

        Window!.MouseDown(GetScreenPoint(touchX, touchY), MouseButton.Left);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetPointerInput(RetroBindings.RETRO_DEVICE_ID_POINTER_PRESSED), Is.EqualTo(1));
            Assert.That(GetPointerInput(RetroBindings.RETRO_DEVICE_ID_POINTER_X),
                Is.EqualTo(ushort.MaxValue * (touchX - 0.5)).Within(100));
            Assert.That(GetPointerInput(RetroBindings.RETRO_DEVICE_ID_POINTER_Y),
                Is.EqualTo(ushort.MaxValue * (touchY - 0.5)).Within(100));
        }

        Window!.MouseUp(GetScreenPoint(touchX, touchY), MouseButton.Left);
        Assert.That(GetPointerInput(RetroBindings.RETRO_DEVICE_ID_POINTER_PRESSED), Is.Zero);

        Window!.MouseDown(GetScreenPoint(topX, topY), MouseButton.Left);
        Assert.That(GetPointerInput(RetroBindings.RETRO_DEVICE_ID_POINTER_PRESSED), Is.Zero);
    }
}

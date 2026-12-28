using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using ITDSWrapper.Assets;
using ITDSWrapper.Core;
using ITDSWrapper.Input;
using ITDSWrapper.ViewModels.Controls;
using ITDSWrapper.Views.Controls;
using Libretro.NET.Bindings;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class MobileViewTests : WrapperTestBase
{
    private void OpenMobileToTitleScreen(bool fullLayout = false, bool haptics = true)
    {
        OpenWrapper(new()
        {
            BordersEnabled = false,
            VirtualButtonFullLayout = fullLayout,
            VirtualButtonHaptics = haptics,
        }, mobile: true);
        Assert.That(Helpers.WaitFor(() => LogInterpreter!.ReachedTitleScreen, 30), Is.True);
    }

    private Point GetPoint(object? viewModel, double x = 0.5, double y = 0.5)
    {
        Control control = Window!.GetVisualDescendants().OfType<UserControl>()
            .First(c => c.DataContext == viewModel && c.IsEffectivelyVisible);
        return control.TranslatePoint(new(control.Bounds.Width * x, control.Bounds.Height * y), Window!)!.Value;
    }

    private void Tap(Point point)
    {
        Window!.MouseDown(point, MouseButton.Left);
        Window!.MouseUp(point, MouseButton.Left);
    }

    private uint[] GetPressedButtons()
    {
        return [.. InputDescriptions.Descriptions.Keys
            .Where(id => MainVm!.Wrapper.OnCheckInput(0, RetroBindings.RETRO_DEVICE_JOYPAD, 0, id) == 1)];
    }

    [AvaloniaTest]
    public void Mobile_VirtualButtonsReachGame()
    {
        OpenMobileToTitleScreen(fullLayout: true);
        CaptureFrame();

        (VirtualButtonViewModel? Button, uint Id)[] buttons =
        [
            (MainVm!.AButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A),
            (MainVm!.BButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_B),
            (MainVm!.XButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_X),
            (MainVm!.YButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_Y),
            (MainVm!.LButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_L),
            (MainVm!.RButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_R),
            (MainVm!.StartButton, RetroBindings.RETRO_DEVICE_ID_JOYPAD_START),
        ];
        foreach ((VirtualButtonViewModel? button, uint id) in buttons)
        {
            Window!.MouseDown(GetPoint(button), MouseButton.Left);
            Assert.That(GetPressedButtons(), Is.EqualTo(new[] { id }), button?.Label);
            Window!.MouseUp(GetPoint(button), MouseButton.Left);
            Assert.That(GetPressedButtons(), Is.Empty, button?.Label);
        }
    }

    [AvaloniaTest]
    public void Mobile_DPadReachesGame()
    {
        OpenMobileToTitleScreen();

        Window!.MouseDown(GetPoint(MainVm!.Dpad, 0.5, 0.1), MouseButton.Left);
        Assert.That(GetPressedButtons(), Is.EqualTo(new[] { RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP }));

        Window!.MouseMove(GetPoint(MainVm!.Dpad, 0.9, 0.5));
        Assert.That(GetPressedButtons(), Is.EqualTo(new[] { RetroBindings.RETRO_DEVICE_ID_JOYPAD_RIGHT }));

        Window!.MouseMove(GetPoint(MainVm!.Dpad, 0.15, 0.85));
        Assert.That(GetPressedButtons(), Is.EquivalentTo(new[]
        {
            RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN, RetroBindings.RETRO_DEVICE_ID_JOYPAD_LEFT,
        }));

        Window!.MouseUp(GetPoint(MainVm!.Dpad, 0.15, 0.85), MouseButton.Left);
        Assert.That(GetPressedButtons(), Is.Empty);
    }

    [AvaloniaTest]
    public void Mobile_MenuButtonOpensMobileMenu()
    {
        OpenMobileToTitleScreen();
        Tap(GetPoint(MainVm!.MenuButton));
        Assert.That(MainVm?.DisplayMenuOverlay, Is.True);
        CaptureFrame();

        string?[] buttons = [.. Window!.GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsEffectivelyVisible).Select(b => b.Content as string)];
        Assert.Multiple(() =>
        {
            Assert.That(buttons, Does.Contain(Strings.SystemSettings));
            Assert.That(buttons, Does.Not.Contain(Strings.ModsHeader));
            Assert.That(buttons, Does.Not.Contain(Strings.SettingsQuitToDesktop));
        });

        Window!.ClickButton(Strings.SystemSettings);
        Assert.That(MainVm?.ShowSidebar, Is.False);
        CaptureFrame();

        Window!.ClickButton(Strings.SettingsBack);
        Assert.Multiple(() =>
        {
            Assert.That(MainVm?.ShowSidebar, Is.True);
            Assert.That(MainVm?.SystemSettingsMenuOpen, Is.False);
        });
    }

    [AvaloniaTest]
    public void Mobile_RotatingChangesScreenLayout()
    {
        OpenMobileToTitleScreen();
        AssertLayout(ScreenLayout.TOP_BOTTOM);

        Window!.Width = 1280;
        Window!.Height = 960;
        AssertLayout(ScreenLayout.LEFT_RIGHT);

        Window!.Width = 960;
        Window!.Height = 1280;
        AssertLayout(ScreenLayout.TOP_BOTTOM);
    }

    [AvaloniaTest]
    public void Mobile_VirtualControlsHideWhileUsingController()
    {
        ((App)Application.Current!).InputDrivers = [new DefaultInputDriver(true, () => { })];
        OpenMobileToTitleScreen();
        Assert.That(MainVm?.DisplayVirtualControls, Is.True);

        MainVm!.CurrentInputDriver = 1;
        Assert.That(MainVm?.DisplayVirtualControls, Is.False);
        CaptureFrame();

        Tap(new(Window!.Width / 2, Window!.Height / 4));
        Assert.That(MainVm?.DisplayVirtualControls, Is.True);
    }

    [AvaloniaTest]
    [TestCase(true)]
    [TestCase(false)]
    public void Mobile_HapticsFollowSetting(bool haptics)
    {
        OpenMobileToTitleScreen(haptics: haptics);

        Tap(GetPoint(MainVm!.AButton));
        int timesFired = Haptics!.TimesFired;
        Assert.That(timesFired > 0, Is.EqualTo(haptics));

        Tap(GetPoint(MainVm!.Dpad, 0.5, 0.1));
        Assert.That(Haptics!.TimesFired > timesFired, Is.EqualTo(haptics));
    }
}

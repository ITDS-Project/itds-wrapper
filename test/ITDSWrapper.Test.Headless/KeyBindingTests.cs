using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using ITDSWrapper.Assets;
using ITDSWrapper.Input;
using Libretro.NET.Bindings;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class KeyBindingTests : WrapperTestBase
{
    private void OpenToTitleScreen()
    {
        OpenWrapper();
        Assert.That(Helpers.WaitFor(() => LogInterpreter!.ReachedTitleScreen, 30), Is.True);
    }

    private void OpenKeyBindings()
    {
        Window!.PressKey(PhysicalKey.Escape);
        Window!.ClickButton(Strings.SettingsController);
        Window!.ClickButton(Strings.ModifyControlBindings);
    }

    private InputBinding GetBinding(uint action)
    {
        return MainVm!.KeyBindingsPage.InputBindings.First(b => b.Action == action);
    }

    private Button GetKeyButton(uint action)
    {
        return Window!.GetVisualDescendants().OfType<Button>()
            .First(b => b.DataContext == GetBinding(action) && "Keyboard".Equals(b.Tag));
    }

    private void Rebind(uint action, PhysicalKey key)
    {
        Window!.ClickButton(GetKeyButton(action));
        Window!.PressKey(key);
        Assert.That(Helpers.WaitFor(() => GetBinding(action).KeyboardKey == key), Is.True, $"Could not bind {key}");
    }

    private bool KeyPresses(PhysicalKey key, uint action)
    {
        Window!.KeyPressQwerty(key, RawInputModifiers.None);
        bool pressed = MainVm!.Wrapper.OnCheckInput(0, RetroBindings.RETRO_DEVICE_JOYPAD, 0, action) == 1;
        Window!.KeyReleaseQwerty(key, RawInputModifiers.None);
        return pressed;
    }

    [AvaloniaTest]
    public void KeyBindings_ReboundKeyReachesGame()
    {
        OpenToTitleScreen();
        Assert.That(KeyPresses(PhysicalKey.X, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.True);

        OpenKeyBindings();
        Rebind(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A, PhysicalKey.J);
        Assert.That(GetKeyButton(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A).Content, Is.EqualTo("J"));
        CaptureFrame();

        Window!.PressKey(PhysicalKey.Escape);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeyPresses(PhysicalKey.J, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.True);
            Assert.That(KeyPresses(PhysicalKey.X, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.False);
            Assert.That(KeyPresses(PhysicalKey.Z, RetroBindings.RETRO_DEVICE_ID_JOYPAD_B), Is.True);
        }
    }

    [AvaloniaTest]
    public void KeyBindings_AreRestoredAfterReopening()
    {
        OpenToTitleScreen();
        OpenKeyBindings();
        Rebind(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A, PhysicalKey.J);
        Window!.PressKey(PhysicalKey.Escape);
        CloseWrapper();

        OpenToTitleScreen();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(KeyPresses(PhysicalKey.J, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.True);
            Assert.That(KeyPresses(PhysicalKey.X, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.False);
        }

        OpenKeyBindings();
        Assert.That(GetKeyButton(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A).Content, Is.EqualTo("J"));
    }

    [AvaloniaTest]
    public void KeyBindings_KeepsOldKeyWhenNothingIsPressed()
    {
        OpenToTitleScreen();
        OpenKeyBindings();

        Button button = GetKeyButton(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A);
        Window!.ClickButton(button);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(button.Background, Is.EqualTo(Brushes.AliceBlue));
            Assert.That(Helpers.WaitFor(() => !Equals(button.Background, Brushes.AliceBlue)), Is.True);
            Assert.That(button.Content, Is.EqualTo("X"));
        }

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(KeyPresses(PhysicalKey.X, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.True);
    }

    [AvaloniaTest]
    [TestCase(PhysicalKey.Enter)]
    [TestCase(PhysicalKey.Space)]
    [TestCase(PhysicalKey.Tab)]
    public void KeyBindings_CanUseMenuNavigationKeys(PhysicalKey key)
    {
        OpenToTitleScreen();
        OpenKeyBindings();
        Rebind(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A, key);

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(KeyPresses(key, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.True);
    }

    [AvaloniaTest]
    public void KeyBindings_OnlyRecordsOncePerKey()
    {
        OpenToTitleScreen();
        OpenKeyBindings();

        Button button = GetKeyButton(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A);
        button.Command!.Execute(button);
        button.Command!.Execute(button);
        Window!.PressKey(PhysicalKey.J);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Helpers.WaitFor(() => button.Content!.Equals("J")), Is.True);

            Assert.That(Helpers.WaitFor(() => Equals(button.Background, Brushes.AliceBlue), 6), Is.False);
        }
    }

    [AvaloniaTest]
    public void KeyBindings_CanRebindMenuKey()
    {
        OpenToTitleScreen();
        OpenKeyBindings();
        Rebind(RetroBindings.RETRO_DEVICE_ID_JOYPAD_SELECT, PhysicalKey.M);

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(MainVm?.DisplayMenuOverlay, Is.True);

        Window!.PressKey(PhysicalKey.M);
        Assert.That(MainVm?.DisplayMenuOverlay, Is.False);

        Window!.PressKey(PhysicalKey.M);
        Assert.That(MainVm?.DisplayMenuOverlay, Is.True);
    }
}

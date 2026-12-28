using Avalonia.Headless.NUnit;
using Avalonia.Input;
using ITDSWrapper.Assets;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class MenuTests : WrapperTestBase
{
    private void AssertMenuOpen(bool open)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.DisplayMenuOverlay, Is.EqualTo(open));
            Assert.That(PauseDriver?.IsPaused(), Is.EqualTo(open));
            Assert.That(Audio?.IsPaused, Is.EqualTo(open));
        }
    }

    private void AssertSubmenuOpen(bool system = false, bool controller = false, bool keyBindings = false,
        bool mods = false)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.SystemSettingsMenuOpen, Is.EqualTo(system));
            Assert.That(MainVm?.ControllerSettingsMenuOpen, Is.EqualTo(controller));
            Assert.That(MainVm?.KeyBindingsSettingsMenuOpen, Is.EqualTo(keyBindings));
            Assert.That(MainVm?.ModsMenuOpen, Is.EqualTo(mods));
        }
    }

    [AvaloniaTest]
    public void Menu_EscapeOpensAndClosesMenu()
    {
        OpenWrapper();
        AssertMenuOpen(false);

        Window!.PressKey(PhysicalKey.Escape);
        AssertMenuOpen(true);
        AssertSubmenuOpen();
        CaptureFrame();

        Window!.PressKey(PhysicalKey.Escape);
        AssertMenuOpen(false);
        CaptureFrame();
    }

    [AvaloniaTest]
    public void Menu_BackToGameClosesMenu()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);

        Window!.ClickButton(Strings.SettingsBackToGame);
        AssertMenuOpen(false);
    }

    [AvaloniaTest]
    public void Menu_OnlyOneSubmenuOpensAtATime()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);

        Window!.ClickButton(Strings.SystemSettings);
        AssertSubmenuOpen(system: true);
        CaptureFrame();

        Window!.ClickButton(Strings.SettingsController);
        AssertSubmenuOpen(controller: true);
        CaptureFrame();

        Window!.ClickButton(Strings.ModsHeader);
        AssertSubmenuOpen(mods: true);
        CaptureFrame();

        Window!.ClickButton(Strings.SystemSettings);
        AssertSubmenuOpen(system: true);
        Assert.That(MainVm?.ShowSidebar, Is.True);
        AssertMenuOpen(true);
    }

    [AvaloniaTest]
    public void Menu_KeyBindingsReturnsToControllerSettings()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);
        Window!.ClickButton(Strings.SettingsController);

        Window!.ClickButton(Strings.ModifyControlBindings);
        AssertSubmenuOpen(keyBindings: true);
        Assert.That(MainVm?.InputBindings, Has.Count.EqualTo(12));
        CaptureFrame();

        Window!.ClickButton(Strings.DoneButton);
        AssertSubmenuOpen(controller: true);
    }

    [AvaloniaTest]
    public void Menu_QuitCanBeCancelled()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);

        Window!.ClickButton(Strings.SettingsQuitToDesktop);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.DisplayModal, Is.True);
            Assert.That(MainVm?.ModalBody, Is.EqualTo(Strings.ConfirmQuitToDesktop));
        }
        CaptureFrame();

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(MainVm?.DisplayModal, Is.True);
        AssertMenuOpen(true);

        Window!.ClickButton(Strings.ModalCancelButton);
        Assert.That(MainVm?.DisplayModal, Is.False);
        AssertMenuOpen(true);
    }
}

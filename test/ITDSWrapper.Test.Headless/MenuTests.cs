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

    [AvaloniaTest]
    public void Menu_EscapeOpensAndClosesMenu()
    {
        OpenWrapper();
        AssertMenuOpen(false);

        Window!.PressKey(PhysicalKey.Escape);
        AssertMenuOpen(true);
        Assert.That(MainVm?.CurrentMenuPage, Is.Null);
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
        Assert.That(MainVm?.CurrentMenuPage, Is.EqualTo(MainVm?.SystemSettingsPage));
        CaptureFrame();

        Window!.ClickButton(Strings.SettingsController);
        Assert.That(MainVm?.CurrentMenuPage, Is.EqualTo(MainVm?.ControlsPage));
        CaptureFrame();

        Window!.ClickButton(Strings.ModsHeader);
        Assert.That(MainVm?.CurrentMenuPage, Is.EqualTo(MainVm?.ModsPage));
        CaptureFrame();

        Window!.ClickButton(Strings.SystemSettings);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.CurrentMenuPage, Is.EqualTo(MainVm?.SystemSettingsPage));
            Assert.That(MainVm?.ShowSidebar, Is.True);
        }
        AssertMenuOpen(true);
    }

    [AvaloniaTest]
    public void Menu_KeyBindingsReturnsToControllerSettings()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);
        Window!.ClickButton(Strings.SettingsController);

        Window!.ClickButton(Strings.ModifyControlBindings);
        Assert.That(MainVm?.CurrentMenuPage, Is.EqualTo(MainVm?.KeyBindingsPage));
        Assert.That(MainVm?.KeyBindingsPage.InputBindings, Has.Count.EqualTo(12));
        CaptureFrame();

        Window!.ClickButton(Strings.DoneButton);
        Assert.That(MainVm?.CurrentMenuPage, Is.EqualTo(MainVm?.ControlsPage));
    }

    [AvaloniaTest]
    public void Menu_QuitCanBeCancelled()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);

        Window!.ClickButton(Strings.SettingsQuitToDesktop);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.Modal, Is.Not.Null);
            Assert.That(MainVm?.Modal?.ModalBody, Is.EqualTo(Strings.ConfirmQuitToDesktop));
        }
        CaptureFrame();

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(MainVm?.Modal, Is.Not.Null);
        AssertMenuOpen(true);

        Window!.ClickButton(Strings.ModalCancelButton);
        Assert.That(MainVm?.Modal, Is.Null);
        AssertMenuOpen(true);
    }
}

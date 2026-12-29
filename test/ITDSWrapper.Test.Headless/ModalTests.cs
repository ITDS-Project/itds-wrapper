using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using ITDSWrapper.Assets;
using ITDSWrapper.ViewModels.Components;
using ITDSWrapper.Views.Components;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class ModalTests : WrapperTestBase
{
    private void OpenMenu()
    {
        OpenWrapper();
        Window!.PressKey(PhysicalKey.Escape);
    }

    private Rect GetBounds(Control control)
    {
        return new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(Window!)!.Value);
    }

    private T GetModalControl<T>(string className) where T : Control
    {
        return Window!.GetVisualDescendants().OfType<ModalView>().First()
            .GetVisualDescendants().OfType<T>().First(c => c.Classes.Contains(className));
    }

    [AvaloniaTest]
    [TestCase(ModalButton.Back, ModalButton.Ok)]
    [TestCase(ModalButton.Cancel, ModalButton.Confirm)]
    public void Modal_ShowsTextAndButtons(params ModalButton[] buttons)
    {
        OpenMenu();
        MainVm!.ShowModal("Header", "Body", [.. buttons], _ => { });
        Window!.UpdateLayout();
        CaptureFrame();

        string?[] visibleButtons = [.. Window!.GetVisualDescendants().OfType<ModalView>().First()
            .GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsEffectivelyVisible).Select(b => b.CommandParameter as string)];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetModalControl<TextBlock>("modal-header").Text, Is.EqualTo("Header"));
            Assert.That(GetModalControl<TextBlock>("modal").Text, Is.EqualTo("Body"));
            Assert.That(visibleButtons, Is.EqualTo(buttons.Select(b => b.ToString())));
        }
    }

    [AvaloniaTest]
    public void Modal_ButtonsCloseModalAndReturnResult()
    {
        OpenMenu();
        (string Text, ModalButton Button)[] buttons =
        [
            (Strings.ModalBackButton, ModalButton.Back),
            (Strings.ModalCancelButton, ModalButton.Cancel),
            (Strings.ModalOkButton, ModalButton.Ok),
            (Strings.ModalConfirmButton, ModalButton.Confirm),
        ];

        foreach ((string text, ModalButton button) in buttons)
        {
            ModalButton? clicked = null;
            MainVm!.ShowModal("Header", "Body", [button], b => clicked = b);
            Window!.UpdateLayout();
            Window!.ClickButton(text);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(clicked, Is.EqualTo(button));
                Assert.That(MainVm?.Modal, Is.Null);
                Assert.That(MainVm?.DisplayMenuOverlay, Is.True);
            }
        }
    }

    [AvaloniaTest]
    public void Modal_CanOpenAnotherModal()
    {
        OpenMenu();
        MainVm!.ShowModal("First", "Body", [ModalButton.Ok],
            _ => MainVm!.ShowModal("Second", "Body", [ModalButton.Ok], _ => { }));
        Window!.UpdateLayout();

        Window!.ClickButton(Strings.ModalOkButton);
        Assert.That(MainVm?.Modal?.ModalHeader, Is.EqualTo("Second"));

        Window!.ClickButton(Strings.ModalOkButton);
        Assert.That(MainVm?.Modal, Is.Null);
    }

    [AvaloniaTest]
    public void Modal_ApplyingModsClosesMenu()
    {
        OpenWrapper();
        Assert.That(Helpers.WaitFor(() => LogInterpreter!.ReachedTitleScreen, 30), Is.True);
        Window!.PressKey(PhysicalKey.Escape);

        MainVm!.ModsPage.ApplyModChangesCommand.Execute(null);
        Window!.UpdateLayout();
        Window!.ClickButton(Strings.ModalConfirmButton);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MainVm?.Modal, Is.Null);
            Assert.That(MainVm?.DisplayMenuOverlay, Is.False);
            Assert.That(PauseDriver?.IsPaused(), Is.False);
        }
    }

    [AvaloniaTest]
    [TestCase(1024, 768)]
    [TestCase(1920, 1080)]
    public void Modal_FitsAndDimsWindow(int width, int height)
    {
        OpenMenu();
        Window!.WindowState = WindowState.Normal;
        Window!.Width = width;
        Window!.Height = height;
        MainVm!.ShowModal(Strings.SettingsImportSave, Strings.ImportSaveReloadGameConfirm,
            [ModalButton.Cancel, ModalButton.Confirm], _ => { });
        Window!.UpdateLayout();
        CaptureFrame();

        Rect window = new(0, 0, width, height);
        Rect modal = GetBounds(GetModalControl<Grid>("modal"));
        Rect dimming = GetBounds(GetModalControl<Border>("modaldimming"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(window.Contains(modal), Is.True, $"Modal is at {modal}");
            Assert.That(dimming.Inflate(1).Contains(window), Is.True, $"Dimming only covers {dimming}");
        }
    }
}

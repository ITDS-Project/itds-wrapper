using System.IO;
using System.Linq;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using ITDSWrapper.Assets;
using ITDSWrapper.Core;
using Libretro.NET;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class SaveFileTests : WrapperTestBase
{
    private byte[] _oldSave = [];
    private byte[] _newSave = [];

    private void OpenWithSave(ScreenLayoutSetting layout = ScreenLayoutSetting.TOP_BOTTOM)
    {
        OpenWrapper(new() { BordersEnabled = false, CurrentScreenLayout = layout });
        Assert.That(Helpers.WaitFor(() => LogInterpreter!.ReachedTitleScreen, 30), Is.True);
        Window!.PressKey(PhysicalKey.Escape);

        _oldSave = SaveFileManager.GetSaveFile()!;
        _newSave = [.. _oldSave];
        _newSave[^1] ^= 0xFF;
        HeadlessStorageProviderFactory.PickedFile = Path.Combine(RetroWrapper.BaseDirectory, "picked.sav");
    }

    private void ImportSave(byte[] save, string modalButton)
    {
        File.WriteAllBytes(HeadlessStorageProviderFactory.PickedFile, save);
        LogInterpreter!.ReachedTitleScreen = false;
        Window!.ClickButton(Strings.SettingsImportSave);
        Assert.That(Helpers.WaitFor(() => MainVm!.DisplayModal), Is.True);
        Window!.ClickButton(modalButton);
    }

    [AvaloniaTest]
    public void SaveFile_CanExport()
    {
        OpenWithSave();

        Window!.ClickButton(Strings.SettingsExportSave);
        Assert.That(Helpers.WaitFor(() => File.Exists(HeadlessStorageProviderFactory.PickedFile)), Is.True);
        Assert.That(File.ReadAllBytes(HeadlessStorageProviderFactory.PickedFile), Is.EqualTo(_oldSave));
    }

    [AvaloniaTest]
    public void SaveFile_ImportReplacesSaveAndRestartsGame()
    {
        OpenWithSave();

        ImportSave(_newSave, Strings.ModalConfirmButton);
        Assert.That(Helpers.WaitFor(() => SaveFileManager.GetSaveFile()?.SequenceEqual(_newSave) ?? false), Is.True);

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(Helpers.WaitFor(() => LogInterpreter!.ReachedTitleScreen, 30), Is.True);
        CaptureFrame();
    }

    [AvaloniaTest]
    public void SaveFile_ImportCanBeCancelled()
    {
        OpenWithSave();

        ImportSave(_newSave, Strings.ModalCancelButton);
        Assert.That(MainVm?.DisplayModal, Is.False);

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(Helpers.WaitFor(() => LogInterpreter!.ReachedTitleScreen, 5), Is.False);
        Assert.That(SaveFileManager.GetSaveFile(), Is.EqualTo(_oldSave));
    }

    [AvaloniaTest]
    public void SaveFile_ImportKeepsScreenLayout()
    {
        OpenWithSave(ScreenLayoutSetting.LEFT_RIGHT);

        ImportSave(_newSave, Strings.ModalConfirmButton);
        Assert.That(Helpers.WaitFor(() => SaveFileManager.GetSaveFile()?.SequenceEqual(_newSave) ?? false), Is.True);

        Window!.PressKey(PhysicalKey.Escape);
        AssertLayout(ScreenLayout.LEFT_RIGHT);
    }
}

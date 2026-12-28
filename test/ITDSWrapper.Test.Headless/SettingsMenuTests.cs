using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using ITDSWrapper.Assets;
using ITDSWrapper.Core;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

[TestFixture]
public class SettingsMenuTests : WrapperTestBase
{
    private void OpenSystemSettings()
    {
        Window!.Width = 1440;
        Window!.Height = 810;
        Window!.PressKey(PhysicalKey.Escape);
        Window!.ClickButton(Strings.SystemSettings);
    }

    private Control[] GetSettingRow(string setting)
    {
        Label label = Window!.GetVisualDescendants().OfType<Label>()
            .First(l => l.IsEffectivelyVisible && setting.Equals(l.Content));
        return [.. ((Grid)label.Parent!).Children.Where(c => Grid.GetRow(c) == Grid.GetRow(label))];
    }

    private object? GetSettingValue(string setting)
    {
        return GetSettingRow(setting).OfType<Label>().Last().Content;
    }

    private void ClickNext(string setting)
    {
        Window!.ClickButton(GetSettingRow(setting).OfType<Button>().Last());
    }

    private void ClickPrevious(string setting)
    {
        Window!.ClickButton(GetSettingRow(setting).OfType<Button>().First());
    }

    [AvaloniaTest]
    public void Settings_CanChangeWindowingMode()
    {
        OpenWrapper();
        OpenSystemSettings();
        Assert.That(Window?.WindowState, Is.EqualTo(WindowState.FullScreen));

        ClickNext(Strings.WindowStateSettingsLabel);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.WindowStateSettingsLabel), Is.EqualTo(Strings.WindowStateBorderless));
            Assert.That(Window?.WindowState, Is.EqualTo(WindowState.Maximized));
            Assert.That(Window?.WindowDecorations, Is.EqualTo(WindowDecorations.None));
        }

        ClickNext(Strings.WindowStateSettingsLabel);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.WindowStateSettingsLabel), Is.EqualTo(Strings.WindowStateWindowed));
            Assert.That(Window?.WindowState, Is.EqualTo(WindowState.Maximized));
            Assert.That(Window?.WindowDecorations, Is.EqualTo(WindowDecorations.Full));
        }

        ClickNext(Strings.WindowStateSettingsLabel);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.WindowStateSettingsLabel), Is.EqualTo(Strings.WindowStateFullScreen));
            Assert.That(Window?.WindowState, Is.EqualTo(WindowState.FullScreen));
        }

        ClickPrevious(Strings.WindowStateSettingsLabel);
        Assert.That(GetSettingValue(Strings.WindowStateSettingsLabel), Is.EqualTo(Strings.WindowStateWindowed));
    }

    [AvaloniaTest]
    public void Settings_ScreenLayoutChangesWhenMenuCloses()
    {
        OpenWrapper();
        OpenSystemSettings();

        ClickPrevious(Strings.SettingsScreenLayout);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsScreenLayout), Is.EqualTo(Strings.ScreenLayoutRightLeft));
            Assert.That(MainVm?.CurrentFrame?.Size, Is.EqualTo(new Size(256, 384)));
        }
        CaptureFrame();

        Window!.PressKey(PhysicalKey.Escape);
        Assert.That(MainVm?.CurrentFrame?.Size, Is.EqualTo(new Size(512, 192)));
        CaptureFrame();
    }

    [AvaloniaTest]
    public void Settings_CanToggleBorders()
    {
        OpenWrapper();
        OpenSystemSettings();
        Assert.That(GetSettingValue(Strings.SettingsBorders), Is.EqualTo(Strings.SettingSwitchDisabled));

        ClickNext(Strings.SettingsBorders);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsBorders), Is.EqualTo(Strings.SettingSwitchEnabled));
            Assert.That(MainVm?.WrapperSettings.BordersEnabled, Is.True);
        }

        ClickPrevious(Strings.SettingsBorders);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsBorders), Is.EqualTo(Strings.SettingSwitchDisabled));
            Assert.That(MainVm?.WrapperSettings.BordersEnabled, Is.False);
        }
    }

    [AvaloniaTest]
    public void Settings_CanChangeAudioDevice()
    {
        OpenWrapper();
        OpenSystemSettings();
        if (OperatingSystem.IsMacOS())
        {
            Assert.That(Window!.GetVisualDescendants().OfType<Label>()
                .Any(l => l.IsEffectivelyVisible && Strings.SettingsAudioDevice.Equals(l.Content)), Is.False);
            return;
        }

        Assert.That(GetSettingValue(Strings.SettingsAudioDevice), Is.EqualTo("headless 1"));

        ClickNext(Strings.SettingsAudioDevice);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsAudioDevice), Is.EqualTo("headless 2"));
            Assert.That(Audio?.CurrentDevice, Is.EqualTo("headless 2"));
        }

        ClickNext(Strings.SettingsAudioDevice);
        Assert.That(Audio?.CurrentDevice, Is.EqualTo("headless 1"));

        ClickPrevious(Strings.SettingsAudioDevice);
        Assert.That(Audio?.CurrentDevice, Is.EqualTo("headless 2"));
    }

    [AvaloniaTest]
    public void Settings_CanToggleScreenReader()
    {
        OpenWrapper();
        OpenSystemSettings();
        Assert.That(LogInterpreter?.ScreenReader, Is.Null);

        ClickNext(Strings.SettingsScreenReader);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsScreenReader), Is.EqualTo(Strings.SettingSwitchOn));
            Assert.That(LogInterpreter?.ScreenReader, Is.SameAs(ScreenReader));
        }

        ClickPrevious(Strings.SettingsScreenReader);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsScreenReader), Is.EqualTo(Strings.SettingSwitchOff));
            Assert.That(LogInterpreter?.ScreenReader, Is.Null);
        }
    }

    [AvaloniaTest]
    [Platform("Linux")]
    public void Settings_CanChangeGraphicsBackend()
    {
        OpenWrapper();
        OpenSystemSettings();
        Assert.That(GetSettingValue(Strings.SettingsGraphicsBackend), Is.EqualTo(Strings.LinuxRenderingModeGlx));

        ClickNext(Strings.SettingsGraphicsBackend);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.SettingsGraphicsBackend), Is.EqualTo(Strings.LinuxRenderingModeEgl));
            Assert.That(MainVm?.WrapperSettings.LinuxRenderingMode, Is.EqualTo(LinuxRenderingMode.EGL));
        }

        ClickNext(Strings.SettingsGraphicsBackend);
        Assert.That(MainVm?.WrapperSettings.LinuxRenderingMode, Is.EqualTo(LinuxRenderingMode.GLX));
    }

    [AvaloniaTest]
    public void Settings_AreRestoredAfterReopening()
    {
        OpenWrapper();
        OpenSystemSettings();
        ClickNext(Strings.WindowStateSettingsLabel);
        ClickPrevious(Strings.SettingsScreenLayout);
        ClickNext(Strings.SettingsScreenReader);
        Window!.PressKey(PhysicalKey.Escape);
        CloseWrapper();

        OpenWrapper();
        OpenSystemSettings();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetSettingValue(Strings.WindowStateSettingsLabel), Is.EqualTo(Strings.WindowStateBorderless));
            Assert.That(GetSettingValue(Strings.SettingsScreenLayout), Is.EqualTo(Strings.ScreenLayoutRightLeft));
            Assert.That(GetSettingValue(Strings.SettingsScreenReader), Is.EqualTo(Strings.SettingSwitchOn));
            Assert.That(LogInterpreter?.ScreenReader, Is.SameAs(ScreenReader));
            Assert.That(Window?.WindowState, Is.EqualTo(WindowState.Maximized));
        }
        CaptureFrame();
    }

    [AvaloniaTest]
    public void Settings_AreSavedWhenClosingWithMenuOpen()
    {
        OpenWrapper();
        OpenSystemSettings();
        ClickPrevious(Strings.SettingsScreenLayout);
        ClickNext(Strings.SettingsScreenReader);
        CloseWrapper();

        Settings settings = Settings.Load(SettingsDir);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.CurrentScreenLayout, Is.EqualTo(ScreenLayoutSetting.RIGHT_LEFT));
            Assert.That(settings.ScreenReaderEnabled, Is.True);
        }
    }
}

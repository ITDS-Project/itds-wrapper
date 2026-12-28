using System;
using System.IO;
using Avalonia.Input;
using ITDSWrapper.Core;
using ITDSWrapper.Input;
using Libretro.NET.Bindings;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Core;

[TestFixture]
public class SettingsTests
{
    private string _settingsDir;

    [SetUp]
    public void Setup()
    {
        _settingsDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_settingsDir))
        {
            Directory.Delete(_settingsDir, true);
        }
    }

    [Test]
    public void Settings_LoadsDefaultsWhenNoFileExists()
    {
        Settings settings = Settings.Load(_settingsDir);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.BordersEnabled, Is.True);
            Assert.That(settings.ScreenReaderEnabled, Is.False);
            Assert.That(settings.VirtualButtonHaptics, Is.True);
            Assert.That(settings.VirtualButtonFullLayout, Is.False);
            Assert.That(settings.LanguageCode, Is.EqualTo("en"));
            Assert.That(settings.WindowingMode, Is.EqualTo(WindowingMode.FULL_SCREEN));
            Assert.That(settings.CurrentScreenLayout, Is.EqualTo(ScreenLayoutSetting.AUTO));
            Assert.That(settings.KeyBindings, Is.Empty);
            Assert.That(settings.ControllerBindings, Is.Empty);
        }
    }

    [Test]
    [TestCase(null)]
    [TestCase("")]
    public void Settings_LoadsDefaultsWhenPathIsEmpty(string? path)
    {
        Assert.That(Settings.Load(path).BordersEnabled, Is.True);
    }

    [Test]
    public void Settings_SaveAndLoadRoundTrips()
    {
        Settings settings = new()
        {
            BordersEnabled = false,
            ScreenReaderEnabled = true,
            VirtualButtonHaptics = false,
            VirtualButtonFullLayout = true,
            LanguageCode = "ja",
            WindowingMode = WindowingMode.WINDOWED,
            WindowLocationX = 1920,
            WindowLocationY = -200,
            CurrentScreenLayout = ScreenLayoutSetting.RIGHT_LEFT,
            DualScreenMode = DualScreenSettings.OFF,
            LinuxRenderingMode = LinuxRenderingMode.EGL,
            KeyBindings = new()
            {
                { RetroBindings.RETRO_DEVICE_ID_JOYPAD_A, PhysicalKey.J },
                { RetroBindings.RETRO_DEVICE_ID_JOYPAD_B, null },
            },
            ControllerBindings = new() { { RetroBindings.RETRO_DEVICE_ID_JOYPAD_X, ControllerButton.LeftTrigger } },
        };

        settings.Save(_settingsDir);
        Settings loaded = Settings.Load(_settingsDir);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(loaded.BordersEnabled, Is.False);
            Assert.That(loaded.ScreenReaderEnabled, Is.True);
            Assert.That(loaded.VirtualButtonHaptics, Is.False);
            Assert.That(loaded.VirtualButtonFullLayout, Is.True);
            Assert.That(loaded.LanguageCode, Is.EqualTo("ja"));
            Assert.That(loaded.WindowingMode, Is.EqualTo(WindowingMode.WINDOWED));
            Assert.That(loaded.WindowLocationX, Is.EqualTo(1920));
            Assert.That(loaded.WindowLocationY, Is.EqualTo(-200));
            Assert.That(loaded.CurrentScreenLayout, Is.EqualTo(ScreenLayoutSetting.RIGHT_LEFT));
            Assert.That(loaded.DualScreenMode, Is.EqualTo(DualScreenSettings.OFF));
            Assert.That(loaded.LinuxRenderingMode, Is.EqualTo(LinuxRenderingMode.EGL));
            Assert.That(loaded.KeyBindings, Is.EqualTo(settings.KeyBindings));
            Assert.That(loaded.ControllerBindings, Is.EqualTo(settings.ControllerBindings));
        }
    }

    [Test]
    [TestCase("en", 0)]
    [TestCase("ja", 1)]
    public void Settings_LanguageIndexMatchesLanguageCode(string languageCode, int expectedIndex)
    {
        Settings settings = new() { LanguageCode = languageCode };
        Assert.That(settings.LanguageIndex, Is.EqualTo(expectedIndex));
    }
}

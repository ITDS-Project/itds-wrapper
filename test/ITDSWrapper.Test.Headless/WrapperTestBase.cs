using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using HanumanInstitute.LibMpv;
using ITDSWrapper.Core;
using ITDSWrapper.ViewModels;
using ITDSWrapper.Views;
using Libretro.NET;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

public abstract class WrapperTestBase
{
    private static WrapperTestBase? _runningTest;

    private string _testDir;
    private int _currentFrame;

    protected HeadlessAudioBackend? Audio { get; private set; }
    protected HeadlessScreenReader? ScreenReader { get; private set; }
    protected HeadlessLogInterpreter? LogInterpreter { get; private set; }
    protected HeadlessHapticsBackend? Haptics { get; private set; }
    protected PauseDriver? PauseDriver { get; private set; }
    protected MainViewModel? MainVm { get; private set; }
    protected Window? Window { get; private set; }

    protected static string SettingsDir => RetroWrapper.GetDirectoryForPlatform("settings");

    [SetUp]
    public void SetUpWrapper()
    {
        _runningTest?.TearDownWrapper();

        _testDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _currentFrame = 0;
        RetroWrapper.BaseDirectory = _testDir;
    }

    [TearDown]
    public void TearDownWrapper()
    {
        try
        {
            CloseWrapper();
        }
        finally
        {
            RetroWrapper.BaseDirectory = string.Empty;
            if (Directory.Exists(_testDir))
            {
                Directory.Delete(_testDir, true);
            }
        }
    }

    protected void OpenWrapper(Settings? settings = null, bool startPaused = false, bool mobile = false,
        bool emptyAudioDevices = false)
    {
        if (settings is not null || !File.Exists(Path.Combine(SettingsDir, "settings.json")))
        {
            settings ??= new() { BordersEnabled = false };
            settings.Save(SettingsDir);
        }

        Audio = new();
        ScreenReader = new();
        Haptics = new();
        LogInterpreter = new();
        PauseDriver = new();
        if (startPaused)
        {
            PauseDriver.PushPauseState(true);
        }
        if (emptyAudioDevices)
        {
            Audio.DeviceNames.Clear();
        }

        App app = (App)Application.Current!;
        app.AudioBackend = Audio;
        app.ScreenReader = ScreenReader;
        app.HapticsBackend = Haptics;
        app.LogInterpreter = LogInterpreter;
        app.PauseDriver = PauseDriver;

        _runningTest = this;
        MainViewModel.IsMobile = mobile;
        MainVm = new();
        if (mobile)
        {
            MainView view = new() { DataContext = MainVm };
            Window = new() { Content = view, Width = 960, Height = 1280 };
            MainVm.Top = view;
        }
        else
        {
            Window = new MainWindow { DataContext = MainVm };
            MainVm.Top = Window;
        }
        Window.Show();
    }

    protected void CloseWrapper()
    {
        if (MainVm is null)
            return;

        LogInterpreter?.ScreenReader = ScreenReader;
        MainVm.Closing = true;
        Window?.Close();
        Assert.That(Helpers.WaitFor(() => ScreenReader?.IsDisposed ?? false), Is.True, "Emulator did not shut down");
        foreach (MpvContext mpv in MainVm.BorderMpvContexts)
        {
            mpv.Dispose();
        }

        ((App)Application.Current!).InputDrivers = null;
        MainViewModel.IsMobile = false;
        MainVm = null;
        Window = null;
        _runningTest = null;
    }

    protected bool IsShowingPicture()
    {
        return MainVm?.CurrentFrame?.Frame.Any(b => b is not (0 or 255)) ?? false;
    }

    protected void CaptureFrame()
    {
        Window!.CaptureAndSaveFrame(Path.Combine(TestContext.CurrentContext.TestDirectory, "artifacts"),
            TestContext.CurrentContext.Test.Name, ref _currentFrame);
    }

    protected bool IsLogoOnTopScreen(ScreenLayout layout)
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

    protected void AssertLayout(ScreenLayout layout)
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
}

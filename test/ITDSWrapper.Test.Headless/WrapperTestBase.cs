using System;
using System.IO;
using System.Linq;
using Avalonia;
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
    protected PauseDriver? PauseDriver { get; private set; }
    protected MainViewModel? MainVm { get; private set; }
    protected MainWindow? Window { get; private set; }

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

    protected void OpenWrapper(Settings? settings = null, bool startPaused = false)
    {
        if (settings is not null || !File.Exists(Path.Combine(SettingsDir, "settings.json")))
        {
            settings ??= new() { BordersEnabled = false };
            settings.Save(SettingsDir);
        }

        Audio = new();
        ScreenReader = new();
        LogInterpreter = new();
        PauseDriver = new();
        if (startPaused)
        {
            PauseDriver.PushPauseState(true);
        }

        App app = (App)Application.Current!;
        app.AudioBackend = Audio;
        app.ScreenReader = ScreenReader;
        app.LogInterpreter = LogInterpreter;
        app.PauseDriver = PauseDriver;

        _runningTest = this;
        MainVm = new();
        Window = new() { DataContext = MainVm };
        MainVm.Top = Window;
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
}

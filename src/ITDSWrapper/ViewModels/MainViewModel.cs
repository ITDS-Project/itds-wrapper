using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DynamicData;
using HanumanInstitute.LibMpv;
using ITDSWrapper.Assets;
using ITDSWrapper.AudioVideo;
using ITDSWrapper.Core;
using ITDSWrapper.Graphics;
using ITDSWrapper.Haptics;
using ITDSWrapper.Input;
using ITDSWrapper.Mods;
using ITDSWrapper.Playtest;
using ITDSWrapper.ViewModels.Controls;
using ITDSWrapper.Views;
using Libretro.NET;
using Libretro.NET.Bindings;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;

namespace ITDSWrapper.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public static bool IsMobile { get; set; } = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();
    public static bool CanSelectAudioDevice => !IsMobile && !OperatingSystem.IsMacOS();
    private bool _shown;

    public Control? Top { get; set; }

    private enum Setting
    {
        ScreenLayout,
    }

    [Reactive] public partial WindowState WindowState { get; set; }
    [Reactive] public partial WindowDecorations Decorations { get; set; }
    [Reactive] public partial bool ExtendClientArea { get; set; }
    [Reactive] public partial string WindowingModeDesc { get; set; } = Strings.WindowStateFullScreen;

    [Reactive] public partial bool DisplayModal { get; set; }
    [Reactive] public partial string ModalHeader { get; set; }
    [Reactive] public partial string ModalBody { get; set; }
    [Reactive] public partial Action<ModalButton> ModalOnClick { get; set; }
    [Reactive] public partial int ModalPageIndex { get; set; }

    public AvaloniaList<ModalButton> ModalButtons
    {
        get;
        set
        {
            field = value;
            this.RaisePropertyChanged(nameof(ShowBackButton));
            this.RaisePropertyChanged(nameof(ShowCancelButton));
            this.RaisePropertyChanged(nameof(ShowOkButton));
            this.RaisePropertyChanged(nameof(ShowConfirmButton));
        }
    } = [];
    public bool ShowBackButton => ModalButtons.Contains(ModalButton.Back);
    public bool ShowCancelButton => ModalButtons.Contains(ModalButton.Cancel);
    public bool ShowOkButton => ModalButtons.Contains(ModalButton.Ok);
    public bool ShowConfirmButton => ModalButtons.Contains(ModalButton.Confirm);

    private bool _ignoreFullScreenReposition;

    public int WindowingModeIdx
    {
        get => (int)WrapperSettings.WindowingMode;
        set
        {
            WrapperSettings.WindowingMode = (WindowingMode)value;
            if (value >= 0 && value < Enum.GetNames<WindowingMode>().Length)
            {
                WindowingModeDesc = new[]
                {
                    Strings.WindowStateFullScreen, Strings.WindowStateBorderless, Strings.WindowStateWindowed
                }[value];
            }

            switch (WrapperSettings.WindowingMode)
            {
                default:
                case WindowingMode.FULL_SCREEN:
                    var window = (MainWindow?)Top;
                    Screen? currentScreen = window?.Screens.ScreenFromWindow(window);
                    if (currentScreen is not null && !_ignoreFullScreenReposition)
                    {
                        // Keeps us on the right screen when we're full screening
                        window?.Position = new(currentScreen.WorkingArea.X, currentScreen.WorkingArea.Y);
                    }

                    WindowState = WindowState.FullScreen;
                    Decorations = WindowDecorations.None;
                    ExtendClientArea = true;
                    break;

                case WindowingMode.BORDERLESS:
                    WindowState = WindowState.Maximized;
                    Decorations = WindowDecorations.None;
                    ExtendClientArea = true;
                    break;

                case WindowingMode.WINDOWED:
                    WindowState = WindowState.Maximized;
                    Decorations = WindowDecorations.Full;
                    ExtendClientArea = false;
                    break;
            }
        }
    }

    public PixelPoint WindowPosition
    {
        get;
        set
        {
            if (Top is MainWindow window)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                int prevWindowingMode = WindowingModeIdx;
                WindowingModeIdx = (int)WindowingMode.BORDERLESS;
                window.Position = value;
                _ignoreFullScreenReposition = true;
                WindowingModeIdx = prevWindowingMode;
                _ignoreFullScreenReposition = false;
                WrapperSettings.WindowLocationX = value.X;
                WrapperSettings.WindowLocationY = value.Y;
            }
        }
    }

    private bool _dontUpdatePositionOnMonitorChange = false;

    public int CurrentMonitor
    {
        get;
        set
        {
            if (Top is MainWindow window && value >= 0 &&
                value < window.Screens.ScreenCount)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                if (!_dontUpdatePositionOnMonitorChange)
                {
                    PixelRect screenBounds = window.Screens.All[value].Bounds;
                    WindowPosition = new(screenBounds.X, screenBounds.Y);
                }
            }
        }
    }

    [Reactive] public partial bool TargetScreenLayoutLocked { get; set; } = false;
    [Reactive] public partial string TargetScreenLayoutDesc { get; set; } = Strings.ScreenLayoutTopBottom;

    public int TargetScreenLayoutOptionIdx
    {
        get;
        set
        {
            if (value < 0 || value >= Enum.GetNames<ScreenLayoutSetting>().Length)
                return;
            field = value;
            TargetScreenLayoutDesc = new[]
            {
                Strings.ScreenLayoutAuto, Strings.ScreenLayoutTopBottom, Strings.ScreenLayoutLeftRight, Strings.ScreenLayoutRightLeft
            }[value];
        }
    }

    public int TargetScreenLayoutIdx
    {
        get;
        set
        {
            if (value < 0 || value >= Enum.GetNames<ScreenLayout>().Length)
                return;
            field = value;
        }
    }

    [Reactive] public partial string DualScreenModeDesc { get; set; } = Strings.SettingsDualScreenAuto;

    public int DualScreenModeIdx
    {
        get;
        set
        {
            if (value < 0 || value >= Enum.GetNames<DualScreenSettings>().Length)
                return;
            field = value;
            DualScreenModeDesc = new[]
            {
                Strings.SettingsDualScreenAuto, Strings.SettingsDualScreenOn, Strings.SettingsDualScreenOff,
            }[value];
        }
    }

    [Reactive] public partial string LinuxRenderingModeDesc { get; set; } = Strings.LinuxRenderingModeGlx;

    public int LinuxRenderingModeIdx
    {
        get;
        set
        {
            if (value < 0 || value >= Enum.GetNames<LinuxRenderingMode>().Length)
                return;
            field = value;
            LinuxRenderingModeDesc = new[]
            {
                Strings.LinuxRenderingModeGlx, Strings.LinuxRenderingModeEgl,
                Strings.LinuxRenderingModeVulkan, Strings.LinuxRenderingModeSoftware,
            }[value];
        }
    }

    [Reactive] public partial string MacOsRenderingModeDesc { get; set; } = Strings.MacOsRenderingModeOpenGl;

    public int MacOsRenderingModeIdx
    {
        get;
        set
        {
            if (value < 0 || value >= Enum.GetNames<MacOsRenderingMode>().Length)
                return;
            field = value;
            MacOsRenderingModeDesc = new[]
            {
                Strings.MacOsRenderingModeMetal, Strings.MacOsRenderingModeOpenGl,
                Strings.MacOsRenderingModeSoftware,
            }[value];
        }
    }

    [Reactive] public partial string WindowsRenderingModeDesc { get; set; } = Strings.WindowsRenderingModeAngleEgl;

    public int WindowsRenderingModeIdx
    {
        get;
        set
        {
            field = value;
            if (value >= 0 && value < Enum.GetNames<WindowsRenderingMode>().Length)
            {
                WindowsRenderingModeDesc = new[]
                {
                    Strings.WindowsRenderingModeWgl, Strings.WindowsRenderingModeVulkan,
                    Strings.WindowsRenderingModeAngleEgl, Strings.WindowsRenderingModeSoftware,
                }[value];
            }
        }
    }

    [Reactive] public partial string BordersSettingDesc { get; set; }

    private readonly List<string> _audioDevices;
    [Reactive] public partial string? CurrentAudioDevice { get; set; }

    public int CurrentAudioDeviceIdx
    {
        get;
        set
        {
            if (value < 0 || value >= _audioDevices.Count)
                return;
            field = value;
            CurrentAudioDevice = _audioDevices[value];
        }
    }

    [Reactive] public partial string ScreenReaderSettingDesc { get; set; }
    [Reactive] public partial string VirtualButtonsLayoutSettingDesc { get; set; }
    [Reactive] public partial string VirtualButtonsHapticsSettingDesc { get; set; }

    private readonly Dictionary<Setting, Action> _settingsChangesBuffer = [];

    public RetroWrapper Wrapper { get; }
    [Reactive] public partial EmuImageSource? CurrentFrame { get; set; }
    private byte[]? _secondScreenBuffer = null;

    [Reactive] public partial bool SystemSettingsMenuOpen { get; set; }
    [Reactive] public partial bool ControllerSettingsMenuOpen { get; set; }
    [Reactive] public partial bool KeyBindingsSettingsMenuOpen { get; set; }
    [Reactive] public partial bool ModsMenuOpen  { get; set; }
    [Reactive] public partial bool LegalMenuOpen { get; set; }
    [Reactive] public partial bool FeedbackModalOpen { get; set; }
    [Reactive] public partial bool ShowSidebar { get; set; }

    [Reactive] public partial ControllerDiagramViewModel? ControllerDiagram { get; set; }
    public AvaloniaList<InputBinding> InputBindings { get; } = [];

    public Settings WrapperSettings { get; }
    private int _currentLangBit;
    private int _langInputsSent;

    public double EmuRenderRatio { get; private set; } = 256.0 / 384.0;

    public double EmuRenderWidth
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _pointerState?.Width = value;
        }
    } = 256;

    public double EmuRenderHeight
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            _pointerState?.Height = value;
        }
    } = 384;

    public int TopPadding
    {
        get => IsMobile ? field : 0;
        set;
    } = 45;

    public int BottomPadding
    {
        get => IsMobile ? field : 0;
        set;
    } = 10;

    public static int MenuMargins => IsMobile ? 30 : 50;

    public bool DisplayVirtualControls => IsMobile && CurrentInputDriver == 0 && DualScreenBackend?.IsActive != true;

    [Reactive] public partial double MenuScale { get; set; } = 1;

    public BorderQuality BorderQuality { get; set; } = BorderQuality.Q1440;
    [Reactive] public partial double BorderWidth { get; set; } = 3840;
    [Reactive] public partial double BorderHeight { get; set; } = 2160;
    public ObservableCollection<double> BorderOpacities { get; set; } = [1.0, 0.0];
    private readonly string[] _borders = ["BLACK_BG", string.Empty];
    private int _currentBorderIdx = 0;
    private int _nextBorderIdx = 1;
    private readonly System.Timers.Timer _borderFadeTimer = new(TimeSpan.FromMilliseconds(100));

    public MpvContext[] BorderMpvContexts { get; set; } = [new(), new()];
    private readonly List<Action> _borderQueuedActions = [];

    public bool Closing { get; set; }

    private IUpdater? _updater;

    private IBorderLocator? _borderLocator;

    private readonly PauseDriver _pauseDriver;
    private readonly LogInterpreter? _logInterpreter;

    private readonly IAudioBackend _audioBackend;
    private readonly ICameraBackend? _cameraBackend;
    private readonly IHapticsBackend? _hapticsBackend;
    public IDualScreenBackend? DualScreenBackend { get; }

    private readonly List<IInputDriver> _inputDrivers;
    public int NumInputDrivers => _inputDrivers.Count;

    public AvaloniaList<ModListEntry> ModList { get; } = [];
    public bool ModListEmpty => ModList.Count <= 0;

    public int CurrentInputDriver
    {
        get;
        set
        {
            bool changed = field != value;
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(DisplayVirtualControls));
            if (changed)
            {
                _logInterpreter!.AddRecentLog(
                    $"[WRAPPER] CONTROLLER: {_inputDrivers[CurrentInputDriver].GetControllerBrand()} ('{_inputDrivers[CurrentInputDriver].GetControllerRawName()}')");
            }
        }
    }

    private readonly PointerState? _pointerState;

    private readonly InputSwitcher _inputSwitcher;

    private readonly System.Timers.Timer _batteryTimer;

    private readonly System.Timers.Timer _menuInputTimer;
    private bool _acceptingMenuInput = true;

    public ICommand CloseMenuOverlayCommand { get; }
    public ICommand OpenSystemSettingsMenuCommand { get; }
    public ICommand OpenControllerSettingsMenuCommand { get; }
    public ICommand OpenModMenuCommand { get; }
    public ICommand OpenFeedbackCommand { get; }
    public ICommand OpenLegalMenuCommand { get; }
    public ICommand OpenKeyBindingsCommand { get; }
    public ICommand ExportSaveCommand { get; }
    public ICommand ImportSaveCommand { get; }
    public ICommand OpenDiscordUrlCommand { get; }
    public ICommand QuitToDesktopCommand { get; }

    public ICommand CloseModalCommand { get; }

    public ICommand ChangeWindowingSettingsCommand { get; }
    public ICommand ChangeCurrentMonitorCommand { get; }
    public ICommand ChangeScreenLayoutCommand { get; }
    public ICommand ChangeDualScreenModeCommand { get; }
    public ICommand ChangeRenderingModeCommand { get; }
    public ICommand ChangeBorderSettingsCommand { get; }
    public ICommand ChangeScreenReaderSettingsCommand { get; }
    public ICommand ChangeAudioDeviceSettingsCommand { get; }
    public ICommand RecordControllerBindingCommand { get; }
    public ICommand ChangeControlPadHapticsSettingsCommand { get; }
    public ICommand ChangeVirtualButtonsLayoutSettingsCommand { get; }

    public ICommand PositiveFeedbackCommand { get; }
    public ICommand NegativeFeedbackCommand { get; }
    public ICommand ProblemFeedbackCommand { get; }

    public ICommand SettingsBackCommand { get; }
    public ICommand ApplyModChangesCommand { get; }
    public ICommand OpenModsFolderCommand { get; }

    public VirtualButtonViewModel? AButton { get; set; }
    public VirtualButtonViewModel? BButton { get; set; }
    public VirtualButtonViewModel? XButton { get; set; }
    public VirtualButtonViewModel? YButton { get; set; }
    public VirtualButtonViewModel? LButton { get; set; }
    public VirtualButtonViewModel? RButton { get; set; }
    public VirtualDPadViewModel Dpad { get; set; } = new(150, 150);

    public VirtualButtonViewModel? StartButton { get; set; }
    public VirtualButtonViewModel? SelectButton { get; set; }
    public VirtualButtonViewModel? MenuButton { get; set; }

    private bool _menuBButtonDisabled = false;
    private readonly System.Timers.Timer _menuBButtonTimer = new(TimeSpan.FromSeconds(5));

    [Reactive] public partial bool DisplayMenuOverlay { get; set; }
    [Reactive] public partial IEffect? ScreenEffect { get; set; }
    [Reactive] public partial bool IsFullLayout { get; set; }

    public MainViewModel()
    {
        WrapperSettings = Settings.Load(RetroWrapper.GetDirectoryForPlatform("settings"));
        TargetScreenLayoutOptionIdx = IsMobile ? (int)ScreenLayoutSetting.TOP_BOTTOM : (int)WrapperSettings.CurrentScreenLayout;
        TargetScreenLayoutIdx = TargetScreenLayoutOptionIdx - 1;
        LinuxRenderingModeIdx = (int)WrapperSettings.LinuxRenderingMode;
        MacOsRenderingModeIdx = (int)WrapperSettings.MacOsRenderingMode;
        WindowsRenderingModeIdx = (int)WrapperSettings.WindowsRenderingMode;
        BordersSettingDesc = WrapperSettings.BordersEnabled
            ? Strings.SettingSwitchEnabled
            : Strings.SettingSwitchDisabled;
        ScreenReaderSettingDesc =
            WrapperSettings.ScreenReaderEnabled ? Strings.SettingSwitchOn : Strings.SettingSwitchOff;
        VirtualButtonsHapticsSettingDesc = WrapperSettings.VirtualButtonHaptics
            ? Strings.SettingSwitchOn
            : Strings.SettingSwitchOff;
        IsFullLayout = WrapperSettings.VirtualButtonFullLayout;
        VirtualButtonsLayoutSettingDesc = IsFullLayout
            ? Strings.SettingsVirtualButtonLayoutFull
            : Strings.SettingsVirtualButtonLayoutRecommended;
        Wrapper = new();
        _borderLocator = ((App)Application.Current!).BorderLocator ?? new DefaultBorderLocator();
        _borderFadeTimer.Elapsed += (_, _) => FadeBorder();
        _borderFadeTimer.Stop();
        _logInterpreter = ((App)Application.Current).LogInterpreter ?? new();
        _logInterpreter.SetNextBorder = border =>
        {
            _borders[_nextBorderIdx] = border;
            SetNextBorder();
        };
        if (WrapperSettings.ScreenReaderEnabled)
        {
            StartScreenReader();
        }

        _logInterpreter.CurrentAutoScreenLayout = WrapperSettings.CurrentScreenLayout == ScreenLayoutSetting.AUTO
            ? ScreenLayout.TOP_BOTTOM
            : (ScreenLayout)(WrapperSettings.CurrentScreenLayout - 1);

        Wrapper.OnReceiveLog = HandleLog;
        LoadGame();

        if (WrapperSettings.BordersEnabled)
        {
            StartBorder();
        }

        if (((App)Application.Current).AudioBackend is not null)
        {
            _audioBackend = ((App)Application.Current).AudioBackend!;
            _audioBackend.Initialize(Wrapper.SampleRate);
        }
        else
        {
            _audioBackend = new SilkNetOpenALBackend(Wrapper.SampleRate, 32);
        }

        _audioDevices = _audioBackend.GetDeviceNames();
        CurrentAudioDeviceIdx = 0;

        if (((App)Application.Current).CameraBackend is not null)
        {
            _cameraBackend = ((App)Application.Current).CameraBackend!;
            Wrapper.OnCameraStart = () => _cameraBackend.Start(TopLevel.GetTopLevel(Top));
            Wrapper.OnCameraStop = _cameraBackend.Stop;
            Wrapper.SendCameraFrame = _cameraBackend.GetFrame;
        }

        if (((App)Application.Current).HapticsBackend is not null)
        {
            _hapticsBackend = ((App)Application.Current).HapticsBackend!;
            _hapticsBackend.Initialize();
        }

        if (((App)Application.Current).DualScreenBackend is not null)
        {
            DualScreenBackend = ((App)Application.Current).DualScreenBackend;
            DualScreenBackend!.ActiveChanged += () =>
            {
                CurrentFrame = null;
                this.RaisePropertyChanged(nameof(DisplayVirtualControls));
                if (DualScreenBackend.IsActive)
                {
                    EmuRenderRatio = 256.0 / 192.0;
                    EmuRenderHeight = 192.0;
                    ChangeScreenLayout(ScreenLayout.TOP_BOTTOM);
                    TargetScreenLayoutLocked = true;
                }
                else
                {
                    EmuRenderRatio = 256.0 / 384.0;
                    EmuRenderHeight = 384.0;
                    ChangeScreenLayout(ScreenLayout.TOP_BOTTOM);
                    TargetScreenLayoutLocked = false;
                }
            };
            DualScreenBackend.OnPress += (x, y) =>
            {
                _pointerState?.Press(x ?? 0, y ?? 0, ScreenLayout.TOP_BOTTOM, true);
            };
            DualScreenBackend.OnRelease += () => { _pointerState?.Release(); };
        }

        _pauseDriver = ((App)Application.Current).PauseDriver ?? new();
        _pauseDriver.AudioBackend = _audioBackend;

        _inputDrivers = ((App)Application.Current).InputDrivers ?? [];
        _inputDrivers.Insert(0, new DefaultInputDriver(IsMobile, ToggleMenuOverlay));
        for (int i = 1; i < _inputDrivers.Count; i++)
        {
            _inputDrivers[i].SetSpecialAction(RetroBindings.RETRO_DEVICE_ID_JOYPAD_SELECT, ToggleMenuOverlay);
        }

        _pointerState = new(EmuRenderWidth, EmuRenderHeight);
        if (IsMobile)
        {
            AssignVirtualBindings();
        }

        _inputSwitcher = ((App)Application.Current).InputSwitcher ?? new();
        _inputSwitcher.Wrapper = Wrapper;

        IBatteryMonitor? batteryMonitor = ((App)Application.Current).BatteryMonitor;
        Wrapper.BatteryLevel = batteryMonitor?.GetBatteryLevel() ?? 100;
        _batteryTimer = new(TimeSpan.FromMinutes(1)) { AutoReset = true };
        _batteryTimer.Elapsed += (_, _) => Wrapper.BatteryLevel = batteryMonitor?.GetBatteryLevel() ?? 100;
        _batteryTimer.Start();

        _menuInputTimer = new(TimeSpan.FromMilliseconds(300)) { AutoReset = false };
        _menuInputTimer.Elapsed += (_, _) => _acceptingMenuInput = true;

        _menuBButtonTimer.Elapsed += (_, _) =>
        {
            _menuBButtonTimer.Stop();
            _menuBButtonDisabled = false;
        };
        foreach (IInputDriver inputDriver in _inputDrivers)
        {
            if (inputDriver is DefaultInputDriver)
                inputDriver.RestoreInputs(WrapperSettings);
            inputDriver.ControllerChanged += () => inputDriver.RestoreInputs(WrapperSettings);
        }

        CloseMenuOverlayCommand = ReactiveCommand.Create(ToggleMenuOverlay);
        OpenSystemSettingsMenuCommand = ReactiveCommand.Create(OpenSystemSettings);
        OpenControllerSettingsMenuCommand = ReactiveCommand.Create(OpenControllerSettings);
        OpenModMenuCommand = ReactiveCommand.Create(OpenModMenu);
        OpenFeedbackCommand = ReactiveCommand.Create(OpenFeedback);
        OpenLegalMenuCommand = ReactiveCommand.Create(OpenLegal);
        OpenKeyBindingsCommand = ReactiveCommand.Create(OpenKeyBindingsSettings);
        ExportSaveCommand = ReactiveCommand.CreateFromTask(ExportSave);
        ImportSaveCommand = ReactiveCommand.CreateFromTask(ImportSave);
        OpenDiscordUrlCommand = ReactiveCommand.Create(() => OpenUrl("https://discord.com"));
        QuitToDesktopCommand = ReactiveCommand.Create(CloseApplication);

        CloseModalCommand = ReactiveCommand.Create<string>(CloseModal);

        ChangeWindowingSettingsCommand = ReactiveCommand.Create<bool>(ChangeWindowingSettings);
        ChangeCurrentMonitorCommand = ReactiveCommand.Create<bool>(ChangeCurrentMonitor);
        ChangeScreenLayoutCommand = ReactiveCommand.Create<bool>(ChangeScreenLayout);
        ChangeDualScreenModeCommand = ReactiveCommand.Create<bool>(ChangeDualScreenMode);
        ChangeRenderingModeCommand = ReactiveCommand.Create<bool>(ChangeRenderingMode);
        ChangeBorderSettingsCommand = ReactiveCommand.Create(ToggleBorderSettings);
        ChangeScreenReaderSettingsCommand = ReactiveCommand.Create(ToggleScreenReader);
        ChangeAudioDeviceSettingsCommand = ReactiveCommand.Create<bool>(ChangeAudioDevice);
        RecordControllerBindingCommand = ReactiveCommand.CreateFromTask<Button>(RecordControllerBinding);
        ChangeVirtualButtonsLayoutSettingsCommand = ReactiveCommand.Create(ToggleVirtualButtonsLayout);
        ChangeControlPadHapticsSettingsCommand = ReactiveCommand.Create(ToggleControlPadHaptics);

        PositiveFeedbackCommand =
            ReactiveCommand.Create<TextBox>(comment => GiveFeedback(FeedbackSentiment.Positive, comment));
        NegativeFeedbackCommand =
            ReactiveCommand.Create<TextBox>(comment => GiveFeedback(FeedbackSentiment.Negative, comment));
        ProblemFeedbackCommand =
            ReactiveCommand.Create<TextBox>(comment => GiveFeedback(FeedbackSentiment.Problem, comment));

        SettingsBackCommand = ReactiveCommand.Create(CloseSubMenu);
        ApplyModChangesCommand = ReactiveCommand.Create(ApplyModChanges);
        OpenModsFolderCommand = ReactiveCommand.CreateFromTask(OpenModsFolder);

        Wrapper.OnFrame = DisplayFrame;
        Wrapper.OnSample = PlaySample;
        _inputSwitcher.SetDefaultInputDelegate(HandleInput);
        _inputSwitcher.SetInputDelegate(new("startup", HandleStartupInput));
        Wrapper.OnRumble = DoRumble;
        ThreadPool.QueueUserWorkItem(_ => Run());
    }

    private void LoadGame()
    {
        Wrapper.LoadCore();
        using Stream ndsStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ITDSWrapper.itds.nds")!;
        _logInterpreter?.AchievementManager?.ModsApplied = WrapperSettings.AppliedMods.Count > 0;
        byte[] data = ModHandler.ApplyMods(ndsStream, WrapperSettings.AppliedMods);
        Wrapper.LoadGame(data);
    }

    private void RestartGame()
    {
        _inputSwitcher.SetDefaultInputDelegate(HandleInput);
        _inputSwitcher.SetInputDelegate(new("startup", HandleStartupInput));
        LoadGame();
        SendLayoutChangeToCore(TargetScreenLayoutIdx);
    }

    public void SetupWindowing()
    {
        WindowPosition = new(WrapperSettings.WindowLocationX, WrapperSettings.WindowLocationY);
        WindowingModeIdx = (int)WrapperSettings.WindowingMode;
        if (Top is MainWindow window)
        {
            _dontUpdatePositionOnMonitorChange = true;
            CurrentMonitor = window.Screens.All.IndexOf(window.Screens.ScreenFromPoint(WindowPosition));
            _dontUpdatePositionOnMonitorChange = false;
            _logInterpreter?.Window = window;
        }
    }

    public void PanScanBorders()
    {
        foreach (MpvContext mpv in BorderMpvContexts)
        {
            mpv.PanScan.Set(1.0);
        }
    }

    public void MarkShown()
    {
        _shown = true;
        _borderQueuedActions.ForEach(a => a.Invoke());
        _borderQueuedActions.Clear();
    }

    private void CloseApplication()
    {
        ShowModal(Strings.SettingsQuitToDesktop, Strings.ConfirmQuitToDesktop, [ModalButton.Cancel, ModalButton.Confirm],
            (btn) =>
            {
                if (btn != ModalButton.Confirm)
                    return;

                _updater?.Die();
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopApp)
                {
                    desktopApp.Shutdown();
                }
            });
    }

    private void OpenSystemSettings()
    {
        SystemSettingsMenuOpen = true;
        LegalMenuOpen = ControllerSettingsMenuOpen = KeyBindingsSettingsMenuOpen = ModsMenuOpen = false;
        ShowSidebar = !IsMobile;
    }

    private void OpenModMenu()
    {
        ModList.Clear();
        ModsMenuOpen = true;
        LegalMenuOpen = ControllerSettingsMenuOpen = KeyBindingsSettingsMenuOpen = SystemSettingsMenuOpen = false;
        ShowSidebar = !IsMobile;

        List<ModListEntry> entries =
        [
            .. ModHandler.GetAvailableMods()
                .Select(manifest => new ModListEntry
                {
                    ModManifest = manifest.Value,
                    Enabled = WrapperSettings.AppliedMods.Contains(manifest.Key),
                    ModFile = manifest.Key,
                })
        ];
        entries = [.. entries.OrderByDescending(e => e.IsCompatible).ThenBy(e => e.NameString, StringComparer.Ordinal)];
        ModList.AddRange(entries);
        this.RaisePropertyChanged(nameof(ModListEmpty));
    }

    private void OpenKeyBindingsSettings()
    {
        InputBindings.Clear();
        Dictionary<uint, PhysicalKey?> keyBindings = [];
        Dictionary<uint, ControllerButton?> controllerBindings = [];
        ControllerBrand? controllerBrand = null;

        foreach (IInputDriver driver in _inputDrivers)
        {
            foreach (var keyBind in driver.GetKeyBindings())
            {
                keyBindings.Add(keyBind.Key, keyBind.Value);
            }

            foreach (var controllerBind in driver.GetControllerBindings())
            {
                controllerBindings.Add(controllerBind.Key, controllerBind.Value);
            }

            controllerBrand ??= driver.GetControllerBrand() != ControllerBrand.NONE
                ? driver.GetControllerBrand()
                : controllerBrand;
        }

        foreach (uint inputKey in _inputDrivers[CurrentInputDriver].GetInputKeys())
        {
            InputBindings.Add(new()
            {
                Action = inputKey,
                Controller = controllerBrand ?? ControllerBrand.NONE,
                ControllerButton = controllerBindings.TryGetValue(inputKey, out ControllerButton? cb) ? cb : null,
                KeyboardKey = keyBindings.TryGetValue(inputKey, out PhysicalKey? kb) ? kb : null,
            });
        }

        KeyBindingsSettingsMenuOpen = true;
        LegalMenuOpen = SystemSettingsMenuOpen = ControllerSettingsMenuOpen = ModsMenuOpen = false;
        ShowSidebar = !IsMobile;
    }

    private void OpenControllerSettings()
    {
        ControllerSettingsMenuOpen = true;
        LegalMenuOpen = SystemSettingsMenuOpen = KeyBindingsSettingsMenuOpen = ModsMenuOpen = false;
        ShowSidebar = !IsMobile;
        IInputDriver controllerDriver = _inputDrivers.Find(i => i.GetControllerBrand() != ControllerBrand.NONE)
                                        ?? _inputDrivers.Find(i => i is not DefaultInputDriver)
                                        ?? _inputDrivers[CurrentInputDriver];
        ControllerDiagram = new(controllerDriver, _logInterpreter!);
    }

    private void OpenFeedback()
    {
        FeedbackModalOpen = true;
        SystemSettingsMenuOpen = ControllerSettingsMenuOpen = KeyBindingsSettingsMenuOpen = LegalMenuOpen = ModsMenuOpen = false;
        ShowSidebar = false;
    }

    private async Task ExportSave()
    {
        byte[]? saveFile = SaveFileManager.GetSaveFile();
        if (saveFile is null)
            return;

        IStorageFile? file = await TopLevel.GetTopLevel(Top)!.StorageProvider.SaveFilePickerAsync(new()
        {
            Title = Strings.SettingsExportSave,
            FileTypeChoices = [new(Strings.ITDSSaveFile) { Patterns = ["*.sav"] }],
        });
        if (file is not null)
        {
            await using Stream stream = await file.OpenWriteAsync();
            stream.Write(saveFile);
        }
    }

    private async Task ImportSave()
    {
        IStorageFile? file = (await TopLevel.GetTopLevel(Top)!.StorageProvider.OpenFilePickerAsync(new()
        {
            Title = Strings.SettingsImportSave,
            AllowMultiple = false,
            FileTypeFilter = [new(Strings.ITDSSaveFile) { Patterns = ["*.sav"] }],
        })).FirstOrDefault();

        if (file is not null)
        {
            ShowModal(Strings.SettingsImportSave, Strings.ImportSaveReloadGameConfirm, [ModalButton.Cancel, ModalButton.Confirm],
                async void (btn) =>
                {
                    if (btn != ModalButton.Confirm) return;

                    await using Stream stream = await file.OpenReadAsync();
                    byte[] saveFile = new byte[stream.Length];
                    await stream.ReadExactlyAsync(saveFile);
                    Wrapper.Unload();
                    await SaveFileManager.SetSaveFile(saveFile);
                    RestartGame();
                });
        }
    }

    private void OpenLegal()
    {
        LegalMenuOpen = true;
        SystemSettingsMenuOpen = ControllerSettingsMenuOpen = KeyBindingsSettingsMenuOpen = ModsMenuOpen = false;
        ShowSidebar = !IsMobile;
    }

    private void CloseSubMenu()
    {
        SystemSettingsMenuOpen = ControllerSettingsMenuOpen = KeyBindingsSettingsMenuOpen = ModsMenuOpen =
            LegalMenuOpen = FeedbackModalOpen = false;
        ShowSidebar = true;
    }

    public void SaveWrapperSettings()
    {
        WrapperSettings.CurrentScreenLayout = (ScreenLayoutSetting)TargetScreenLayoutOptionIdx;
        WrapperSettings.Save(RetroWrapper.GetDirectoryForPlatform("settings"));
    }

    private void ApplyModChanges()
    {
        ShowModal(Strings.ApplyChanges, Strings.ConfirmReloadMods, [ModalButton.Cancel, ModalButton.Confirm],
            (button) =>
            {
                if (button != ModalButton.Confirm)
                    return;

                WrapperSettings.AppliedMods = [.. ModList.Where(m => m.Enabled).Select(m => m.ModFile)];
                WrapperSettings.Save(RetroWrapper.GetDirectoryForPlatform("settings"));
                Wrapper.Unload();
                RestartGame();
                ToggleMenuOverlay();
            });
    }

    private static async Task OpenModsFolder()
    {
        string? modsDir = ModHandler.GetModsDir();
        if (modsDir is null) return;
        Directory.CreateDirectory(modsDir);

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
        {
            await window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(modsDir));
        }
    }

    public enum ModalButton
    {
        Back,
        Cancel,
        Ok,
        Confirm,
    }

    public void ShowModal(string header, string body, AvaloniaList<ModalButton> buttons, Action<ModalButton> onClick)
    {
        DisplayModal = true;
        ModalHeader = header;
        ModalBody = body;
        ModalButtons = buttons;
        ModalOnClick = onClick;
        ModalPageIndex = 0;
    }

    private void CloseModal(string button)
    {
        DisplayModal = false;
        ModalHeader = string.Empty;
        ModalBody = string.Empty;
        ModalButtons = [];

        ModalOnClick.Invoke(Enum.Parse<ModalButton>(button));
    }

    private void ToggleMenuOverlay()
    {
        if (DisplayModal)
        {
            return;
        }

        DisplayMenuOverlay = !DisplayMenuOverlay;
        _pauseDriver.PushPauseState(DisplayMenuOverlay);
        SystemSettingsMenuOpen = ControllerSettingsMenuOpen = KeyBindingsSettingsMenuOpen = ModsMenuOpen =
            LegalMenuOpen = FeedbackModalOpen = false;
        ShowSidebar = true;

        ToggleBlurEffect(DisplayMenuOverlay);

        if (!DisplayMenuOverlay)
        {
            foreach (Setting setting in _settingsChangesBuffer.Keys)
            {
                _settingsChangesBuffer[setting].Invoke();
            }

            _settingsChangesBuffer.Clear();
            WrapperSettings.Save(RetroWrapper.GetDirectoryForPlatform("settings"));
        }
    }

    private void ToggleBlurEffect(bool enabled)
    {
        // Update blur effect (fade in/out)
        ScreenEffect ??= new BlurEffect { Radius = enabled ? 0 : 50 };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(240.0 / 60) };
        timer.Tick += (s, e) =>
        {
            if (ScreenEffect is not BlurEffect blur || (enabled && blur.Radius >= 50) ||
                (!enabled && blur.Radius <= 0))
            {
                timer.Stop();
                if (!enabled)
                {
                    ScreenEffect = null;
                }

                return;
            }

            blur.Radius += enabled ? 2 : -2;
        };
        timer.Start();
    }

    private void OpenUrl(string url)
    {
        TopLevel.GetTopLevel(Top)?.Launcher.LaunchUriAsync(new(url));
    }

    private void ChangeWindowingSettings(bool forward)
    {
        if (!forward && WindowingModeIdx == 0)
        {
            WindowingModeIdx = 2;
        }
        else
        {
            WindowingModeIdx = (WindowingModeIdx + (forward ? 1 : -1)) % 3;
        }
    }

    private void ChangeCurrentMonitor(bool forward)
    {
        if (Top is MainWindow window)
        {
            if (!forward && CurrentMonitor == 0)
            {
                CurrentMonitor = window.Screens.ScreenCount - 1;
            }
            else
            {
                CurrentMonitor = (CurrentMonitor + (forward ? 1 : -1)) % window.Screens.ScreenCount;
            }
        }
    }

    private void ChangeScreenLayout(bool forward)
    {
        if (!forward && TargetScreenLayoutOptionIdx == 0)
        {
            TargetScreenLayoutOptionIdx = Enum.GetValues<ScreenLayoutSetting>().Length - 1;
        }
        else
        {
            TargetScreenLayoutOptionIdx =
                (TargetScreenLayoutOptionIdx + (forward ? 1 : -1)) % Enum.GetValues<ScreenLayoutSetting>().Length;
        }

        TargetScreenLayoutIdx = TargetScreenLayoutOptionIdx == 0
            ? (int)(_logInterpreter?.RecommendedScreenLayout ?? 0)
            : TargetScreenLayoutOptionIdx - 1;
        if (TargetScreenLayoutIdx == (WrapperSettings.CurrentScreenLayout == ScreenLayoutSetting.AUTO
                ? (int)(_logInterpreter?.CurrentAutoScreenLayout ?? 0)
                : (int)WrapperSettings.CurrentScreenLayout - 1))
        {
            _settingsChangesBuffer[Setting.ScreenLayout] = () =>
            {
                WrapperSettings.CurrentScreenLayout = (ScreenLayoutSetting)TargetScreenLayoutOptionIdx;
                if (TargetScreenLayoutOptionIdx == (int)ScreenLayoutSetting.AUTO)
                    _logInterpreter?.CurrentAutoScreenLayout = (ScreenLayout)TargetScreenLayoutIdx;
            };
        }
        else
        {
            _settingsChangesBuffer[Setting.ScreenLayout] = () =>
            {
                int numPresses = TargetScreenLayoutIdx - (WrapperSettings.CurrentScreenLayout == ScreenLayoutSetting.AUTO
                    ? (int)(_logInterpreter?.CurrentAutoScreenLayout ?? 0) : (int)WrapperSettings.CurrentScreenLayout - 1);
                numPresses = numPresses < 0 ? Enum.GetValues<ScreenLayout>().Length + numPresses : numPresses;

                ChangeEmulatedScreenLayout();
                SendLayoutChangeToCore(numPresses);
                if (TargetScreenLayoutOptionIdx == (int)ScreenLayoutSetting.AUTO)
                    _logInterpreter?.CurrentAutoScreenLayout = (ScreenLayout)TargetScreenLayoutIdx;
            };
        }
    }

    public void ChangeScreenLayout(ScreenLayout targetLayout, bool doNow = false)
    {
        TargetScreenLayoutIdx = (int)targetLayout;

        if ((int)targetLayout == (WrapperSettings.CurrentScreenLayout == ScreenLayoutSetting.AUTO
                ? (int)(_logInterpreter?.CurrentAutoScreenLayout ?? 0)
                : (int)WrapperSettings.CurrentScreenLayout - 1))
        {
            _settingsChangesBuffer[Setting.ScreenLayout] = () =>
            {
                WrapperSettings.CurrentScreenLayout = (ScreenLayoutSetting)TargetScreenLayoutOptionIdx;
                if (TargetScreenLayoutOptionIdx == (int)ScreenLayoutSetting.AUTO)
                    _logInterpreter?.CurrentAutoScreenLayout = (ScreenLayout)TargetScreenLayoutIdx;
            };
        }
        else
        {
            _settingsChangesBuffer[Setting.ScreenLayout] = () =>
            {
                int numPresses = TargetScreenLayoutIdx - (WrapperSettings.CurrentScreenLayout == ScreenLayoutSetting.AUTO
                                     ? (int)(_logInterpreter?.CurrentAutoScreenLayout ?? 0) : (int)WrapperSettings.CurrentScreenLayout - 1);
                numPresses = numPresses < 0 ? Enum.GetValues<ScreenLayout>().Length + numPresses : numPresses;

                ChangeEmulatedScreenLayout();
                SendLayoutChangeToCore(numPresses);
                if (TargetScreenLayoutOptionIdx == (int)ScreenLayoutSetting.AUTO)
                    _logInterpreter?.CurrentAutoScreenLayout = (ScreenLayout)TargetScreenLayoutIdx;
            };
        }

        if (doNow)
        {
            foreach (Setting setting in _settingsChangesBuffer.Keys)
            {
                _settingsChangesBuffer[setting].Invoke();
            }

            _settingsChangesBuffer.Clear();
        }
    }

    private void ChangeDualScreenMode(bool forward)
    {
        if (!forward && DualScreenModeIdx == 0)
        {
            DualScreenModeIdx = Enum.GetValues<DualScreenSettings>().Length - 1;
        }
        else
        {
            DualScreenModeIdx = (DualScreenModeIdx + (forward ? 1 : -1)) % Enum.GetValues<DualScreenSettings>().Length;
        }

        WrapperSettings.DualScreenMode = (DualScreenSettings)DualScreenModeIdx;
    }

    private void ChangeRenderingMode(bool forward)
    {
        if (OperatingSystem.IsLinux())
        {
            if (!forward && LinuxRenderingModeIdx == 0)
            {
                LinuxRenderingModeIdx = Enum.GetValues<LinuxRenderingMode>().Length - 1;
            }
            else
            {
                LinuxRenderingModeIdx = (LinuxRenderingModeIdx +
                                         (forward ? 1 : -1)) % Enum.GetValues<LinuxRenderingMode>().Length;
            }

            WrapperSettings.LinuxRenderingMode = (LinuxRenderingMode)LinuxRenderingModeIdx;
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (!forward && MacOsRenderingModeIdx == 0)
            {
                MacOsRenderingModeIdx = Enum.GetValues<MacOsRenderingMode>().Length - 1;
            }
            else
            {
                MacOsRenderingModeIdx = (MacOsRenderingModeIdx +
                                         (forward ? 1 : -1)) % Enum.GetValues<MacOsRenderingMode>().Length;
            }

            WrapperSettings.MacOsRenderingMode = (MacOsRenderingMode)MacOsRenderingModeIdx;
        }
        else if (OperatingSystem.IsWindows())
        {
            if (!forward && WindowsRenderingModeIdx == 0)
            {
                WindowsRenderingModeIdx = Enum.GetValues<WindowsRenderingMode>().Length - 1;
            }
            else
            {
                WindowsRenderingModeIdx = (WindowsRenderingModeIdx +
                                           (forward ? 1 : -1)) % Enum.GetValues<WindowsRenderingMode>().Length;
            }

            WrapperSettings.WindowsRenderingMode = (WindowsRenderingMode)WindowsRenderingModeIdx;
        }
    }

    private void ToggleBorderSettings()
    {
        if (WrapperSettings.BordersEnabled)
        {
            WrapperSettings.BordersEnabled = false;
            BordersSettingDesc = Strings.SettingSwitchDisabled;
            StopBorder();
        }
        else
        {
            WrapperSettings.BordersEnabled = true;
            BordersSettingDesc = Strings.SettingSwitchEnabled;
            StartBorder();
        }
    }

    private void ToggleScreenReader()
    {
        if (WrapperSettings.ScreenReaderEnabled)
        {
            StopScreenReader();
            ScreenReaderSettingDesc = Strings.SettingSwitchOff;
        }
        else
        {
            StartScreenReader();
            ScreenReaderSettingDesc = Strings.SettingSwitchOn;
        }

        WrapperSettings.ScreenReaderEnabled = !WrapperSettings.ScreenReaderEnabled;
    }

    private void ChangeAudioDevice(bool forward)
    {
        if (forward)
        {
            CurrentAudioDeviceIdx = (CurrentAudioDeviceIdx + 1) % _audioDevices.Count;
        }
        else
        {
            if (CurrentAudioDeviceIdx == 0)
                CurrentAudioDeviceIdx = _audioDevices.Count - 1;
            else
                CurrentAudioDeviceIdx--;
        }

        _audioBackend.SelectDevice(CurrentAudioDevice!);
    }

    private async Task RecordControllerBinding(Button button)
    {
        if (_inputDrivers.Any(d => d.IsRecordingInput))
            return;

        InputBinding binding = (InputBinding)button.DataContext!;
        _menuBButtonDisabled = true;
        _menuBButtonTimer.Start();
        IBrush? oldBg = button.Background;
        IBrush? oldFg = button.Foreground;
        Dispatcher.UIThread.Invoke(() =>
        {
            button.Background = Brushes.AliceBlue;
            button.Foreground = Brushes.Black;
        });

        object? newBinding = null;
        if (button.Tag?.Equals("Keyboard") == true)
        {
            if (_inputDrivers.FirstOrDefault(d => d is DefaultInputDriver) is DefaultInputDriver driver)
            {
                TopLevel.GetTopLevel(Top)!.AddHandler(InputElement.KeyDownEvent, driver.KeyPressed, RoutingStrategies.Tunnel);
                newBinding = await driver.RecordInput(binding);
                TopLevel.GetTopLevel(Top)!.RemoveHandler(InputElement.KeyDownEvent, driver.KeyPressed);
            }
        }
        else
        {
            if (_inputDrivers.FirstOrDefault(d => d is not DefaultInputDriver) is { } driver)
            {
                newBinding = await driver.RecordInput(binding);
            }
        }

        _menuBButtonTimer.Stop();
        _menuBButtonDisabled = false;

        if (newBinding is PhysicalKey newKey)
        {
            binding.KeyboardKey = newKey;
        }
        else if (newBinding is ControllerButton newButton)
        {
            binding.ControllerButton = newButton;
        }

        Dispatcher.UIThread.Invoke(() =>
        {
            button.Background = oldBg;
            button.Foreground = oldFg;
        });

        if (_inputDrivers.FirstOrDefault(d => d is DefaultInputDriver) is DefaultInputDriver defaultDriver)
        {
            WrapperSettings.KeyBindings = defaultDriver.GetKeyBindings();
        }

        if (_inputDrivers.FirstOrDefault(d => d is not DefaultInputDriver) is { } controllerDriver)
        {
            WrapperSettings.ControllerBindings = controllerDriver.GetControllerBindings();
        }
    }

    private void ToggleVirtualButtonsLayout()
    {
        WrapperSettings.VirtualButtonFullLayout = !WrapperSettings.VirtualButtonFullLayout;
        VirtualButtonsLayoutSettingDesc = WrapperSettings.VirtualButtonFullLayout
            ? Strings.SettingsVirtualButtonLayoutFull
            : Strings.SettingsVirtualButtonLayoutRecommended;
        IsFullLayout = WrapperSettings.VirtualButtonFullLayout;
    }

    private void ToggleControlPadHaptics()
    {
        VirtualButtonsHapticsSettingDesc = WrapperSettings.VirtualButtonHaptics
            ? Strings.SettingSwitchOff
            : Strings.SettingSwitchOn;
        WrapperSettings.VirtualButtonHaptics = !WrapperSettings.VirtualButtonHaptics;
    }

    public void ChangeEmulatedScreenLayout()
    {
        if (TargetScreenLayoutOptionIdx == (int)ScreenLayoutSetting.AUTO)
        {
            TargetScreenLayoutIdx = (int)(_logInterpreter?.RecommendedScreenLayout ?? 0);
        }
        WrapperSettings.CurrentScreenLayout = (ScreenLayoutSetting)TargetScreenLayoutOptionIdx;
        switch ((ScreenLayout)TargetScreenLayoutIdx)
        {
            default:
            case ScreenLayout.TOP_BOTTOM:
                CurrentFrame = new(CurrentFrame?.Frame ?? new byte[256 * 384 * 4], 256, 384);
                EmuRenderRatio = 256.0 / 384.0;
                break;

            case ScreenLayout.LEFT_RIGHT:
            case ScreenLayout.RIGHT_LEFT:
                CurrentFrame = new(CurrentFrame?.Frame ?? new byte[512 * 192 * 4], 512, 192);
                EmuRenderRatio = 512.0 / 192.0;
                break;
        }

        ResizeEmuScreen(Top?.Bounds.Width ?? 0, Top?.Bounds.Height ?? 0);
    }

    public void SendLayoutChangeToCore(int numPresses)
    {
        int currentPress = 0;
        bool pressed = false;
        _inputSwitcher.SetInputDelegate(new(nameof(ChangeScreenLayout), (_, _, _, id) =>
        {
            if (currentPress == numPresses)
            {
                _inputSwitcher.ResetInputDelegate();
                return 0;
            }

            switch (id)
            {
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_R3:
                {
                    if (!pressed)
                    {
                        pressed = true;
                        return 1;
                    }
                    else
                    {
                        pressed = false;
                        currentPress++;
                    }

                    break;
                }
            }

            return 0;
        }));
    }

    public void ResizeEmuScreen(double width, double height)
    {
        EmuRenderWidth = Math.Min(width, height * EmuRenderRatio);
        EmuRenderHeight = Math.Min(height, 1 / (EmuRenderRatio / width));
    }

    public void HandleKey<T>(T input, bool pressed)
    {
        for (int i = 0; i < _inputDrivers.Count; i++)
        {
            if (_inputDrivers[i] is DefaultInputDriver)
            {
                CurrentInputDriver = i;
                break;
            }
        }

        if (_inputDrivers[CurrentInputDriver] is not DefaultInputDriver)
        {
            return;
        }

        if (ControllerDiagram is not null &&
            _inputDrivers[CurrentInputDriver].GetControllerBrand() != ControllerBrand.NONE)
        {
            ControllerDiagram.InputDriver = _inputDrivers[CurrentInputDriver];
        }

        if (pressed)
        {
            _inputDrivers[CurrentInputDriver].Push(input);
        }
        else
        {
            _inputDrivers[CurrentInputDriver].Release(input);
        }
    }

    public void HandlePointer(Visual relativeTo,
        PointerPressedEventArgs? pressedArgs = null,
        PointerReleasedEventArgs? releasedArgs = null,
        PointerEventArgs? movedArgs = null)
    {
        if (pressedArgs is not null)
        {
            Point pos = pressedArgs.GetCurrentPoint(relativeTo).Position;
            _pointerState?.Press(pos.X, pos.Y, (ScreenLayout)TargetScreenLayoutIdx);
        }
        else if (releasedArgs is not null)
        {
            _pointerState?.Release();
        }
        else if (movedArgs is not null && (_pointerState?.Pressed ?? false))
        {
            Point pos = movedArgs.GetCurrentPoint(relativeTo).Position;
            _pointerState.Press(pos.X, pos.Y, (ScreenLayout)TargetScreenLayoutIdx);
        }
    }

    private void Run()
    {
        TimeSpan interval = TimeSpan.FromSeconds(1 / Wrapper.Fps);
        DateTime nextTick = DateTime.Now + interval;
        _updater = ((App)Application.Current!).Updater;
        int logTicks = 0;

        while (!Closing)
        {
            int nextInputDriver = _updater?.Update() ?? -1;
            if (nextInputDriver >= 0)
            {
                if (nextInputDriver != CurrentInputDriver)
                {
                    _inputDrivers[nextInputDriver].RequestInputUpdate = true;
                }

                CurrentInputDriver = nextInputDriver;
            }

            if (!_pauseDriver.IsPaused())
            {
                Wrapper.Run();
                if (++logTicks >= 300)
                {
                    logTicks = 0;
                    _ = Task.Run(async () => await _logInterpreter?.FlushLogs());
                }

                if (WrapperSettings.CurrentScreenLayout == ScreenLayoutSetting.AUTO &&
                    _logInterpreter is not null &&
                    _logInterpreter!.RecommendedScreenLayout != (ScreenLayout)TargetScreenLayoutIdx)
                {
                    ChangeScreenLayout(_logInterpreter.RecommendedScreenLayout, true);
                }

                while (DateTime.Now < nextTick)
                {
                    TimeSpan sleep = nextTick - DateTime.Now;
                    Thread.Sleep(sleep > TimeSpan.Zero ? sleep : TimeSpan.Zero);
                }

                nextTick += interval;
            }
            else
            {
                if (_inputDrivers[CurrentInputDriver] is not DefaultInputDriver && _acceptingMenuInput)
                {
                    int currentInputDriver = CurrentInputDriver;
                    if (_inputDrivers[CurrentInputDriver].QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN))
                    {
                        Dispatcher.UIThread.Post(() =>
                            TopLevel.GetTopLevel(Top)?.RaiseEvent(new KeyEventArgs
                            {
                                RoutedEvent = InputElement.KeyDownEvent,
                                Key = Key.Down,
                                Source = TopLevel.GetTopLevel(Top),
                            }));
                        _acceptingMenuInput = false;
                        _menuInputTimer.Stop();
                        _menuInputTimer.Start();
                    }
                    else if (_inputDrivers[CurrentInputDriver].QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP))
                    {
                        Dispatcher.UIThread.Post(() =>
                            TopLevel.GetTopLevel(Top)?.RaiseEvent(new KeyEventArgs
                            {
                                RoutedEvent = InputElement.KeyDownEvent,
                                Key = Key.Up,
                                Source = TopLevel.GetTopLevel(Top),
                            }));
                        _acceptingMenuInput = false;
                        _menuInputTimer.Stop();
                        _menuInputTimer.Start();
                    }
                    else if (_inputDrivers[CurrentInputDriver].QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_LEFT))
                    {
                        Dispatcher.UIThread.Post(() =>
                            TopLevel.GetTopLevel(Top)?.RaiseEvent(new KeyEventArgs
                            {
                                RoutedEvent = InputElement.KeyDownEvent,
                                Key = Key.Left,
                                Source = TopLevel.GetTopLevel(Top),
                            }));
                        _acceptingMenuInput = false;
                        _menuInputTimer.Stop();
                        _menuInputTimer.Start();
                    }
                    else if (_inputDrivers[CurrentInputDriver].QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_RIGHT))
                    {
                        Dispatcher.UIThread.Post(() =>
                            TopLevel.GetTopLevel(Top)?.RaiseEvent(new KeyEventArgs
                            {
                                RoutedEvent = InputElement.KeyDownEvent,
                                Key = Key.Right,
                                Source = TopLevel.GetTopLevel(Top),
                            }));
                        _acceptingMenuInput = false;
                        _menuInputTimer.Stop();
                        _menuInputTimer.Start();
                    }
                    else if (_inputDrivers[CurrentInputDriver].QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A))
                    {
                        IInputElement? focused = TopLevel.GetTopLevel(Top)?.FocusManager.GetFocusedElement();
                        Dispatcher.UIThread.Post(() =>
                        {
                            focused?.RaiseEvent(new KeyEventArgs
                            {
                                RoutedEvent = InputElement.KeyDownEvent,
                                Key = Key.Enter,
                                Source = focused,
                            });
                            focused?.RaiseEvent(new KeyEventArgs
                            {
                                RoutedEvent = InputElement.KeyUpEvent,
                                Key = Key.Enter,
                                Source = focused,
                            });
                        });
                        Dispatcher.UIThread.Post(() => TopLevel.GetTopLevel(Top)?.FocusManager.Focus(focused));
                        _acceptingMenuInput = false;
                        _menuInputTimer.Stop();
                        _menuInputTimer.Start();
                    }
                    else if (!_menuBButtonDisabled && _inputDrivers[CurrentInputDriver]
                                 .QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_B))
                    {
                        _acceptingMenuInput = false;
                        _menuInputTimer.Stop();
                        _menuInputTimer.Start();
                        Dispatcher.UIThread.Post(() =>
                        {
                            if (KeyBindingsSettingsMenuOpen)
                            {
                                OpenControllerSettings();
                            }
                            else if (SystemSettingsMenuOpen || ControllerSettingsMenuOpen || LegalMenuOpen || ModsMenuOpen)
                            {
                                CloseSubMenu();
                            }
                            else if (DisplayMenuOverlay && !DisplayModal)
                            {
                                ToggleMenuOverlay();
                            }
                        });
                    }

                    // Sending a key press changes the input driver, so we have to reset it manually
                    CurrentInputDriver = currentInputDriver;
                }

                nextTick = DateTime.Now + interval;
                Thread.Sleep(10);
            }
        }

        foreach (IInputDriver inputDriver in _inputDrivers)
        {
            inputDriver.Shutdown();
        }

        _logInterpreter?.FlushLogs(wait: true).GetAwaiter().GetResult();
        _updater?.Die();
        Wrapper.Dispose();
        _logInterpreter?.Dispose();
    }

    private void DisplayFrame(byte[] frame, uint width, uint height)
    {
        if (DualScreenBackend?.IsActive != true)
        {
            CurrentFrame ??= new(frame, width, height);
            CurrentFrame.SetFrame(frame);
        }
        else
        {
            CurrentFrame ??= new(frame[..(frame.Length / 2)], width, height / 2);
            CurrentFrame.SetFrame(frame);
            _secondScreenBuffer ??= new byte[frame.Length / 2];
            Array.Copy(frame, frame.Length / 2, _secondScreenBuffer, 0, _secondScreenBuffer.Length);
            DualScreenBackend.SetSecondFrame(_secondScreenBuffer, width, height);
        }
    }

    private void PlaySample(byte[] sample)
    {
        _audioBackend.PlaySamples(sample);
    }

    private short HandleInput(uint port, uint device, uint index, uint id)
    {
        if (device == RetroBindings.RETRO_DEVICE_JOYPAD)
        {
            // Press the debug button when we've changed controller bindings
            if (id == RetroBindings.RETRO_DEVICE_ID_JOYPAD_L3 && _inputDrivers[CurrentInputDriver].RequestInputUpdate)
            {
                _inputDrivers[CurrentInputDriver].RequestInputUpdate = false;
                return 1;
            }

            return _inputDrivers[CurrentInputDriver].QueryInput(id) ? (short)1 : (short)0;
        }

        if (device == RetroBindings.RETRO_DEVICE_POINTER)
        {
            switch (id)
            {
                case RetroBindings.RETRO_DEVICE_ID_POINTER_X:
                    return _pointerState?.RetroX ?? 0;

                case RetroBindings.RETRO_DEVICE_ID_POINTER_Y:
                    return _pointerState?.RetroY ?? 0;

                case RetroBindings.RETRO_DEVICE_ID_POINTER_PRESSED:
                    return (_pointerState?.Pressed ?? false) ? (short)1 : (short)0;
            }
        }

        return 0;
    }

    private short HandleStartupInput(uint port, uint device, uint index, uint id)
    {
        if ((_logInterpreter?.StartupReceived ?? false) && device == RetroBindings.RETRO_DEVICE_JOYPAD)
        {
            switch (id)
            {
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP:
                    if (_langInputsSent < 4)
                    {
                        _langInputsSent++;
                    }
                    else
                    {
                        return 0;
                    }

                    return (WrapperSettings.LanguageIndex & (0x1 << (6 - _currentLangBit))) != 0 ? (short)1 : (short)0;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN:
                    if (_langInputsSent < 4)
                    {
                        _langInputsSent++;
                    }
                    else
                    {
                        return 0;
                    }

                    return (WrapperSettings.LanguageIndex & (0x1 << (6 - _currentLangBit))) == 0 ? (short)1 : (short)0;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_RIGHT:
                    if (_langInputsSent is >= 4 and < 6)
                    {
                        _langInputsSent++;
                        return 1;
                    }

                    if (_langInputsSent >= 6)
                    {
                        _langInputsSent = 0;
                        _currentLangBit++;
                    }

                    return 0;
            }
        }

        if (_logInterpreter?.LangReceived ?? false)
        {
            _inputSwitcher.ResetInputDelegate();
            return 0;
        }

        if (device == RetroBindings.RETRO_DEVICE_JOYPAD)
        {
            if (id is RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP or RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN)
            {
                return 1;
            }
        }

        return 0;
    }

    private bool DoRumble(uint port, uint type, ushort strength)
    {
        _inputDrivers[CurrentInputDriver].DoRumble(strength);
        return true;
    }

    private void HandleLog(string line)
    {
        _logInterpreter?.InterpretLog(line);
    }

    private void StartScreenReader()
    {
        _logInterpreter!.ScreenReader = ((App)Application.Current!).ScreenReader;
    }

    private void StopScreenReader()
    {
        _logInterpreter!.ScreenReader = null;
    }

    private void StartBorder()
    {
        if (!WrapperSettings.BordersEnabled)
            return;

        if (_borders[_currentBorderIdx] == "BLACK_BG")
        {
            BorderMpvContexts[_currentBorderIdx].Stop().Invoke();
        }
        else
        {
            SetBorder(_currentBorderIdx);
        }

        if (!string.IsNullOrEmpty(_borders[_nextBorderIdx]))
        {
            SetNextBorder();
            FadeBorder();
        }
    }

    private void StopBorder()
    {
        BorderMpvContexts[_currentBorderIdx].Stop().Invoke();
        BorderMpvContexts[_nextBorderIdx].Stop().Invoke();
    }

    private void SetNextBorder()
    {
        if (!WrapperSettings.BordersEnabled)
            return;

        if (_borders[_nextBorderIdx] == "BLACK_BG")
        {
            BorderMpvContexts[_nextBorderIdx].Stop().Invoke();
        }
        else
        {
            SetBorder(_nextBorderIdx);
        }

        _borderFadeTimer.Start();
    }

    private void FadeBorder()
    {
        if (BorderOpacities[_currentBorderIdx] < 0.02)
        {
            _borderFadeTimer.Stop();
            _borders[_currentBorderIdx] = _borders[_nextBorderIdx];
            _borders[_nextBorderIdx] = string.Empty;
            (_currentBorderIdx, _nextBorderIdx) = (_nextBorderIdx, _currentBorderIdx);
            BorderOpacities[_currentBorderIdx] = 1.0;
            BorderOpacities[_nextBorderIdx] = 0.0;
            BorderMpvContexts[_nextBorderIdx].Stop().Invoke();
            return;
        }

        BorderOpacities[_currentBorderIdx] -= 0.02;
        BorderOpacities[_nextBorderIdx] += 0.02;
    }

    private void SetBorder(int idx)
    {
        TopLevel? top = TopLevel.GetTopLevel(Top);
        double width = (top?.ClientSize.Width ?? 0) * (top?.RenderScaling ?? 0);
        double height = (top?.ClientSize.Height ?? 0) * (top?.RenderScaling ?? 0);
        BorderQuality = (width >= height) switch
        {
            true => width switch
            {
                >= 2000 => BorderQuality.Q1440,
                >= 1000 => BorderQuality.Q1080,
                _ => BorderQuality.Q720,
            },
            _ => height switch
            {
                >= 2000 => BorderQuality.Q1440,
                >= 1000 => BorderQuality.Q1080,
                _ => BorderQuality.Q720,
            },
        };
        BorderQuality = IsMobile && BorderQuality == BorderQuality.Q1440 ? BorderQuality.Q1080 : BorderQuality;

        string video = _borderLocator!.GetBorderPath(_borders[idx], BorderQuality);
        if (!File.Exists(video))
        {
            _logInterpreter?.AddRecentLog($"[WRAPPER] WARNING: border video not found ({video})");
            return;
        }

        if (!_shown)
        {
            _borderQueuedActions.Add(() =>
            {
                BorderMpvContexts[idx].VideoTimingOffset.Set(0);
                BorderMpvContexts[idx].ApplyProfile("fast").Invoke();
                BorderMpvContexts[idx].VdLavcThreads.Set(2);
                BorderMpvContexts[idx].FrameDrop.Set(FrameDropOption.DecoderVo);
                BorderMpvContexts[idx].LoadFile(video).Invoke();
                BorderMpvContexts[idx].LoopFile.Set("inf");
            });
        }
        else
        {
            BorderMpvContexts[idx].VideoTimingOffset.Set(0);
            BorderMpvContexts[idx].ApplyProfile("fast").Invoke();
            BorderMpvContexts[idx].VdLavcThreads.Set(2);
            BorderMpvContexts[idx].FrameDrop.Set(FrameDropOption.DecoderVo);
            BorderMpvContexts[idx].LoadFile(video).Invoke();
            BorderMpvContexts[idx].LoopFile.Set("inf");
        }
    }

    private void AssignVirtualBindings()
    {
        int defaultInputDriverIndex = 0;
        foreach (uint inputKey in _inputDrivers[defaultInputDriverIndex].GetInputKeys())
        {
            VirtualButtonInput? button = new();
            switch (inputKey)
            {
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_A:
                    AButton = new("A", button, 50, 50, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_B:
                    BButton = new("B", button, 50, 50, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_X:
                    XButton = new("X", button, 50, 50, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_Y:
                    YButton = new("Y", button, 50, 50, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_L:
                    LButton = new("L", button, 67, 40, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_R:
                    RButton = new("R", button, 67, 40, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP:
                    Dpad?.Up = new("UP", button, 0, 0, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_RIGHT:
                    Dpad?.Right = new("RIGHT", button, 0, 0, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN:
                    Dpad?.Down = new("DOWN", button, 0, 0, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_LEFT:
                    Dpad?.Left = new("LEFT", button, 0, 0, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_START:
                    StartButton = new("START", button, 65, 40, _hapticsBackend, WrapperSettings);
                    break;
                case RetroBindings.RETRO_DEVICE_ID_JOYPAD_SELECT:
                    button.SpecialAction = ToggleMenuOverlay;
                    MenuButton = new("MENU", button, 65, 40, _hapticsBackend, WrapperSettings);
                    break;
                default:
                    button = null;
                    break;
            }

            _inputDrivers[defaultInputDriverIndex].SetBinding(inputKey, button);
        }
    }

    private void GiveFeedback(FeedbackSentiment sentiment, TextBox commentBox)
    {
        PlaytestFeedback feedback = new(Guid.NewGuid().ToString(), sentiment.ToString(),
            commentBox.Text ?? string.Empty,
            CurrentFrame is not null);
        _logInterpreter?.AddRecentLog($"[WRAPPER] FEEDBACK: {JsonSerializer.Serialize(feedback)}");
        if (CurrentFrame is not null)
        {
            _logInterpreter?.PlaytestApiClient.TrySendScreenshotAsync(
                SKBitmap.FromImage(SKImage.FromPixelCopy(
                    new((int)CurrentFrame.Size.Width, (int)CurrentFrame.Size.Height, SKColorType.Bgra8888,
                        SKAlphaType.Opaque), CurrentFrame.Frame)), feedback.Id);
        }

        _logInterpreter?.PlaytestApiClient.TrySendSavefileAsync(feedback.Id);

        commentBox.Clear();
        ToggleMenuOverlay();
    }
}

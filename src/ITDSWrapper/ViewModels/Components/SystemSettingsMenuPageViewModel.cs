using System;
using System.Windows.Input;
using ReactiveUI.SourceGenerators;

namespace ITDSWrapper.ViewModels.Components;

public partial class SystemSettingsMenuPageViewModel : MenuPageViewModel
{
    public bool CanSelectAudioDevice => !IsMobile && !OperatingSystem.IsMacOS();

    [Reactive] public partial bool TargetScreenLayoutLocked { get; set; }

    [Reactive] public partial string? WindowingModeDesc { get; set; }
    [Reactive] public partial int CurrentMonitor { get; set; }
    [Reactive] public partial string? TargetScreenLayoutDesc { get; set; }
    [Reactive] public partial string? BordersSettingDesc { get; set; }
    [Reactive] public partial string? LinuxRenderingModeDesc { get; set; }
    [Reactive] public partial string? CurrentAudioDevice { get; set; }
    [Reactive] public partial string? ScreenReaderSettingDesc { get; set; }

    public required ICommand ChangeWindowingSettingsCommand { get; init; }
    public required ICommand ChangeCurrentMonitorCommand { get; init; }
    public required ICommand ChangeScreenLayoutCommand { get; init; }
    public required ICommand ChangeBorderSettingsCommand { get; init; }
    public required ICommand ChangeRenderingModeCommand { get; init; }
    public required ICommand ChangeAudioDeviceSettingsCommand { get; init; }
    public required ICommand ChangeScreenReaderSettingsCommand { get; init; }
    public required ICommand OpenLegalMenuCommand { get; init; }
    public required ICommand SettingsBackCommand { get; init; }
}

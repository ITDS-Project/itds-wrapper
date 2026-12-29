using System.Windows.Input;
using ITDSWrapper.ViewModels.Controls;
using ReactiveUI.SourceGenerators;

namespace ITDSWrapper.ViewModels.Components;

public partial class ControlsMenuPageViewModel : MenuPageViewModel
{
    [Reactive] public partial ControllerDiagramViewModel? ControllerDiagram { get; set; }

    [Reactive] public partial string? VirtualButtonsLayoutSettingDesc { get; set; }
    [Reactive] public partial string? VirtualButtonsHapticsSettingDesc { get; set; }

    public required ICommand ChangeVirtualButtonsLayoutSettingsCommand { get; init; }
    public required ICommand ChangeControlPadHapticsSettingsCommand { get; init; }
    public required ICommand SettingsBackCommand { get; init; }
    public required ICommand OpenKeyBindingsCommand { get; init; }
}

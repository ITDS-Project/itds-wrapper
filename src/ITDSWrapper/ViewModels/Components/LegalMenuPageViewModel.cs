using System.Windows.Input;

namespace ITDSWrapper.ViewModels.Components;

public class LegalMenuPageViewModel : MenuPageViewModel
{
    public required ICommand OpenSystemSettingsMenuCommand { get; init; }
}

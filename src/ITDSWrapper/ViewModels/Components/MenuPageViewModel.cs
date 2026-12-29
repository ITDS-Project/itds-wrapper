using ReactiveUI.SourceGenerators;

namespace ITDSWrapper.ViewModels.Components;

public partial class MenuPageViewModel : ViewModelBase
{
    [Reactive] public partial bool IsMobile { get; set; }
}

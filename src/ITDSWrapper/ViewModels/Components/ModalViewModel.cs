using System;
using System.Windows.Input;
using Avalonia.Collections;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace ITDSWrapper.ViewModels.Components;

public partial class ModalViewModel(
    string header,
    string body,
    AvaloniaList<ModalButton> buttons,
    Action<ModalButton> onClick,
    int pageIndex,
    ICommand closeCommand) : ViewModelBase
{
    [Reactive] public partial string ModalHeader { get; set; } = header;
    [Reactive] public partial string ModalBody { get; set; } = body;
    [Reactive] public partial Action<ModalButton> OnClick { get; set; } = onClick;
    [Reactive] public partial int ModalPageIndex { get; set; } = pageIndex;

    public ICommand CloseModalCommand { get; init; } = closeCommand;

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
    } = buttons;

    public bool ShowBackButton => ModalButtons.Contains(ModalButton.Back);
    public bool ShowCancelButton => ModalButtons.Contains(ModalButton.Cancel);
    public bool ShowOkButton => ModalButtons.Contains(ModalButton.Ok);
    public bool ShowConfirmButton => ModalButtons.Contains(ModalButton.Confirm);
}

public enum ModalButton
{
    Back,
    Cancel,
    Ok,
    Confirm,
}

using System;
using System.Windows.Input;
using Avalonia.Collections;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace ITDSWrapper.ViewModels.Components;

public partial class ModalViewModel : ViewModelBase
{
    [Reactive] public partial string ModalHeader { get; set; }
    [Reactive] public partial string ModalBody { get; set; }
    [Reactive] public partial Action<ModalButton> OnClick { get; set; }
    [Reactive] public partial int ModalPageIndex { get; set; }

    public Action? ReturnFocus { get; set; }

    public ICommand CloseModalCommand { get; init; }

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
    }

    public bool ShowBackButton => ModalButtons.Contains(ModalButton.Back);
    public bool ShowCancelButton => ModalButtons.Contains(ModalButton.Cancel);
    public bool ShowOkButton => ModalButtons.Contains(ModalButton.Ok);
    public bool ShowConfirmButton => ModalButtons.Contains(ModalButton.Confirm);

    public ModalViewModel(string header, string body, AvaloniaList<ModalButton> buttons, Action<ModalButton> onClick,
        int pageIndex, ICommand closeCommand)
    {
        ModalHeader = header;
        ModalBody = body;
        ModalButtons = buttons;
        OnClick = onClick;
        ModalPageIndex = pageIndex;
        CloseModalCommand = ReactiveCommand.Create<string>(s =>
        {
            ReturnFocus?.Invoke();
            closeCommand.Execute(s);
        });
    }
}

public enum ModalButton
{
    Back,
    Cancel,
    Ok,
    Confirm,
}

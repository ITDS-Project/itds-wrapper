using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using ITDSWrapper.ViewModels.Components;

namespace ITDSWrapper.Views.Components;

public partial class ModalView : UserControl
{
    private IInputElement? _oldFocused;

    public ModalView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        IFocusManager? focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
        _oldFocused = focusManager?.GetFocusedElement();

        ((ModalViewModel?)DataContext)?.ReturnFocus = () => focusManager?.Focus(_oldFocused);

        Dispatcher.UIThread.Post(() =>
        {
            if (BackButton.IsEffectivelyVisible)
                focusManager?.Focus(BackButton);
            else if (CancelButton.IsEffectivelyVisible)
                focusManager?.Focus(CancelButton);
            else if (OkButton.IsEffectivelyVisible)
                focusManager?.Focus(OkButton);
            else if (ConfirmButton.IsEffectivelyVisible)
                focusManager?.Focus(ConfirmButton);
        });

        base.OnDataContextChanged(e);
    }
}


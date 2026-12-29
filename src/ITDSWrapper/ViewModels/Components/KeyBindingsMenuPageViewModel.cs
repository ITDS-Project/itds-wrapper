using System.Collections.Generic;
using System.Windows.Input;
using Avalonia.Collections;
using Avalonia.Input;
using ITDSWrapper.Input;

namespace ITDSWrapper.ViewModels.Components;

public class KeyBindingsMenuPageViewModel : MenuPageViewModel
{

    public AvaloniaList<InputBinding> InputBindings { get; } = [];

    public required ICommand RecordControllerBindingCommand { get; init; }
    public required ICommand OpenControllerSettingsMenuCommand { get; init; }

    private void RefreshKeyBindings(List<IInputDriver> inputDrivers, int currentInputDriver)
    {
        InputBindings.Clear();
        Dictionary<uint, PhysicalKey?> keyBindings = [];
        Dictionary<uint, ControllerButton?> controllerBindings = [];
        ControllerBrand? controllerBrand = null;

        foreach (IInputDriver driver in inputDrivers)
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

        foreach (uint inputKey in inputDrivers[currentInputDriver].GetInputKeys())
        {
            InputBindings.Add(new()
            {
                Action = inputKey,
                Controller = controllerBrand ?? ControllerBrand.NONE,
                ControllerButton = controllerBindings.TryGetValue(inputKey, out ControllerButton? cb) ? cb : null,
                KeyboardKey = keyBindings.TryGetValue(inputKey, out PhysicalKey? kb) ? kb : null,
            });
        }
    }
}

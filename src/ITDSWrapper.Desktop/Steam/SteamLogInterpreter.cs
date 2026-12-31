using System;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using ITDSWrapper.Core;
using ITDSWrapper.Graphics;
using ITDSWrapper.Input;
using Libretro.NET.Bindings;
using ReactiveUI.Binding.ObservableForProperty;

namespace ITDSWrapper.Desktop.Steam;

public class SteamLogInterpreter(SdlInputDriver inputDriver, InputSwitcher inputSwitcher, SteamHelperIpc ipc) : LogInterpreter
{
    private const string CloudSaveVerb = "CLOUD_SAVE";
    private const string RichPresenceVerb = "RICH_PRESENCE";
    private const string TimelineInstantaneousEventVerb = "TIMELINE_EVENT_I";
    private const string TimelineRangeEventVerb = "TIMELINE_EVENT_R";
    private const string InputChangeStartVerb = "INPUT_CHANGE_START";
    private const string InputChangeRequestVerb = "INPUT_CHANGE_REQUEST";
    private const string InputChangeReceivedVerb = "INPUT_CHANGE_RECEIVED";
    private const string InputChangeCompleteVerb = "INPUT_CHANGE_COMPLETE";
    private const string InputChangeReadyVerb = "INPUT_CHANGE_READY";

    private int _numInputsToSend;
    private bool _sendingInput;

    public override int InterpretLog(string log)
    {
        int wrapperPrefixLocation = base.InterpretLog(log);
        if (wrapperPrefixLocation < 0)
        {
            return wrapperPrefixLocation;
        }
        if (wrapperPrefixLocation == 0 && WatchForSdCreate)
        {
            WatchForSdCreate = false;
            SteamSaveManager.DownloadCloudSave(ipc);
            return -1;
        }

        int startIndex = wrapperPrefixLocation + WrapperLogPrefix.Length;
        int endIndex = log.IndexOf(':', startIndex);
        string verb = log[startIndex..endIndex];

        switch (verb)
        {
            case CloudSaveVerb:
                Dispatcher.UIThread.InvokeAsync(() => SteamSaveManager.UploadCloudSave(ipc));
                break;

            case RichPresenceVerb:
                try
                {
                    string[] rpSplit = log[(endIndex + 2)..^1].Split('|');
                    ipc.SendCommand($"RICH_PRESENCE {rpSplit[0]} {rpSplit[1]}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to set rich presence due to exception: {ex.Message}");
                }
                break;

            case TimelineInstantaneousEventVerb:
                try
                {
                    string[] timelineSplit = log[(endIndex + 2)..^1].Split('|');
                    ipc.SendCommand($"TIMELINE_INST {timelineSplit[0]} {timelineSplit[1]} {timelineSplit[2]} {timelineSplit[3]}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to add instantaneous timeline event due to exception: {ex.Message}");
                }
                break;

            case TimelineRangeEventVerb:
                break;

            case CustomOutfitVerb:
            {
                try
                {
                    if (Window?.Clipboard is not null)
                    {
                        string outfitBase64 = log[(endIndex + 2)..];
                        byte[] outfit = Convert.FromBase64String(outfitBase64);
                        Qr qr = new(outfit);
                        Dispatcher.UIThread.Invoke(async () =>
                        {
                            await Window.Clipboard.SetBitmapAsync(qr.RenderBitmap());
                        });
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to handle custom outfit: {ex.Message}");
                }
                break;
            }

            case InputChangeStartVerb:
                inputSwitcher.SetInputDelegate(new(InputChangeStartVerb, (_, device, _, id) =>
                {
                    if (device != RetroBindings.RETRO_DEVICE_JOYPAD)
                        return 0;
                    return id switch
                    {
                        RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP or RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN => 1,
                        _ => 0,
                    };
                }));
                break;

            case InputChangeRequestVerb:
                _sendingInput = true;
                uint[] glyphAction = inputDriver.GetActionGlyphId(log[(endIndex + 2)..^1]);
                _numInputsToSend = glyphAction.Length;
                inputSwitcher.ResetInputDelegate();
                inputSwitcher.SetInputDelegate(new(InputChangeRequestVerb, (_, device, _, id) =>
                {
                    if (!_sendingInput || device != RetroBindings.RETRO_DEVICE_JOYPAD)
                        return 0;
                    if (_numInputsToSend > 0 && id == glyphAction[^_numInputsToSend])
                    {
                        return 1;
                    }
                    return 0;
                }));
                break;

            case InputChangeReceivedVerb:
                _numInputsToSend--;
                _sendingInput = false;
                break;

            case InputChangeReadyVerb:
                _sendingInput = true;
                break;

            case InputChangeCompleteVerb:
                _numInputsToSend = 0;
                inputSwitcher.ResetInputDelegate();
                break;
        }

        return wrapperPrefixLocation;
    }
}

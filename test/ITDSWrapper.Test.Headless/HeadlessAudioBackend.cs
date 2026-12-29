using System.Collections.Generic;
using System.Linq;
using ITDSWrapper.AudioVideo;

namespace ITDSWrapper.Test.Headless;

public class HeadlessAudioBackend : IAudioBackend
{
    public List<string> DeviceNames { get; set; } = ["headless 1", "headless 2"];
    public string? CurrentDevice { get; set; }
    public byte[] CurrentSamples { get; private set; } = [];
    public bool IsPaused { get; private set; }

    public void Initialize(double sampleRate)
    {
        CurrentDevice = GetDeviceNames().FirstOrDefault();
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
    }

    public void PlaySamples(byte[] samples)
    {
        CurrentSamples = samples;
    }

    public void SelectDevice(string device)
    {
        if (GetDeviceNames().Contains(device))
            CurrentDevice = device;
    }

    public List<string> GetDeviceNames()
    {
        return DeviceNames;
    }
}

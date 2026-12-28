using System.Collections.Generic;
using ITDSWrapper.AudioVideo;

namespace ITDSWrapper.Test.Unit;

public class TestAudioBackend : IAudioBackend
{
    public bool IsPaused { get; private set; }

    public void Initialize(double sampleRate)
    {
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
    }

    public void PlaySamples(byte[] samples)
    {
    }

    public void SelectDevice(string device)
    {
    }

    public List<string> GetDeviceNames()
    {
        return [];
    }
}

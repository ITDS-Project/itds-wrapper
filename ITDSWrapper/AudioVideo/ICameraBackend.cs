using Avalonia.Controls;

namespace ITDSWrapper.AudioVideo;

public interface ICameraBackend
{
    public bool Start(TopLevel? topLevel = null);
    public void Stop();
    public uint[] GetFrame();
}
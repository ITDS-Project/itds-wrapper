using Avalonia.Controls;

namespace ITDSWrapper.AudioVideo;

public interface ICameraBackend
{
    public bool IsActive { get; }
    public bool Start(TopLevel? topLevel = null);
    public void Stop();
    public uint[] GetFrame(out uint width, out uint height);
}
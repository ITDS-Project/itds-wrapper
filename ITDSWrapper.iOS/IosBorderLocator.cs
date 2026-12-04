using System.IO;
using Foundation;
using ITDSWrapper.Graphics;

namespace ITDSWrapper.iOS;

public class IosBorderLocator : IBorderLocator
{
    public string GetBorderPath(string name, BorderQuality quality)
    {
        return NSBundle.MainBundle.PathForResource($"{name}_{quality.ToString()[1..]}", "mp4", "Borders")
            ?? Path.Combine(NSBundle.MainBundle.BundlePath, "Borders", $"{name}_{quality.ToString()[1..]}.mp4");
    }
}
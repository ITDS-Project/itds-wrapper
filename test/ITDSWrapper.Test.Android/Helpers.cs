using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SkiaSharp;

namespace ITDSWrapper.Test.Android;

public static partial class Helpers
{
    public static bool WaitFor(Func<bool> condition, int timeoutSeconds = 30)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.Elapsed.TotalSeconds > timeoutSeconds)
                return false;

            Thread.Sleep(500);
        }

        return true;
    }

    public static string Adb(params string[] args)
    {
        using Process adb = Process.Start(new ProcessStartInfo("adb", args) { RedirectStandardOutput = true })!;
        string output = adb.StandardOutput.ReadToEnd();
        adb.WaitForExit();
        return output.Trim();
    }

    public static string Shell(string command)
    {
        return Adb("shell", command);
    }

    extension(XElement element)
    {
        public string? GetAttribute(string name)
        {
            return element.Attribute(name)?.Value;
        }

        public SKRectI GetBounds()
        {
            int[] bounds = [.. NumberRegex().Matches(element.GetAttribute("bounds")!).Select(m => int.Parse(m.Value))];
            return new(bounds[0], bounds[1], bounds[2], bounds[3]);
        }

        public void Tap()
        {
            SKRectI bounds = element.GetBounds();
            Shell($"input tap {bounds.MidX} {bounds.MidY}");
        }
    }

    [GeneratedRegex(@"-?\d+")]
    private static partial Regex NumberRegex();
}

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using NUnit.Framework;

namespace ITDSWrapper.Test.Headless;

public static class Helpers
{
    public static bool WaitFor(Func<bool> condition, int timeoutSeconds = 10)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.Elapsed.TotalSeconds > timeoutSeconds)
                return false;

            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(10);
        }

        return true;
    }

    public static void CaptureAndSaveFrame(this Window window, string artifactsDir, string nameOfTest, ref int currentFrame)
    {
        nameOfTest = nameOfTest.Replace("\"", "").Replace("(", "_").Replace(")", "");
        string testDir = Path.Combine(artifactsDir, nameOfTest);
        Directory.CreateDirectory(testDir);
        string file = Path.Combine(testDir, $"{currentFrame++:D2}.png");
        window.CaptureRenderedFrame()?.Save(file, new PngBitmapEncoderOptions());
        TestContext.AddTestAttachment(file, $"{currentFrame}");
    }
}

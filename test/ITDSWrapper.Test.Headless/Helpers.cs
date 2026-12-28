using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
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

    public static void ClickButton(this Window window, string content)
    {
        window.ClickButton(window.GetVisualDescendants().OfType<Button>()
            .First(b => b.IsEffectivelyVisible && content.Equals(b.Content)));
    }

    public static void ClickButton(this Window window, Button button)
    {
        button.BringIntoView();
        Dispatcher.UIThread.RunJobs();

        Point position = button.TranslatePoint(new(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
        window.MouseDown(position, MouseButton.Left);
        window.MouseUp(position, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    public static void PressKey(this Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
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

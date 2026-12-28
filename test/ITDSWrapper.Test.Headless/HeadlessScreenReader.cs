using System.Collections.Generic;
using ITDSWrapper.Accessibility;

namespace ITDSWrapper.Test.Headless;

public class HeadlessScreenReader : IScreenReader
{
    public string? Language { get; private set; }
    public List<string> SpokenLines { get; } = [];
    public bool IsDisposed { get; private set; }

    public bool Initialize(string language)
    {
        Language = language;
        return true;
    }

    public void Speak(string text)
    {
        SpokenLines.Add(text);
    }

    public void SetLanguage(string language)
    {
        Language = language;
    }

    public void Dispose()
    {
        IsDisposed = true;
    }
}

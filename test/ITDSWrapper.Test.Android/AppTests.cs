using System.Xml.Linq;
using ITDSWrapper.Assets;
using NUnit.Framework;

namespace ITDSWrapper.Test.Android;

[TestFixture]
public class AppTests : AndroidTestBase
{
    private static void OpenSystemSettings()
    {
        TapText("MENU");
        TapText(Strings.SystemSettings);
        Assert.That(Helpers.WaitFor(() => FindText(Strings.SettingsBorders) is not null), Is.True);
    }

    private static XElement[] GetSettingRow(string setting)
    {
        return [.. FindText(setting)?.ElementsAfterSelf().Take(3) ?? []];
    }

    private static string? GetSettingValue(string setting)
    {
        return GetSettingRow(setting).ElementAtOrDefault(1)?.GetAttribute("text");
    }

    [Test]
    public void App_ReachesTitleScreen()
    {
        Assert.That(IsGameRunning(), Is.True);
    }

    [Test]
    public void App_MenuOpensAndCloses()
    {
        TapText("MENU");
        Assert.That(Helpers.WaitFor(() => FindText(Strings.SettingsBackToGame) is not null), Is.True);
        Assert.That(IsGameRunning(), Is.False);
        CaptureFrame();

        TapText(Strings.SettingsBackToGame);
        Assert.That(Helpers.WaitFor(() => FindText(Strings.SettingsBackToGame) is null), Is.True);
        Assert.That(IsGameRunning(), Is.True);
    }

    [Test]
    public void App_SettingsPersistAfterRestart()
    {
        OpenSystemSettings();
        Assert.That(GetSettingValue(Strings.SettingsBorders), Is.EqualTo(Strings.SettingSwitchEnabled));

        GetSettingRow(Strings.SettingsBorders).Last().Tap();
        Assert.That(Helpers.WaitFor(() => GetSettingValue(Strings.SettingsBorders) == Strings.SettingSwitchDisabled),
            Is.True);
        CaptureFrame();

        TapText(Strings.SettingsBack);
        TapText(Strings.SettingsBackToGame);
        Assert.That(Helpers.WaitFor(() => FindText(Strings.SettingsBackToGame) is null), Is.True);

        CloseApp();
        OpenApp();
        OpenSystemSettings();
        Assert.That(GetSettingValue(Strings.SettingsBorders), Is.EqualTo(Strings.SettingSwitchDisabled));
    }

    [Test]
    public void App_SurvivesBackgrounding()
    {
        string processId = ProcessId;

        Helpers.Shell("input keyevent HOME");
        Assert.That(Helpers.WaitFor(() => !IsFocused()), Is.True);
        CaptureFrame();

        LaunchActivity();
        Assert.That(Helpers.WaitFor(IsFocused), Is.True);
        Assert.That(ProcessId, Is.EqualTo(processId));
        Assert.That(Helpers.WaitFor(IsShowingLogo), Is.True);
        Assert.That(IsGameRunning(), Is.True);
    }
}

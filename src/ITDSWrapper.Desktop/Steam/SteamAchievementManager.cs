using ITDSWrapper.Core;

namespace ITDSWrapper.Desktop.Steam;

public class SteamAchievementManager(SteamHelperIpc ipc) : IAchievementManager
{
    public bool ModsApplied { get; set; }

    public void Unlock(string achievementName)
    {
        if (ModsApplied)
            return;

        ipc.SendCommand($"ACHIEVEMENT {achievementName}");
    }
}

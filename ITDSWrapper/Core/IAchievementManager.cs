namespace ITDSWrapper.Core;

public interface IAchievementManager
{
    public bool ModsApplied { get; set; }

    public void Unlock(string achievementName);
}

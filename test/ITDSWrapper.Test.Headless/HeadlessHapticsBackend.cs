using ITDSWrapper.Haptics;

namespace ITDSWrapper.Test.Headless;

public class HeadlessHapticsBackend : IHapticsBackend
{
    public int TimesFired { get; private set; }

    public void Initialize()
    {
    }

    public void Fire(bool press)
    {
        TimesFired++;
    }
}

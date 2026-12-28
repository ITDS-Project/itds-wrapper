using ITDSWrapper.Core;

namespace ITDSWrapper.Test.Headless;

public class HeadlessLogInterpreter : LogInterpreter
{
    public bool ReachedTitleScreen { get; private set; }

    public override int InterpretLog(string log)
    {
        if (log.Contains("BORDER_SET: TITLE_BG"))
        {
            ReachedTitleScreen = true;
        }

        return base.InterpretLog(log);
    }

    public void SendCommand(string verb, string parameter)
    {
        InterpretLog($"{WrapperLogPrefix}{verb}: {parameter}\n");
    }
}

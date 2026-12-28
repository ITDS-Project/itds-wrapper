using ITDSWrapper.Core;

namespace ITDSWrapper.Test.Headless;

public class HeadlessLogInterpreter : LogInterpreter
{
    public void SendCommand(string verb, string parameter)
    {
        InterpretLog($"{WrapperLogPrefix}{verb}: {parameter}\n");
    }
}

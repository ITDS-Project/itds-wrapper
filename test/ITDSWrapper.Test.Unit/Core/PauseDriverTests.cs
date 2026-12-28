using ITDSWrapper.Core;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Core;

[TestFixture]
public class PauseDriverTests
{
    private TestAudioBackend _audio;
    private PauseDriver _pauseDriver;

    [SetUp]
    public void Setup()
    {
        _audio = new();
        _pauseDriver = new() { AudioBackend = _audio };
    }

    private void AssertPaused(bool paused)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_pauseDriver.IsPaused(), Is.EqualTo(paused));
            Assert.That(_audio.IsPaused, Is.EqualTo(paused));
        }
    }

    [Test]
    public void PauseDriver_StartsUnpaused()
    {
        AssertPaused(false);
    }

    [Test]
    public void PauseDriver_PausesAndUnpauses()
    {
        _pauseDriver.PushPauseState(true);
        AssertPaused(true);

        _pauseDriver.PushPauseState(false);
        AssertPaused(false);

        _pauseDriver.PushPauseState(true);
        AssertPaused(true);
    }

    [Test]
    public void PauseDriver_NestedPausesStayPausedUntilLastUnpause()
    {
        _pauseDriver.PushPauseState(true);
        _pauseDriver.PushPauseState(true);
        AssertPaused(true);

        _pauseDriver.PushPauseState(false);
        AssertPaused(true);

        _pauseDriver.PushPauseState(false);
        AssertPaused(false);
    }

    [Test]
    public void PauseDriver_ExtraUnpauseDoesNothing()
    {
        _pauseDriver.PushPauseState(false);
        AssertPaused(false);

        _pauseDriver.PushPauseState(true);
        AssertPaused(true);
    }

    [Test]
    public void PauseDriver_WorksWithoutAudioBackend()
    {
        PauseDriver pauseDriver = new();

        pauseDriver.PushPauseState(true);
        Assert.That(pauseDriver.IsPaused(), Is.True);

        pauseDriver.PushPauseState(false);
        Assert.That(pauseDriver.IsPaused(), Is.False);
    }
}

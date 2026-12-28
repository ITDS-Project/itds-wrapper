using System.Threading.Tasks;
using Avalonia.Input;
using ITDSWrapper.Core;
using ITDSWrapper.Input;
using Libretro.NET.Bindings;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Input;

[TestFixture]
public class DefaultInputDriverTests
{
    private int _timesSettingsOpened;
    private DefaultInputDriver _driver;

    [SetUp]
    public void Setup()
    {
        _timesSettingsOpened = 0;
        _driver = new(false, () => _timesSettingsOpened++);
    }

    [Test]
    [TestCase(PhysicalKey.X, RetroBindings.RETRO_DEVICE_ID_JOYPAD_A)]
    [TestCase(PhysicalKey.Z, RetroBindings.RETRO_DEVICE_ID_JOYPAD_B)]
    [TestCase(PhysicalKey.S, RetroBindings.RETRO_DEVICE_ID_JOYPAD_X)]
    [TestCase(PhysicalKey.A, RetroBindings.RETRO_DEVICE_ID_JOYPAD_Y)]
    [TestCase(PhysicalKey.Q, RetroBindings.RETRO_DEVICE_ID_JOYPAD_L)]
    [TestCase(PhysicalKey.W, RetroBindings.RETRO_DEVICE_ID_JOYPAD_R)]
    [TestCase(PhysicalKey.ArrowUp, RetroBindings.RETRO_DEVICE_ID_JOYPAD_UP)]
    [TestCase(PhysicalKey.ArrowRight, RetroBindings.RETRO_DEVICE_ID_JOYPAD_RIGHT)]
    [TestCase(PhysicalKey.ArrowDown, RetroBindings.RETRO_DEVICE_ID_JOYPAD_DOWN)]
    [TestCase(PhysicalKey.ArrowLeft, RetroBindings.RETRO_DEVICE_ID_JOYPAD_LEFT)]
    [TestCase(PhysicalKey.Enter, RetroBindings.RETRO_DEVICE_ID_JOYPAD_START)]
    public void DefaultInputDriver_DefaultKeysPressAndRelease(PhysicalKey key, int button)
    {
        Assert.That(_driver.QueryInput((uint)button), Is.False);

        _driver.Push(key);
        Assert.That(_driver.QueryInput((uint)button), Is.True);

        _driver.Release(key);
        Assert.That(_driver.QueryInput((uint)button), Is.False);
    }

    [Test]
    public void DefaultInputDriver_EscapeOpensSettings()
    {
        _driver.Push(PhysicalKey.Escape);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_timesSettingsOpened, Is.EqualTo(1));
            Assert.That(_driver.QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_SELECT), Is.False);
        }
    }

    [Test]
    public void DefaultInputDriver_ReboundSettingsKeyStillOpensSettings()
    {
        _driver.SetBinding(RetroBindings.RETRO_DEVICE_ID_JOYPAD_SELECT, new PhysicalKeyInput(PhysicalKey.Tab));

        _driver.Push(PhysicalKey.Escape);
        Assert.That(_timesSettingsOpened, Is.EqualTo(0));

        _driver.Push(PhysicalKey.Tab);
        Assert.That(_timesSettingsOpened, Is.EqualTo(1));
    }

    [Test]
    public async Task DefaultInputDriver_RecordsNewBinding()
    {
        _driver.KeyPressed(null, new() { PhysicalKey = PhysicalKey.J });
        object? newKey = await _driver.RecordInput(new() { Action = RetroBindings.RETRO_DEVICE_ID_JOYPAD_A });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(newKey, Is.EqualTo(PhysicalKey.J));
            Assert.That(_driver.IsRecordingInput, Is.False);
            Assert.That(_driver.GetKeyBindings()[RetroBindings.RETRO_DEVICE_ID_JOYPAD_A], Is.EqualTo(PhysicalKey.J));
        }

        _driver.Push(PhysicalKey.X);
        Assert.That(_driver.QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.False);

        _driver.Push(PhysicalKey.J);
        Assert.That(_driver.QueryInput(RetroBindings.RETRO_DEVICE_ID_JOYPAD_A), Is.True);
    }

    [Test]
    public void DefaultInputDriver_RestoresBindingsFromSettings()
    {
        Settings settings = new()
        {
            KeyBindings = new()
            {
                { RetroBindings.RETRO_DEVICE_ID_JOYPAD_A, PhysicalKey.J },
                { RetroBindings.RETRO_DEVICE_ID_JOYPAD_B, null },
            },
        };
        _driver.RestoreInputs(settings);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_driver.GetKeyBindings()[RetroBindings.RETRO_DEVICE_ID_JOYPAD_A], Is.EqualTo(PhysicalKey.J));
            Assert.That(_driver.GetKeyBindings()[RetroBindings.RETRO_DEVICE_ID_JOYPAD_B], Is.Null);
            Assert.That(_driver.GetKeyBindings()[RetroBindings.RETRO_DEVICE_ID_JOYPAD_X], Is.EqualTo(PhysicalKey.S));
        }
    }

    [Test]
    public void DefaultInputDriver_MobileStartsWithoutKeyBindings()
    {
        DefaultInputDriver mobileDriver = new(true, () => { });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mobileDriver.GetInputKeys(), Is.EquivalentTo(_driver.GetInputKeys()));
            Assert.That(mobileDriver.GetKeyBindings().Values, Is.All.Null);
        }
    }
}

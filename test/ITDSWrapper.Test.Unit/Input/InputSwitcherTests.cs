using ITDSWrapper.Input;
using Libretro.NET;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Input;

[TestFixture]
public class InputSwitcherTests
{
    private RetroWrapper _wrapper;
    private InputSwitcher _switcher;

    [SetUp]
    public void Setup()
    {
        _wrapper = new();
        _switcher = new() { Wrapper = _wrapper };
        _switcher.SetDefaultInputDelegate((_, _, _, _) => 0);
        _switcher.ResetInputDelegate();
    }

    private short CheckInput()
    {
        return _wrapper.OnCheckInput(0, 0, 0, 0);
    }

    [Test]
    public void InputSwitcher_SwitchesDelegateAndResetsToDefault()
    {
        Assert.That(CheckInput(), Is.EqualTo(0));

        _switcher.SetInputDelegate(new("first", (_, _, _, _) => 1));
        Assert.That(CheckInput(), Is.EqualTo(1));

        _switcher.ResetInputDelegate();
        Assert.That(CheckInput(), Is.EqualTo(0));
    }

    [Test]
    public void InputSwitcher_QueuedDelegatesRunInOrder()
    {
        _switcher.SetInputDelegate(new("first", (_, _, _, _) => 1));
        _switcher.SetInputDelegate(new("second", (_, _, _, _) => 2));
        _switcher.SetInputDelegate(new("third", (_, _, _, _) => 3));
        Assert.That(CheckInput(), Is.EqualTo(1));

        _switcher.ResetInputDelegate();
        Assert.That(CheckInput(), Is.EqualTo(2));

        _switcher.ResetInputDelegate();
        Assert.That(CheckInput(), Is.EqualTo(3));

        _switcher.ResetInputDelegate();
        Assert.That(CheckInput(), Is.EqualTo(0));
    }

    [Test]
    public void InputSwitcher_IgnoresDelegateWithCurrentId()
    {
        _switcher.SetInputDelegate(new("first", (_, _, _, _) => 1));
        _switcher.SetInputDelegate(new("first", (_, _, _, _) => 2));
        Assert.That(CheckInput(), Is.EqualTo(1));

        _switcher.ResetInputDelegate();
        Assert.That(CheckInput(), Is.EqualTo(0));
    }
}

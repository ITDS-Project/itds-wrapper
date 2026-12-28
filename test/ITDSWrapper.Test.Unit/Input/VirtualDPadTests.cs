using Avalonia;
using Avalonia.Input;
using ITDSWrapper.Input;
using ITDSWrapper.ViewModels.Controls;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Input;

[TestFixture]
public class VirtualDPadTests
{
    private VirtualDPadViewModel _dpad;

    [SetUp]
    public void Setup()
    {
        _dpad = new(150, 150)
        {
            Up = new("UP", new(), 0, 0, null),
            Right = new("RIGHT", new(), 0, 0, null),
            Down = new("DOWN", new(), 0, 0, null),
            Left = new("LEFT", new(), 0, 0, null),
        };
    }

    private void Touch(int id, double x, double y)
    {
        _dpad.Update(id, new(new Pointer(id, PointerType.Touch, id == 0), new(x, y), new()));
    }

    private void AssertDirections(bool up = false, bool right = false, bool down = false, bool left = false)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_dpad.Up?.AssociatedInput?.IsSet, Is.EqualTo(up));
            Assert.That(_dpad.Right?.AssociatedInput?.IsSet, Is.EqualTo(right));
            Assert.That(_dpad.Down?.AssociatedInput?.IsSet, Is.EqualTo(down));
            Assert.That(_dpad.Left?.AssociatedInput?.IsSet, Is.EqualTo(left));
        }
    }

    [Test]
    [TestCase(75, 10, true, false, false, false)]
    [TestCase(120, 30, true, true, false, false)]
    [TestCase(140, 75, false, true, false, false)]
    [TestCase(120, 120, false, true, true, false)]
    [TestCase(75, 140, false, false, true, false)]
    [TestCase(30, 120, false, false, true, true)]
    [TestCase(10, 75, false, false, false, true)]
    [TestCase(30, 30, true, false, false, true)]
    public void VirtualDPad_PressesAllDirections(double x, double y, bool up, bool right, bool down, bool left)
    {
        Touch(0, x, y);
        AssertDirections(up, right, down, left);

        _dpad.Release(0);
        AssertDirections();
    }

    [Test]
    public void VirtualDPad_DeadZoneDoesNothing()
    {
        Touch(0, 80, 70);
        AssertDirections();
    }

    [Test]
    public void VirtualDPad_SlidingChangesDirection()
    {
        Touch(0, 75, 10);
        AssertDirections(up: true);

        Touch(0, 140, 75);
        AssertDirections(right: true);
    }

    [Test]
    public void VirtualDPad_SecondTouchTakesOverUntilReleased()
    {
        Touch(0, 75, 10);
        Touch(1, 75, 140);
        AssertDirections(down: true);

        _dpad.Release(1);
        Touch(0, 75, 10);
        AssertDirections(up: true);

        _dpad.Release(0);
        AssertDirections();
    }
}

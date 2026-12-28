using ITDSWrapper.Core;
using ITDSWrapper.Input;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Input;

[TestFixture]
public class PointerStateTests
{
    [Test]
    [TestCase(ScreenLayout.TOP_BOTTOM, 256, 384, 128, 288, true)]
    [TestCase(ScreenLayout.TOP_BOTTOM, 256, 384, 128, 96, false)]
    [TestCase(ScreenLayout.LEFT_RIGHT, 512, 192, 384, 96, true)]
    [TestCase(ScreenLayout.LEFT_RIGHT, 512, 192, 128, 96, false)]
    [TestCase(ScreenLayout.RIGHT_LEFT, 512, 192, 128, 96, true)]
    [TestCase(ScreenLayout.RIGHT_LEFT, 512, 192, 384, 96, false)]
    public void PointerState_OnlyPressesOnTouchScreen(ScreenLayout layout, double width, double height, double x,
        double y, bool pressed)
    {
        PointerState pointer = new(width, height);
        pointer.Press(x, y, layout);
        Assert.That(pointer.Pressed, Is.EqualTo(pressed));
    }

    [Test]
    public void PointerState_PressOutsideTouchScreenKeepsLastPosition()
    {
        PointerState pointer = new(256, 384);
        pointer.Press(100, 300, ScreenLayout.TOP_BOTTOM);
        pointer.Press(50, 50, ScreenLayout.TOP_BOTTOM);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pointer.Pressed, Is.False);
            Assert.That(pointer.X, Is.EqualTo(100));
            Assert.That(pointer.Y, Is.EqualTo(300));
        }
    }

    [Test]
    public void PointerState_Releases()
    {
        PointerState pointer = new(256, 384);
        pointer.Press(100, 300, ScreenLayout.TOP_BOTTOM);
        Assert.That(pointer.Pressed, Is.True);

        pointer.Release();
        Assert.That(pointer.Pressed, Is.False);
    }

    [Test]
    public void PointerState_ScalesScreenCoordinates()
    {
        PointerState pointer = new(512, 768);
        pointer.Press(128, 288, ScreenLayout.TOP_BOTTOM, true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pointer.Pressed, Is.True);
            Assert.That(pointer.X, Is.EqualTo(256));
            Assert.That(pointer.Y, Is.EqualTo(576));
        }
    }

    [Test]
    public void PointerState_ConvertsToRetroCoordinates()
    {
        PointerState pointer = new(256, 384);
        pointer.Press(128, 288, ScreenLayout.TOP_BOTTOM);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pointer.RetroX, Is.Zero.Within(1));
            Assert.That(pointer.RetroY, Is.EqualTo(short.MaxValue / 2).Within(1));
        }
    }

    [Test]
    public void PointerState_BottomRightCornerDoesNotOverflow()
    {
        PointerState pointer = new(256, 384);
        pointer.Press(256, 384, ScreenLayout.TOP_BOTTOM);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pointer.Pressed, Is.True);
            Assert.That(pointer.RetroX, Is.EqualTo(short.MaxValue));
            Assert.That(pointer.RetroY, Is.EqualTo(short.MaxValue));
        }
    }
}

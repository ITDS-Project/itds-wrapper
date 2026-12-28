using ITDSWrapper.Input;
using NUnit.Framework;

namespace ITDSWrapper.Test.Unit.Input;

[TestFixture]
public class InputDescriptionsTests
{
    [Test]
    [TestCase("Xbox Series X Controller", ControllerBrand.XBOX)]
    [TestCase("XInput Controller", ControllerBrand.XBOX)]
    [TestCase("PS4 Controller", ControllerBrand.PLAYSTATION)]
    [TestCase("DualSense Wireless Controller", ControllerBrand.PLAYSTATION)]
    [TestCase("Sony Interactive Entertainment Wireless Controller", ControllerBrand.PLAYSTATION)]
    [TestCase("Nintendo Switch Pro Controller", ControllerBrand.NINTENDO_SWITCH)]
    [TestCase("Joy-Con (L)", ControllerBrand.NINTENDO_SWITCH)]
    [TestCase("Steam Deck", ControllerBrand.STEAM_DECK)]
    [TestCase("Steam Virtual Gamepad", ControllerBrand.STEAM_DECK)]
    [TestCase("Odin Controller", ControllerBrand.AYN_THOR)]
    [TestCase("xbox 360 controller", ControllerBrand.XBOX)]
    [TestCase("8BitDo SN30", ControllerBrand.GENERIC)]
    [TestCase("", ControllerBrand.GENERIC)]
    public void InputDescriptions_MatchesControllerBrand(string name, ControllerBrand expectedBrand)
    {
        Assert.That(InputDescriptions.MatchControllerBrandByName(name), Is.EqualTo(expectedBrand));
    }

    [Test]
    [TestCase(ControllerButton.RightStickUp)]
    [TestCase(ControllerButton.RightStickRight)]
    [TestCase(ControllerButton.RightStickDown)]
    [TestCase(ControllerButton.RightStickLeft)]
    public void InputDescriptions_StickGlyphsMatchAcrossBrands(ControllerButton button)
    {
        string glyph = InputDescriptions.GetInputGlyph(ControllerBrand.GENERIC, button);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(InputDescriptions.GetInputGlyph(ControllerBrand.XBOX, button), Is.EqualTo(glyph));
            Assert.That(InputDescriptions.GetInputGlyph(ControllerBrand.PLAYSTATION, button), Is.EqualTo(glyph));
            Assert.That(InputDescriptions.GetInputGlyph(ControllerBrand.NINTENDO_SWITCH, button), Is.EqualTo(glyph));
        }
    }
}

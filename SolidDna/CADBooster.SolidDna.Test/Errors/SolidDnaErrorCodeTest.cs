using NUnit.Framework;
using System;
using System.Linq;

namespace CADBooster.SolidDna.Test.Errors;

[TestFixture]
internal class SolidDnaErrorCodeTest
{
    [Test]
    public void EveryErrorCode_HasAMessage()
    {
        // Use the names instead of the values, because values that are used twice all get the same name
        var namesWithoutMessage = Enum.GetNames(typeof(SolidDnaErrorCode)).Where(name => Localization.GetString(name).IsNullOrWhiteSpace());

        Assert.That(namesWithoutMessage, Is.Empty);
    }

    [Test]
    public void EveryErrorCode_HasAUniqueNumber()
    {
        var numbers = Enum.GetValues(typeof(SolidDnaErrorCode)).Cast<int>();

        Assert.That(numbers, Is.Unique);
    }
}

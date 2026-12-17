using NUnit.Framework;
using System;

namespace CADBooster.SolidDna.Test.Errors;

[TestFixture]
internal class SolidDnaExceptionTest
{
    [Test]
    public void Constructor_SetsMessageAndInnerExceptionOfBaseClass()
    {
        var error = new SolidDnaError { ErrorMessage = "Could not save" };
        var innerException = new InvalidOperationException("The cause");

        var solidDnaException = new SolidDnaException(error, innerException);

        // Use the base class because most code and loggers catch an Exception, not a SolidDnaException
        Exception exception = solidDnaException;
        Assert.That(exception.Message, Is.EqualTo("Could not save"));
        Assert.That(exception.InnerException, Is.SameAs(innerException));
        Assert.That(solidDnaException.InnerException, Is.SameAs(innerException));
    }

    [Test]
    public void Constructor_WithoutError_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _ = new SolidDnaException(null));
    }
}

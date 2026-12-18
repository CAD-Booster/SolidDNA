using NUnit.Framework;
using System.IO;

namespace CADBooster.SolidDna.Test.File;

[TestFixture]
internal class FileHelpersTest
{
    [Test]
    public void CodeBaseNormalized_ReturnsDllFolder()
    {
        var type = typeof(PlugInIntegration);

        var dllFolder = type.CodeBaseNormalized();

        Assert.That(Path.Combine(dllFolder, "CADBooster.SolidDna.dll"), Does.Exist);
        Assert.That(dllFolder, Does.Not.Contain("file:"));
        Assert.That(dllFolder, Does.Not.Contain("/"));
    }
}
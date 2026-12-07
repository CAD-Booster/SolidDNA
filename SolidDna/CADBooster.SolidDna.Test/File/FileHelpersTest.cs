using NUnit.Framework;

namespace CADBooster.SolidDna.Test.File;

[TestFixture]
internal class FileHelpersTest
{
#if NET8_0
    const string TargetFramework = "net8.0-windows";
#else
    const string TargetFramework = "net4.8";
#endif

    [Test]
    public void CodeBaseNormalized_ReturnsDllFolder()
    {
        var type = typeof(PlugInIntegration);

        var dllFolder = type.CodeBaseNormalized();

        Assert.That(dllFolder, Does.EndWith($"SolidDna\\CADBooster.SolidDna.Test\\bin\\Debug\\{TargetFramework}"));
        Assert.That(dllFolder, Does.Not.Contain("file:"));
        Assert.That(dllFolder, Does.Not.Contain("/"));
    }
}
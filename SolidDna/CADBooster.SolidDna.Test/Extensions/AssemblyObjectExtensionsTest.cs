using NUnit.Framework;
using System;

namespace CADBooster.SolidDna.Test;

[TestFixture]
internal class AssemblyObjectExtensionsTest
{
#if NET8_0
    const string TargetFramework = "net8.0-windows";
#else
    const string TargetFramework = "net4.8";
#endif


    [Test]
    [Obsolete("Obsolete")]
    public void AssemblyPath()
    {
        var directoryPath = new SolidDnaError().AssemblyPath();

        Assert.That(directoryPath, Does.EndWith($"SolidDna\\CADBooster.SolidDna.Test\\bin\\Debug\\{TargetFramework}"));
    }

    [Test]
    public void AssemblyDirectoryPath()
    {
        var directoryPath = new SolidDnaError().AssemblyDirectoryPath();

        Assert.That(directoryPath, Does.EndWith($"SolidDna\\CADBooster.SolidDna.Test\\bin\\Debug\\{TargetFramework}"));
    }

    [Test]
    public void AssemblyFilePath_Object()
    {
        var filePath = new SolidDnaError().AssemblyFilePath();

        Assert.That(filePath, Does.EndWith($"SolidDna\\CADBooster.SolidDna.Test\\bin\\Debug\\{TargetFramework}\\CADBooster.SolidDna.dll"));
    }

    [Test]
    public void AssemblyFilePath_Type()
    {
        var filePath = typeof(SolidDnaError).AssemblyFilePath();

        Assert.That(filePath, Does.EndWith($"SolidDna\\CADBooster.SolidDna.Test\\bin\\Debug\\{TargetFramework}\\CADBooster.SolidDna.dll"));
    }
}
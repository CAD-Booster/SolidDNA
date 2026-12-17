using NUnit.Framework;
using System;
using System.IO;

namespace CADBooster.SolidDna.Test.Extensions;

[TestFixture]
internal class AssemblyObjectExtensionsTest
{
    [Test]
    [Obsolete("Obsolete")]
    public void AssemblyPath()
    {
        var directoryPath = new SolidDnaError().AssemblyPath();

        Assert.That(Path.Combine(directoryPath, "CADBooster.SolidDna.dll"), Does.Exist);
    }

    [Test]
    public void AssemblyDirectoryPath()
    {
        var directoryPath = new SolidDnaError().AssemblyDirectoryPath();

        Assert.That(Path.Combine(directoryPath, "CADBooster.SolidDna.dll"), Does.Exist);
    }

    [Test]
    public void AssemblyFilePath_Object()
    {
        var filePath = new SolidDnaError().AssemblyFilePath();

        Assert.That(Path.GetFileName(filePath), Is.EqualTo("CADBooster.SolidDna.dll"));
        Assert.That(filePath, Does.Exist);
    }

    [Test]
    public void AssemblyFilePath_Type()
    {
        var filePath = typeof(SolidDnaError).AssemblyFilePath();

        Assert.That(Path.GetFileName(filePath), Is.EqualTo("CADBooster.SolidDna.dll"));
        Assert.That(filePath, Does.Exist);
    }
}
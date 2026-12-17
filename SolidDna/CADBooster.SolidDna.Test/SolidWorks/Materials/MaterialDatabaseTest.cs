using NUnit.Framework;
using System.IO;
using System.Linq;

namespace CADBooster.SolidDna.Test.SolidWorks.Materials;

[TestFixture]
internal class MaterialDatabaseTest
{
    private string _filePath;

    [SetUp]
    public void CreateFile()
    {
        _filePath = Path.GetTempFileName();
        System.IO.File.WriteAllText(_filePath,
            """
            <materials>
              <classification name="Steel">
                <material name="S235" description="Structural steel" />
                <material name="s235" description="Different material" />
                <material name="S355" />
              </classification>
              <classification name="Wood">
                <material name="Oak" />
              </classification>
            </materials>
            """);
    }

    [TearDown]
    public void DeleteFile() => System.IO.File.Delete(_filePath);

    [Test]
    public void Constructor_SetsProperties()
    {
        var database = new MaterialDatabase(@"C:\Materials\Custom materials.sldmat");

        Assert.That(database.Name, Is.EqualTo("Custom materials"));
        Assert.That(database.FilePath, Is.EqualTo(@"C:\Materials\Custom materials.sldmat"));
    }

    [Test]
    public void GetMaterials_ReturnsMaterialsFromAllClassifications()
    {
        var materials = new MaterialDatabase(_filePath).GetMaterials();

        Assert.That(materials.Select(x => x.DisplayName), Is.EqualTo(["S235 (Steel)", "s235 (Steel)", "S355 (Steel)", "Oak (Wood)"]));
        Assert.That(materials[0].Description, Is.EqualTo("Structural steel"));
        Assert.That(materials[0].DatabasePathOrFilename, Is.EqualTo(_filePath));
        Assert.That(materials[0].DatabaseFileFound, Is.True);
    }

    [Test]
    public void FindMaterial_PrefersExactMatchButIgnoresCase()
    {
        var database = new MaterialDatabase(_filePath);

        Assert.That(database.FindMaterial("S235").Description, Is.EqualTo("Structural steel"));
        Assert.That(database.FindMaterial("s235").Description, Is.EqualTo("Different material"));
        Assert.That(database.FindMaterial("s355").Name, Is.EqualTo("S355"));
    }

    [Test]
    public void FindMaterial_WhenNotFound_ReturnsNull()
    {
        Assert.That(new MaterialDatabase(_filePath).FindMaterial("Aluminium"), Is.Null);
    }

    [Test]
    public void GetMaterials_WhenFileIsMissing_Throws()
    {
        var database = new MaterialDatabase(@"C:\Missing.sldmat");

        var exception = Assert.Throws<SolidDnaException>(() => database.GetMaterials());

        Assert.That(exception!.SolidDnaError.ErrorCodeValue, Is.EqualTo(SolidDnaErrorCode.SolidWorksApplicationGetMaterialsFileNotFoundError));
    }

    [Test]
    public void GetMaterials_WhenFileIsCorrupt_Throws()
    {
        System.IO.File.WriteAllText(_filePath, "<materials>");

        var exception = Assert.Throws<SolidDnaException>(() => new MaterialDatabase(_filePath).GetMaterials());

        Assert.That(exception!.SolidDnaError.ErrorCodeValue, Is.EqualTo(SolidDnaErrorCode.SolidWorksApplicationGetMaterialsFileFormatError));
    }
}

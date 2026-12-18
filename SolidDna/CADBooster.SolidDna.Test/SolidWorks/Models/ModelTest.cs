using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using System;
using System.IO;

namespace CADBooster.SolidDna.Test.SolidWorks.Models;

[TestFixture]
internal class ModelTest
{
    private Mock<ISolidWorksApplication> _mockApplication;
    private Mock<ModelDoc2> _mockModelDoc;
    private Mock<ModelDocExtension> _mockExtension;
    private Mock<SelectionMgr> _mockSelectionMgr;
    private Mock<Configuration> _mockConfiguration;

    [SetUp]
    public void Setup()
    {
        // Mock the application
        _mockApplication = new Mock<ISolidWorksApplication>();
        _mockApplication.Setup(x => x.SolidWorksVersion).Returns(new SolidWorksVersion("32.0.0", "sw2024_SP00", "d240101.001", ""));
        SolidWorksEnvironment.SetApplicationForTesting(_mockApplication.Object);

        // Mock the COM objects that Model needs
        _mockModelDoc = new Mock<ModelDoc2>();
        _mockExtension = new Mock<ModelDocExtension>();
        _mockSelectionMgr = new Mock<SelectionMgr>();
        _mockConfiguration = new Mock<Configuration>();

        // Setup basic ModelDoc2 behavior
        _mockModelDoc.Setup(x => x.Extension).Returns(_mockExtension.Object);
        _mockModelDoc.Setup(x => x.ISelectionManager).Returns(_mockSelectionMgr.Object);
        _mockModelDoc.Setup(x => x.IGetActiveConfiguration()).Returns(_mockConfiguration.Object);
        _mockModelDoc.Setup(x => x.GetPathName()).Returns(@"C:\Test\Part.sldprt");
        _mockModelDoc.Setup(x => x.GetType()).Returns((int) swDocumentTypes_e.swDocPART);
        _mockModelDoc.Setup(x => x.GetConfigurationCount()).Returns(1);
        _mockModelDoc.Setup(x => x.GetConfigurationNames()).Returns(new[] { "Default" });

        // Set up the interface casts that Model uses for event handlers
        // ModelDoc2 can be cast to PartDoc, AssemblyDoc, or DrawingDoc
        _mockModelDoc.As<PartDoc>();
        _mockModelDoc.As<AssemblyDoc>();
        _mockModelDoc.As<DrawingDoc>();
    }

    [Test]
    public void Model_CannotBeMockedDirectly_BecauseMethodsAreNotVirtual()
    {
        // Model cannot be mocked directly with Moq because its methods are not virtual.
        // Users should mock IModel instead, or create a Model with a mocked ModelDoc2.

        // This works - mock the interface:
        var mockModel = new Mock<IModel>();
        mockModel.Setup(x => x.IsPart).Returns(true);
        mockModel.Setup(x => x.FilePath).Returns(@"C:\Test\Part.sldprt");

        Assert.That(mockModel.Object.IsPart, Is.True);
        Assert.That(mockModel.Object.FilePath, Is.EqualTo(@"C:\Test\Part.sldprt"));
    }

    [TestCase(swDocumentTypes_e.swDocPART, false, false, true)]
    [TestCase(swDocumentTypes_e.swDocASSEMBLY, true, false, false)]
    [TestCase(swDocumentTypes_e.swDocDRAWING, false, true, false)]
    public void Model_WhenCreatedWithPart_SetsIsPart(swDocumentTypes_e docType, bool expectAssembly, bool expectDrawing, bool expectPart)
    {
        _mockModelDoc.Setup(x => x.GetType()).Returns((int) docType);
        var model = new Model(_mockModelDoc.Object);
        Assert.That(model.IsAssembly, Is.EqualTo(expectAssembly));
        Assert.That(model.IsDrawing, Is.EqualTo(expectDrawing));
        Assert.That(model.IsPart, Is.EqualTo(expectPart));
    }

    [Test]
    public void HasBeenSaved_WhenFilePathEmpty_ReturnsFalse()
    {
        _mockModelDoc.Setup(x => x.GetPathName()).Returns(string.Empty);

        var model = new Model(_mockModelDoc.Object);

        Assert.That(model.HasBeenSaved, Is.False);
    }

    [Test]
    public void ConfigurationCount_ReturnsValueFromModelDoc()
    {
        _mockModelDoc.Setup(x => x.GetConfigurationCount()).Returns(5);

        var model = new Model(_mockModelDoc.Object);

        Assert.That(model.ConfigurationCount, Is.EqualTo(5));
    }

    [Test]
    public void ConfigurationNames_ReturnsNamesFromModelDoc()
    {
        string[] configNames = ["Default", "Config1", "Config2"];
        _mockModelDoc.Setup(x => x.GetConfigurationNames()).Returns(configNames);
        _mockModelDoc.Setup(x => x.GetType()).Returns((int) swDocumentTypes_e.swDocPART);

        var model = new Model(_mockModelDoc.Object);

        Assert.That(model.ConfigurationNames, Has.Count.EqualTo(3));
        Assert.That(model.ConfigurationNames, Contains.Item("Default"));
        Assert.That(model.ConfigurationNames, Contains.Item("Config1"));
    }

    [Test]
    public void ConfigurationNames_ForDrawing_ReturnsEmptyList()
    {
        _mockModelDoc.Setup(x => x.GetType()).Returns((int) swDocumentTypes_e.swDocDRAWING);

        var model = new Model(_mockModelDoc.Object);

        Assert.That(model.ConfigurationNames, Is.Empty);
    }

    [Test]
    public void NeedsSaving_ReturnsValueFromModelDoc()
    {
        _mockModelDoc.Setup(x => x.GetSaveFlag()).Returns(true);

        var model = new Model(_mockModelDoc.Object);

        Assert.That(model.NeedsSaving, Is.True);
    }

    [Test]
    public void Close_WhenSaved_ClosesFileByPath()
    {
        _mockModelDoc.Setup(x => x.GetTitle()).Returns("Part.sldprt");

        new Model(_mockModelDoc.Object).Close();

        _mockApplication.Verify(x => x.CloseFile(@"C:\Test\Part.sldprt"), Times.Once);
    }

    [Test]
    public void Close_WhenNeverSaved_ClosesFileByTitle()
    {
        _mockModelDoc.Setup(x => x.GetPathName()).Returns(string.Empty);
        _mockModelDoc.Setup(x => x.GetTitle()).Returns("Part1");

        new Model(_mockModelDoc.Object).Close();

        _mockApplication.Verify(x => x.CloseFile("Part1"), Times.Once);
    }

    [Test]
    public void Dependencies_IncludesDrawingsNextToModels()
    {
        using var folder = new TemporaryFolder();
        var assembly = folder.CreateFile("Assembly.sldasm");
        var assemblyDrawing = folder.CreateFile("Assembly.slddrw");
        var part = folder.CreateFile("Part.sldprt");
        var partDrawing = folder.CreateFile("Part.slddrw");
        var partWithoutDrawing = folder.CreateFile("NoDrawing.sldprt");
        SetUpDependencies(assembly, "Part", part, "NoDrawing", partWithoutDrawing);

        var dependencies = new Model(_mockModelDoc.Object).Dependencies();

        Assert.That(dependencies, Is.EquivalentTo([assembly, assemblyDrawing, part, partDrawing, partWithoutDrawing]));
    }

    [Test]
    public void Dependencies_WithoutDrawings_OnlyReturnsModels()
    {
        using var folder = new TemporaryFolder();
        var assembly = folder.CreateFile("Assembly.sldasm");
        folder.CreateFile("Assembly.slddrw");
        var part = folder.CreateFile("Part.sldprt");
        folder.CreateFile("Part.slddrw");
        SetUpDependencies(assembly, "Part", part);

        var dependencies = new Model(_mockModelDoc.Object).Dependencies(includeDrawings: false);

        Assert.That(dependencies, Is.EquivalentTo([assembly, part]));
    }

    [Test]
    public void Dependencies_ForDrawingWithUppercaseExtension_DoesNotListDrawingTwice()
    {
        using var folder = new TemporaryFolder();
        var drawing = folder.CreateFile("Part.SLDDRW");
        var part = folder.CreateFile("Part.SLDPRT");
        SetUpDependencies(drawing, "Part", part);

        var dependencies = new Model(_mockModelDoc.Object).Dependencies();

        Assert.That(dependencies, Is.EquivalentTo([drawing, part]));
    }

    [Test]
    public void Dependencies_WhenSolidWorksReturnsNull_OnlyReturnsSelf()
    {
        _mockModelDoc.Setup(x => x.GetDependencies2(true, true, false)).Returns((object) null);

        var dependencies = new Model(_mockModelDoc.Object).Dependencies();

        Assert.That(dependencies, Is.EqualTo([ @"C:\Test\Part.sldprt" ]));
    }

    [Test]
    public void GetMaterial_SearchesAllDatabasesWithSameName()
    {
        var expected = new Material { Name = "S235", DatabasePathOrFilename = @"D:\Other folder\Steel.sldmat" };
        _mockModelDoc.Setup(x => x.MaterialIdName).Returns("steel|S235");
        _mockApplication.Setup(x => x.GetMaterials(null)).Returns(
        [
            new Material { Name = "S235", DatabasePathOrFilename = @"C:\Materials\Supplier.sldmat" },
            new Material { Name = "S355", DatabasePathOrFilename = @"C:\Materials\Steel.sldmat" },
            expected,
        ]);

        var material = new Model(_mockModelDoc.Object).GetMaterial();

        Assert.That(material, Is.SameAs(expected));
    }

    [Test]
    public void GetMaterial_WhenNotFound_ReturnsNames()
    {
        _mockModelDoc.Setup(x => x.MaterialIdName).Returns("Steel|S235");
        _mockApplication.Setup(x => x.GetMaterials(null)).Returns([]);

        var material = new Model(_mockModelDoc.Object).GetMaterial();

        Assert.That(material.Name, Is.EqualTo("S235"));
        Assert.That(material.DatabasePathOrFilename, Is.EqualTo("Steel"));
        Assert.That(material.DatabaseFileFound, Is.False);
    }

    [Test]
    public void SetMaterial_SetsMaterialInSolidWorks()
    {
        var partDoc = SetupMaterialAfterSetting("S235", "steel");
        var material = new Material { Name = "S235", DatabasePathOrFilename = @"C:\Materials\Steel.sldmat" };

        new Model(_mockModelDoc.Object).SetMaterial(material, "Default");

        partDoc.Verify(x => x.SetMaterialPropertyName2("Default", @"C:\Materials\Steel.sldmat", "S235"), Times.Once);
    }

    [Test]
    public void SetMaterial_WhenMaterialDoesNotChange_Throws()
    {
        SetupMaterialAfterSetting("Old material", "Steel");
        var material = new Material { Name = "S235", DatabasePathOrFilename = "Steel", DatabaseFileFound = true };

        var exception = Assert.Throws<SolidDnaException>(() => new Model(_mockModelDoc.Object).SetMaterial(material));

        var innerException = (SolidDnaException) exception.InnerException;
        Assert.That(innerException.SolidDnaError.ErrorCodeValue, Is.EqualTo(SolidDnaErrorCode.SolidWorksModelSetMaterialNotFoundError));
        Assert.That(innerException.Message, Does.EndWith("Material 'S235' from database 'Steel'"));
    }

    [Test]
    public void SetMaterial_WhenDatabaseDoesNotChange_Throws()
    {
        // The part already has a material with the same name, but from another database
        SetupMaterialAfterSetting("S235", "Steel");
        var material = new Material { Name = "S235", DatabasePathOrFilename = @"C:\Materials\Supplier.sldmat" };

        var exception = Assert.Throws<SolidDnaException>(() => new Model(_mockModelDoc.Object).SetMaterial(material));

        Assert.That(((SolidDnaException) exception.InnerException).SolidDnaError.ErrorCodeValue, Is.EqualTo(SolidDnaErrorCode.SolidWorksModelSetMaterialNotFoundError));
    }

    [Test]
    public void SetMaterial_Null_RemovesMaterial()
    {
        var partDoc = SetupMaterialAfterSetting("", "");

        new Model(_mockModelDoc.Object).SetMaterial(null);

        partDoc.Verify(x => x.SetMaterialPropertyName2(null, "", ""), Times.Once);
    }

    [Test]
    public void SetCustomProperty_WithType_PassesTypeAndConfiguration()
    {
        var manager = new Mock<CustomPropertyManager>();
        _mockExtension.Setup(x => x.get_CustomPropertyManager("Default")).Returns(manager.Object);

        new Model(_mockModelDoc.Object).SetCustomProperty("Weight", "12.5", swCustomInfoType_e.swCustomInfoNumber, "Default");

        manager.Verify(x => x.Add3("Weight", (int) swCustomInfoType_e.swCustomInfoNumber, "12.5", (int) swCustomPropertyAddOption_e.swCustomPropertyReplaceValue), Times.Once);
    }

    [Test]
    public void ToString_ReturnsFormattedString()
    {
        _mockModelDoc.Setup(x => x.GetPathName()).Returns(@"C:\Test\Part.sldprt");
        _mockModelDoc.Setup(x => x.GetType()).Returns((int) swDocumentTypes_e.swDocPART);

        var model = new Model(_mockModelDoc.Object);

        Assert.That(model.ToString(), Is.EqualTo("Model type: Part. File path: C:\\Test\\Part.sldprt"));
    }

    [Test]
    public void ExampleBusinessLogic_WithMockedModel_WorksCorrectly()
    {
        var mockModel = new Mock<IModel>();
        mockModel.Setup(m => m.GetCustomProperty("PartNumber", null, false)).Returns("12345");
        mockModel.Setup(m => m.IsPart).Returns(true);

        var partNumber = GetPartNumber(mockModel.Object);

        Assert.That(partNumber, Is.EqualTo("12345"));
    }

    /// <summary>
    /// Example business logic method that can be tested with mocked IModel
    /// </summary>
    private static string GetPartNumber(IModel model) => !model.IsPart ? null : model.GetCustomProperty("PartNumber");

    /// <summary>
    /// Set the model path and its dependencies, which SolidWorks returns as alternating names and paths.
    /// </summary>
    private void SetUpDependencies(string modelPath, params string[] namesAndPaths)
    {
        _mockModelDoc.Setup(x => x.GetPathName()).Returns(modelPath);
        _mockModelDoc.Setup(x => x.GetDependencies2(true, true, false)).Returns(namesAndPaths);
    }

    private Mock<PartDoc> SetupMaterialAfterSetting(string materialName, string databaseName)
    {
        var partDoc = _mockModelDoc.As<PartDoc>();
        partDoc.Setup(x => x.GetMaterialPropertyName2(It.IsAny<string>(), out databaseName)).Returns(materialName);
        return partDoc;
    }

    /// <summary>
    /// A unique folder for tests that need real files. Is deleted on dispose.
    /// </summary>
    private sealed class TemporaryFolder : IDisposable
    {
        private readonly string _path = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        public string CreateFile(string fileName)
        {
            var filePath = Path.Combine(_path, fileName);
            System.IO.File.WriteAllText(filePath, string.Empty);
            return filePath;
        }

        public void Dispose() => Directory.Delete(_path, true);
    }
}
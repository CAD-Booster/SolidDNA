using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CADBooster.SolidDna.Test.SolidWorks.Application;

[TestFixture]
public class SolidWorksApplicationTest
{
    private Mock<ISolidWorksApplication> _mockApplication;

    [SetUp]
    public void Setup()
    {
        _mockApplication = new Mock<ISolidWorksApplication>();
        SolidWorksEnvironment.SetApplicationForTesting(_mockApplication.Object);
    }

    [Test]
    public void ActiveModel_WhenMocked_ReturnsNull()
    {
        // Arrange
        _mockApplication.Setup(x => x.ActiveModel).Returns((Model) null);

        // Act
        var model = SolidWorksEnvironment.IApplication.ActiveModel;

        // Assert
        Assert.That(model, Is.Null);
    }

    [Test]
    public void SolidWorksCookie()
    {
        // Arrange
        _mockApplication.Setup(x => x.SolidWorksCookie).Returns(12345);

        // Act
        var cookie = SolidWorksEnvironment.IApplication.SolidWorksCookie;

        // Assert
        Assert.That(cookie, Is.EqualTo(12345));
    }

    [Test]
    public void FileCreated_PassesModelThatStaysActive()
    {
        var sldWorks = new Mock<SldWorks>();
        sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
        sldWorks.Setup(x => x.IActiveDoc2).Returns(new Mock<ModelDoc2>().Object);
        sldWorks.Setup(x => x.GetDocumentCount()).Returns(1);
        var application = new SolidWorksApplication(sldWorks.Object, 0);

        List<string> events = [];
        Model createdModel = null;
        application.ActiveModelInformationChanged += _ => events.Add("ActiveModelInformationChanged");
        application.FileCreated += model =>
        {
            events.Add("FileCreated");
            createdModel = model;
        };

        sldWorks.Raise(x => x.FileNewNotify2 += null, null, 1, "");

        Assert.That(events, Is.EqualTo(["FileCreated", "ActiveModelInformationChanged"]));
        Assert.That(createdModel, Is.SameAs(application.ActiveModel));
        Assert.That(createdModel.UnsafeObject, Is.Not.Null);
    }

    [Test]
    public void GetMaterialDatabases_ReturnsDatabaseForEachPath()
    {
        var sldWorks = new Mock<SldWorks>();
        sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
        sldWorks.Setup(x => x.GetMaterialDatabases()).Returns((string[])[@"C:\Steel.sldmat", @"C:\Wood.sldmat"]);

        var databases = new SolidWorksApplication(sldWorks.Object, 0).GetMaterialDatabases();

        Assert.That(databases.Select(x => x.FilePath), Is.EqualTo([@"C:\Steel.sldmat", @"C:\Wood.sldmat"]));
    }

    [Test]
    public void GetMaterialDatabases_WhenSolidWorksReturnsNull_ReturnsEmptyList()
    {
        var sldWorks = new Mock<SldWorks>();
        sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
        sldWorks.Setup(x => x.GetMaterialDatabases()).Returns((object) null);

        Assert.That(new SolidWorksApplication(sldWorks.Object, 0).GetMaterialDatabases(), Is.Empty);
    }

    [Test]
    public void GetMaterials_WhenOneDatabaseIsMissing_ReturnsMaterialsFromOthers()
    {
        var databasePath = Path.GetTempFileName();
        try
        {
            System.IO.File.WriteAllText(databasePath, """<materials><classification name="Steel"><material name="S235" /></classification></materials>""");
            var sldWorks = new Mock<SldWorks>();
            sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
            sldWorks.Setup(x => x.GetMaterialDatabases()).Returns((string[])[@"C:\Missing.sldmat", databasePath]);

            var materials = new SolidWorksApplication(sldWorks.Object, 0).GetMaterials();

            Assert.That(materials.Select(x => x.DisplayName), Is.EqualTo(["S235 (Steel)"]));
        }
        finally
        {
            System.IO.File.Delete(databasePath);
        }
    }

    [Test]
    public void GetMaterials_WhenSpecifiedDatabaseIsCorrupt_Throws()
    {
        var databasePath = Path.GetTempFileName();
        try
        {
            System.IO.File.WriteAllText(databasePath, "<materials>");
            var sldWorks = new Mock<SldWorks>();
            sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
            var application = new SolidWorksApplication(sldWorks.Object, 0);

            var exception = Assert.Throws<SolidDnaException>(() => application.GetMaterials(databasePath));

            var innerException = (SolidDnaException) exception.InnerException;
            Assert.That(innerException.SolidDnaError.ErrorCodeValue, Is.EqualTo(SolidDnaErrorCode.SolidWorksApplicationGetMaterialsFileFormatError));
            Assert.That(innerException.Message, Does.Contain(databasePath));
        }
        finally
        {
            System.IO.File.Delete(databasePath);
        }
    }

    [Test]
    public void OpenDocuments_WhenSolidWorksReturnsNull_ReturnsNothing()
    {
        var sldWorks = new Mock<SldWorks>();
        sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
        sldWorks.Setup(x => x.GetDocuments()).Returns((object) null);

        Assert.That(new SolidWorksApplication(sldWorks.Object, 0).OpenDocuments(), Is.Empty);
    }

    [Test]
    public void ShowMessageBox_WhenCalled_InvokesMockMethod()
    {
        _mockApplication
            .Setup(x => x.ShowMessageBox(
                It.IsAny<string>(),
                It.IsAny<SolidWorksMessageBoxIcon>(),
                It.IsAny<SolidWorksMessageBoxButtons>()))
            .Returns(SolidWorksMessageBoxResult.Ok);

        var result = SolidWorksEnvironment.IApplication.ShowMessageBox("Test message");

        Assert.That(result, Is.EqualTo(SolidWorksMessageBoxResult.Ok));
        _mockApplication.Verify(x => x.ShowMessageBox(
            "Test message",
            SolidWorksMessageBoxIcon.Information,
            SolidWorksMessageBoxButtons.Ok), Times.Once);
    }

    [Test]
    public void ActiveModelInformationChanged_AfterClosingLastFile_FiresOnceWhenIdle()
    {
        var modelDoc = new Mock<ModelDoc2>();
        var partDoc = modelDoc.As<PartDoc>();
        modelDoc.Setup(x => x.GetType()).Returns((int) ModelType.Part);
        var sldWorks = new Mock<SldWorks>();
        sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
        sldWorks.Setup(x => x.IActiveDoc2).Returns(modelDoc.Object);
        sldWorks.Setup(x => x.GetDocumentCount()).Returns(1);
        var application = new SolidWorksApplication(sldWorks.Object, 0);

        List<Model> activeModels = [];
        application.ActiveModelInformationChanged += activeModels.Add;

        partDoc.Raise(x => x.DestroyNotify += null);
        sldWorks.Setup(x => x.IActiveDoc2).Returns((ModelDoc2) null);
        Assert.That(activeModels, Is.Empty);

        sldWorks.Raise(x => x.OnIdleNotify += null);
        sldWorks.Raise(x => x.OnIdleNotify += null);
        Assert.That(activeModels, Is.EqualTo([(Model) null]));
        Assert.That(application.ActiveModel, Is.Null);
    }

    [Test]
    public void Dispose_StopsListeningToSolidWorks()
    {
        var sldWorks = new Mock<SldWorks>();
        sldWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
        var application = new SolidWorksApplication(sldWorks.Object, 0);
        var idleCount = 0;
        application.Idle += () => idleCount++;

        // Make sure we receive events before disposing
        sldWorks.Raise(x => x.OnIdleNotify += null);
        Assert.That(idleCount, Is.EqualTo(1));

        application.Dispose();

        sldWorks.Raise(x => x.OnIdleNotify += null);
        Assert.That(idleCount, Is.EqualTo(1));
        sldWorks.VerifyRemove(x => x.ActiveModelDocChangeNotify -= It.IsAny<DSldWorksEvents_ActiveModelDocChangeNotifyEventHandler>(), Times.Once);
        sldWorks.VerifyRemove(x => x.DestroyNotify -= It.IsAny<DSldWorksEvents_DestroyNotifyEventHandler>(), Times.Once);
        sldWorks.VerifyRemove(x => x.FileOpenPostNotify -= It.IsAny<DSldWorksEvents_FileOpenPostNotifyEventHandler>(), Times.Once);
        sldWorks.VerifyRemove(x => x.FileNewNotify2 -= It.IsAny<DSldWorksEvents_FileNewNotify2EventHandler>(), Times.Once);
        sldWorks.VerifyRemove(x => x.OnIdleNotify -= It.IsAny<DSldWorksEvents_OnIdleNotifyEventHandler>(), Times.Once);
    }
}
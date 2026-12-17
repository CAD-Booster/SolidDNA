using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;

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
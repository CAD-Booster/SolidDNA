using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;
using System;
using System.Collections.Generic;

namespace CADBooster.SolidDna.Test.SolidWorks.Integration.AddIn;

[TestFixture]
internal class SolidAddInTest
{
    private Mock<SldWorks> _mockSolidWorks;

    [SetUp]
    public void Setup()
    {
        _mockSolidWorks = new Mock<SldWorks>();
        _mockSolidWorks.Setup(x => x.RevisionNumber()).Returns("32.0.0");
    }

    [TearDown]
    public void TearDown() => AddInIntegration.TearDown(); // Other tests can't mock the application while this is set

    [Test]
    public void ConnectToSW_WhenStartupFails_CleansUp()
    {
        var addIn = new FailingAddIn();

        var isLoaded = addIn.ConnectToSW(_mockSolidWorks.Object, 1);

        Assert.That(isLoaded, Is.False);
        // The add-in can inform the user first, then it has to clean up
        Assert.That(addIn.ReceivedCallbacks, Is.EqualTo(["StartupFailed: Test", "Disconnected"]));
        AssertIsCleanedUp(addIn);
    }

    [Test]
    public void ConnectToSW_WhenStartupAndDisconnectingFail_StillCleansUp()
    {
        var addIn = new FailingAddIn();
        addIn.DisconnectedFromSolidWorks += () => throw new InvalidOperationException("Disconnecting failed");

        var isLoaded = addIn.ConnectToSW(_mockSolidWorks.Object, 1);

        Assert.That(isLoaded, Is.False);
        AssertIsCleanedUp(addIn);
    }

    private static void AssertIsCleanedUp(SolidAddIn addIn)
    {
        Assert.That(AddInIntegration.GetAddInWithType(addIn.GetType()), Is.Null);
        Assert.That(AddInIntegration.SolidWorks, Is.Null);
        Assert.That(addIn.CommandManager, Is.Null);
    }

    /// <summary>
    /// An add-in that always throws an exception while starting up.
    /// </summary>
    private class FailingAddIn : SolidAddIn
    {
        /// <summary>
        /// The callbacks that this add-in received from SolidDNA, in order.
        /// </summary>
        public List<string> ReceivedCallbacks { get; } = [];

        public FailingAddIn()
        {
            // Don't search all DLLs for plug-ins
            PlugInIntegration.AutoDiscoverPlugins = false;
            DisconnectedFromSolidWorks += () => ReceivedCallbacks.Add("Disconnected");
        }

        public override void ApplicationStartup() => throw new InvalidOperationException("Test");

        public override void PreConnectToSolidWorks() { }

        public override void PreLoadPlugIns() { }

        public override void StartupFailed(Exception exception) => ReceivedCallbacks.Add($"StartupFailed: {exception.Message}");
    }
}

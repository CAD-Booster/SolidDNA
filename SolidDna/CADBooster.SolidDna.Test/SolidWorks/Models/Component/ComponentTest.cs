using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;
using System.Linq;

namespace CADBooster.SolidDna.Test.SolidWorks.Models.Component;

[TestFixture]
internal class ComponentTest
{
    [Test]
    public void Constructor_Null_DoesNotThrow()
    {
        var component = new SolidDna.Component(null);

        Assert.That(component, Is.Not.Null);
        Assert.That(component.UnsafeObject, Is.Null);
    }

    [Test]
    public void Constructor_WithComponent_Sets()
    {
        var component2 = new Mock<Component2>();
        component2.Setup(c => c.Name2).Returns("Test/part-1@Assembly1.sldasm");

        var component = new SolidDna.Component(component2.Object);

        Assert.That(component.UnsafeObject, Is.Not.Null);
        Assert.That(component.Name, Is.EqualTo("Test/part-1@Assembly1.sldasm"));
        Assert.That(component.CleanName, Is.EqualTo("part"));
    }

    [TestCase("Part1-1")] // top-level component
    [TestCase("SubAssemblyName-1/Part1-1")] // part in sub-assembly
    [TestCase("HighLevelAssembly-33/LowLevelAssemblyName-123/Part1-1337")] // part in sub-assembly
    [TestCase("Part1^MainAssembly-1")] // virtual top-level component
    [TestCase("HighLevelAssembly-33/Part1^LowLevelAssembly-1")] // virtual top-level component
    public void CleanName(string fullName)
    {
        var component2 = new Mock<Component2>();
        component2.Setup(c => c.Name2).Returns(fullName);

        var component = new SolidDna.Component(component2.Object);

        Assert.That(component.UnsafeObject, Is.Not.Null);
        Assert.That(component.Name, Is.EqualTo(fullName));
        Assert.That(component.CleanName, Is.EqualTo("Part1"));
    }

    [Test]
    public void Equals_Null_ReturnsFalse()
    {
        var component = CreateComponent("Bolt-1", @"C:\Parts\Bolt.SLDPRT", "Default");

        Assert.That(component.Equals((SolidDna.Component) null), Is.False);
        Assert.That(component.Equals((object) null), Is.False);
    }

    [TestCase("Bolt-1", @"C:\Parts\Bolt.SLDPRT", "Default")]
    [TestCase("bolt-1", @"C:\Parts\Bolt.SLDPRT", "Default")] // name with different casing
    [TestCase("Bolt-1", @"c:\parts\bolt.sldprt", "Default")] // path with different casing
    [TestCase("Bolt-1", @"C:\Parts\Bolt.SLDPRT", "default")] // configuration with different casing
    public void Equals_SameComponent_IsEqualWithSameHashCode(string name, string filePath, string configurationName)
    {
        var component0 = CreateComponent("Bolt-1", @"C:\Parts\Bolt.SLDPRT", "Default");
        var component1 = CreateComponent(name, filePath, configurationName);

        Assert.That(component0.Equals(component1), Is.True);
        Assert.That(component0.GetHashCode(), Is.EqualTo(component1.GetHashCode()));
    }

    [TestCase("Bolt-2", @"C:\Parts\Bolt.SLDPRT", "Default")] // other instance
    [TestCase("Bolt-1", @"C:\Other\Bolt.SLDPRT", "Default")] // other file
    [TestCase("Bolt-1", @"C:\Parts\Bolt.SLDPRT", "Long")] // other configuration
    public void Equals_DifferentComponent_IsNotEqual(string name, string filePath, string configurationName)
    {
        var component0 = CreateComponent("Bolt-1", @"C:\Parts\Bolt.SLDPRT", "Default");
        var component1 = CreateComponent(name, filePath, configurationName);

        Assert.That(component0.Equals(component1), Is.False);
    }

    [Test]
    public void Equals_WithoutValues_DoesNotThrow()
    {
        var component0 = CreateComponent(null, null, null);
        var component1 = CreateComponent(null, null, null);

        Assert.That(component0.Equals(component1), Is.True);
        Assert.That(component0.GetHashCode(), Is.EqualTo(component1.GetHashCode()));
    }

    [Test]
    public void GetMates()
    {
        var mate0 = new Mock<IMate2>();
        var mate1 = new Mock<IMateInPlace>();
        var component2 = new Mock<Component2>();
        component2.Setup(x => x.GetMates()).Returns(new object[] { mate0.Object, mate1.Object });
        var component = new SolidDna.Component(component2.Object);

        var mates = component.GetMates();

        Assert.That(mates.Count(), Is.EqualTo(1));
        Assert.That(mates, Has.Exactly(1).InstanceOf<FeatureMate>());
        Assert.That(mates, Has.Exactly(0).InstanceOf<FeatureInPlaceMate>());
        Assert.That(mates.First().UnsafeObject, Is.InstanceOf<IMate2>());
    }

    [Test]
    public void GetInPlaceMates()
    {
        var mate0 = new Mock<IMate2>();
        var mate1 = new Mock<IMateInPlace>();
        var component2 = new Mock<Component2>();
        component2.Setup(x => x.GetMates()).Returns(new object[] { mate0.Object, mate1.Object });
        var component = new SolidDna.Component(component2.Object);

        var mates = component.GetInPlaceMates();
        
        Assert.That(mates.Count(), Is.EqualTo(1));
        Assert.That(mates, Has.Exactly(0).InstanceOf<FeatureMate>());
        Assert.That(mates, Has.Exactly(1).InstanceOf<FeatureInPlaceMate>());
        Assert.That(mates.First().UnsafeObject, Is.InstanceOf<IMateInPlace>());
    }

    private static SolidDna.Component CreateComponent(string name, string filePath, string configurationName)
    {
        var component2 = new Mock<Component2>();
        component2.Setup(x => x.Name2).Returns(name);
        component2.Setup(x => x.GetPathName()).Returns(filePath);
        component2.Setup(x => x.ReferencedConfiguration).Returns(configurationName);
        return new SolidDna.Component(component2.Object);
    }
}
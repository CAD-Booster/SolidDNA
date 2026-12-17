using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;

namespace CADBooster.SolidDna.Test.SolidWorks.Models.Feature;

[TestFixture]
internal class FeatureSketchTest
{
    [Test]
    public void EmptySketch_HasNoPointsAndSegments()
    {
        var sketch = new Mock<ISketch>();
        sketch.Setup(x => x.GetSketchPoints2()).Returns((object) null);
        sketch.Setup(x => x.GetSketchSegments()).Returns((object) null);

        var featureSketch = new FeatureSketch(sketch.Object);

        Assert.That(featureSketch.GetSketchPoints(), Is.Empty);
        Assert.That(featureSketch.GetSketchSegments(), Is.Empty);
    }
}

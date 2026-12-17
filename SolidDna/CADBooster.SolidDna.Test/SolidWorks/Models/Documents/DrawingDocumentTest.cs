using Moq;
using NUnit.Framework;
using SolidWorks.Interop.sldworks;

namespace CADBooster.SolidDna.Test.SolidWorks.Models.Documents;

[TestFixture]
internal class DrawingDocumentTest
{
    [TestCase(false, "A,0.5,-0.25,1")]
    [TestCase(true, "B,0.5,-0.25,1")]
    [SetCulture("nl-NL")] // Uses a comma as decimal separator
    public void AddLineStyle_WithCommaAsDecimalSeparator_UsesDots(bool boldLineEnds, string expectedSegments)
    {
        var drawingDoc = new Mock<DrawingDoc>();
        drawingDoc.Setup(x => x.AddLineStyle("Dashed", expectedSegments)).Returns(true);

        var success = new DrawingDocument(drawingDoc.Object).AddLineStyle("Dashed", boldLineEnds, 0.5, -0.25, 1);

        Assert.That(success, Is.True);
        drawingDoc.Verify(x => x.AddLineStyle("Dashed", expectedSegments), Times.Once);
    }
}

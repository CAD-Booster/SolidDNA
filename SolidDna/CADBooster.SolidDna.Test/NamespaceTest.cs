using System.Linq;
using NUnit.Framework;

namespace CADBooster.SolidDna.Test;

[TestFixture]
internal class NamespaceTest
{
    [Test]
    public void PublicTypes_AllUseRootNamespace()
    {
        var assembly = typeof(Model).Assembly;
        var rootNamespace = assembly.GetName().Name;

        var typesInOtherNamespaces = assembly.GetExportedTypes()
            .Where(type => type.Namespace != rootNamespace)
            .Select(type => type.FullName)
            .ToList();

        Assert.That(typesInOtherNamespaces, Is.Empty);
    }
}

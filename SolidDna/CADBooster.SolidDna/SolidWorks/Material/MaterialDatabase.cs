using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace CADBooster.SolidDna;

/// <summary>
/// A SolidWorks material database file (.sldmat).
/// The file is only read when you get or find materials, and is read again every time.
/// </summary>
public class MaterialDatabase
{
    #region Public Properties

    /// <summary>
    /// The full path to the database file
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// The file name without extension. Parts use this name to refer to the database.
    /// Is not always unique, because databases in different folders can have the same file name.
    /// </summary>
    public string Name => Path.GetFileNameWithoutExtension(FilePath);

    #endregion

    #region Constructor

    /// <summary>
    /// Create a material database from a file path. Does not read the file yet.
    /// </summary>
    /// <param name="filePath">The full path to the database file</param>
    public MaterialDatabase(string filePath)
    {
        FilePath = filePath;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Find a material by its name. Prefers an exact match and ignores casing when there is none.
    /// Throws when the file does not exist or cannot be read.
    /// </summary>
    /// <param name="materialName">The name of the material</param>
    /// <returns>The material, or null when it is not in this database</returns>
    /// <exception cref="SolidDnaException"></exception>
    public Material FindMaterial(string materialName) => FindMaterial(GetMaterials(), materialName);

    /// <summary>
    /// Find a material by its name in a list of materials. Prefers an exact match and ignores casing when there is none.
    /// SolidWorks is case-sensitive when setting a material, so a database can contain both 'Steel' and 'steel'. Todo this seems like a bug, so I reported it.
    /// </summary>
    /// <param name="materials">The materials to search</param>
    /// <param name="materialName">The name of the material</param>
    /// <returns>The material, or null when it is not in the list</returns>
    internal static Material FindMaterial(List<Material> materials, string materialName) =>
        materials.FirstOrDefault(x => x.Name == materialName) ??
        materials.FirstOrDefault(x => string.Equals(x.Name, materialName, StringComparison.InvariantCultureIgnoreCase));

    /// <summary>
    /// Read all materials from the file. Throws when the file does not exist or cannot be read.
    /// </summary>
    /// <returns>All materials in the database, or an empty list when there are none</returns>
    /// <exception cref="SolidDnaException"></exception>
    public List<Material> GetMaterials()
    {
        // First make sure the file exists
        if (!File.Exists(FilePath))
            throw new SolidDnaException(SolidDnaErrors.CreateError(SolidDnaErrorTypeCode.SolidWorksApplication, SolidDnaErrorCode.SolidWorksApplicationGetMaterialsFileNotFoundError, FilePath));

        try
        {
            // The file should be an XML document, so attempt to read that
            using var stream = File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var document = XDocument.Load(stream);

            // The materials are grouped by classification, for example Steel or Wood
            return document.Root!.Elements("classification").SelectMany(GetMaterialsFromClassification).ToList();
        }
        catch (Exception e)
        {
            // If we crashed for any reason during reading, wrap in SolidDna exception
            throw new SolidDnaException(SolidDnaErrors.CreateError(SolidDnaErrorTypeCode.SolidWorksApplication, SolidDnaErrorCode.SolidWorksApplicationGetMaterialsFileFormatError, FilePath), e);
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Get all materials from a single classification element.
    /// </summary>
    /// <param name="classification">The XML element that contains the materials</param>
    /// <returns></returns>
    private IEnumerable<Material> GetMaterialsFromClassification(XElement classification) =>
        classification.Elements("material").Select(material => new Material
        {
            DatabasePathOrFilename = FilePath,
            DatabaseFileFound = true,
            Classification = classification.Attribute("name")?.Value,
            Name = material.Attribute("name")?.Value,
            Description = material.Attribute("description")?.Value,
        });

    #endregion

    #region ToString

    /// <summary>
    /// Returns a user-friendly string with the name and path of the database.
    /// </summary>
    /// <returns></returns>
    public override string ToString() => $"Material database {Name} [{FilePath}]";

    #endregion
}

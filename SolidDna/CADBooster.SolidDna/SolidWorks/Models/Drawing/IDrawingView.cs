using SolidWorks.Interop.sldworks;
using System;

namespace CADBooster.SolidDna;

/// <summary>
/// Interface for a SolidWorks drawing view.
/// Enables mocking for unit testing code that consumes drawing views.
/// </summary>
public interface IDrawingView : IDisposable
{
    #region Properties

    /// <summary>
    /// The drawing view type.
    /// </summary>
    DrawingViewType ViewType { get; }

    /// <summary>
    /// The name of the view.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// The X position of the view origin with respect to the drawing sheet origin.
    /// </summary>
    double PositionX { get; }

    /// <summary>
    /// The Y position of the view origin with respect to the drawing sheet origin.
    /// </summary>
    double PositionY { get; }

    /// <summary>
    /// The bounding box of the view.
    /// </summary>
    BoundingBox BoundingBox { get; }

    /// <summary>
    /// The raw underlying COM object.
    /// WARNING: Use with caution. You must handle all disposal from this point on.
    /// </summary>
    View UnsafeObject { get; }

    #endregion

    #region Methods

    /// <summary>
    /// Convert an entity that you got from a Model to a drawing view context.
    /// According to the docs, this works for every type that has a persistent ID, but it does not seem to work for configurations and display dimensions.
    /// Works for entities: geometry, features and sketches.
    /// </summary>
    /// <typeparam name="TObjectType">Input and output type of the object.</typeparam>
    /// <param name="modelContextObject">The object from model context that must be converted to drawing view context.</param>
    /// <returns>The object converted to the drawing view context, or null when it fails.</returns>
    TObjectType GetObjectInViewContext<TObjectType>(TObjectType modelContextObject) where TObjectType : class;

    #endregion
}
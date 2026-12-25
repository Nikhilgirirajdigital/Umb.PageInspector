using System;
using Umb.PageInspector.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Orchestrates all analyzers to produce a complete page inspection result.
/// </summary>
public interface IPageInspectorService
{
	/// <summary>
	/// Performs a complete page inspection for the given content key.
	/// </summary>
	/// <param name="contentKey">The GUID key of the content item to inspect.</param>
	/// <returns>The complete page inspection result.</returns>
	PageInspectionResult Inspect(Guid contentKey);
}

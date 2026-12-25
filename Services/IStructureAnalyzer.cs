using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes the structure of a content item (properties, block lists, nested blocks).
/// </summary>
public interface IStructureAnalyzer
{
	/// <summary>
	/// Builds a tree representation of the content item's structure.
	/// </summary>
	/// <param name="content">The content item to analyze.</param>
	/// <returns>The root structure node.</returns>
	PageStructureNode Analyze(IContent content);
}

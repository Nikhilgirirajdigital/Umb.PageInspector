using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes SEO-related properties using configurable aliases.
/// </summary>
public interface ISeoAnalyzer
{
	/// <summary>
	/// Checks for configured SEO properties (title, description).
	/// </summary>
	/// <param name="content">The content item to analyze.</param>
	/// <returns>The SEO inspection result.</returns>
	SeoInspectionResult Analyze(IContent content);
}

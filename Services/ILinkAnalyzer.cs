using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes links found in content properties.
/// </summary>
public interface ILinkAnalyzer
{
	/// <summary>
	/// Detects and validates links in the content item.
	/// </summary>
	/// <param name="content">The content item to analyze.</param>
	/// <returns>The link inspection result.</returns>
	LinkInspectionResult Analyze(IContent content);
}

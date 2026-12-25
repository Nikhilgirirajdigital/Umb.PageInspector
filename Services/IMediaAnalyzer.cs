using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes media references and checks for missing alt text.
/// </summary>
public interface IMediaAnalyzer
{
	/// <summary>
	/// Finds media references and checks alt text.
	/// </summary>
	/// <param name="content">The content item to analyze.</param>
	/// <returns>The media inspection result.</returns>
	MediaInspectionResult Analyze(IContent content);
}

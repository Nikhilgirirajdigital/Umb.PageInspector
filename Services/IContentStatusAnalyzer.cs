using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes content status (published state, required/optional field validation).
/// </summary>
public interface IContentStatusAnalyzer
{
	/// <summary>
	/// Checks the content status including published state and field validation.
	/// </summary>
	/// <param name="content">The content item to analyze.</param>
	/// <returns>The content status result.</returns>
	ContentStatusResult Analyze(IContent content);
}

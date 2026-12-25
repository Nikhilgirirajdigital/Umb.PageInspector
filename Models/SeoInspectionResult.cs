using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Result of SEO inspection (title, description checks).
/// </summary>
public class SeoInspectionResult
{
	/// <summary>Gets or sets the list of SEO issues.</summary>
	public List<InspectionIssue> Issues { get; set; } = new List<InspectionIssue>();

	/// <summary>Gets or sets whether an SEO title was found.</summary>
	public bool HasTitle { get; set; }

	/// <summary>Gets or sets whether a meta description was found.</summary>
	public bool HasDescription { get; set; }
}

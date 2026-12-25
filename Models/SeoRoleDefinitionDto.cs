using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Definition of a single SEO role for UI presentation.
/// </summary>
public class SeoRoleDefinitionDto
{
	/// <summary>Gets or sets the unique role key (e.g. "seoTitle", "metaDescription").</summary>
	public string Key { get; set; } = string.Empty;

	/// <summary>Gets or sets the human-readable label.</summary>
	public string Label { get; set; } = string.Empty;

	/// <summary>Gets or sets the description/help text for this SEO role.</summary>
	public string Description { get; set; } = string.Empty;

	public string Category { get; set; } = "General";

	/// <summary>Gets or sets candidate alias names for auto-matching.</summary>
	public List<string> SuggestedAliases { get; set; } = new List<string>();
}

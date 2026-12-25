using System.Collections.Generic;

namespace Umb.PageInspector.Configuration;

/// <summary>
/// SEO-related configuration options.
/// </summary>
public class SeoOptions
{
	/// <summary>
	/// Gets or sets the property aliases to check for SEO title.
	/// </summary>
	public List<string> TitleAliases { get; set; } = new List<string> { "seoTitle", "metaTitle" };

	/// <summary>
	/// Gets or sets the property aliases to check for meta description.
	/// </summary>
	public List<string> DescriptionAliases { get; set; } = new List<string> { "metaDescription", "seoDescription" };
}

using System;
using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Configuration for the central SEO Composition and its property mappings.
/// </summary>
public class SeoCompositionConfig
{
	/// <summary>Gets or sets the alias of the selected SEO Composition.</summary>
	public string CompositionAlias { get; set; } = string.Empty;

	/// <summary>Gets or sets the name of the selected SEO Composition.</summary>
	public string? CompositionName { get; set; }

	/// <summary>
	/// Gets or sets the mapping between SEO role keys and property aliases.
	/// Key: SEO Role (e.g. "seoTitle", "metaDescription", "ogImage")
	/// Value: Property Alias on the Composition (e.g. "title", "description", "image")
	/// </summary>
	public Dictionary<string, string> Mappings { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

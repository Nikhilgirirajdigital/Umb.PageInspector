using System.Collections.Generic;

namespace Umb.PageInspector.Configuration;

/// <summary>
/// Media-related configuration options.
/// </summary>
public class MediaOptions
{
	/// <summary>
	/// Gets or sets the property aliases to check for image alt text.
	/// </summary>
	public List<string> AltTextAliases { get; set; } = new List<string> { "altText", "alt" };
}

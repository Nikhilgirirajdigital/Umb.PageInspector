namespace Umb.PageInspector.Configuration;

/// <summary>
/// Strongly typed configuration options for the Page Inspector package.
/// Bound to the "Umbraco:PageInspector" section in appsettings.json.
/// </summary>
public class PageInspectorOptions
{
	/// <summary>
	/// Configuration section name in appsettings.json.
	/// </summary>
	public const string SectionName = "Umbraco:PageInspector";

	/// <summary>Gets or sets the SEO configuration options.</summary>
	public SeoOptions Seo { get; set; } = new SeoOptions();

	/// <summary>Gets or sets the media configuration options.</summary>
	public MediaOptions Media { get; set; } = new MediaOptions();

	/// <summary>Gets or sets whether link checks are enabled.</summary>
	public bool EnableLinkChecks { get; set; } = true;

	/// <summary>Gets or sets whether external link validation is enabled. Default is false.</summary>
	public bool ValidateExternalLinks { get; set; }

	/// <summary>
	/// Gets or sets whether map coordinates without a place name are sent to OpenStreetMap Nominatim
	/// to look the name up. Off by default, so no content leaves the site unless this is enabled.
	/// </summary>
	public bool EnableLocationLookup { get; set; }

	/// <summary>Gets or sets the maximum recursion depth for structure analysis. Default is 20.</summary>
	public int MaxStructureDepth { get; set; } = 20;
}

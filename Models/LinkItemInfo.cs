namespace Umb.PageInspector.Models;

/// <summary>
/// Information about a link found during inspection.
/// </summary>
public class LinkItemInfo
{
	/// <summary>Gets or sets the link display name or text.</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Gets or sets the link URL.</summary>
	public string? Url { get; set; }

	/// <summary>Gets or sets the link type (e.g., "Internal", "External", "Media").</summary>
	public string? LinkType { get; set; }

	/// <summary>Gets or sets whether the link target appears valid.</summary>
	public bool IsValid { get; set; } = true;

	/// <summary>Gets or sets the property display name where this link was found.</summary>
	public string? FoundInProperty { get; set; }

	/// <summary>Gets or sets the property alias where this link was found.</summary>
	public string? PropertyAlias { get; set; }

	/// <summary>Gets or sets the tab name where this link was found.</summary>
	public string? TabName { get; set; }
}

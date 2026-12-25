namespace Umb.PageInspector.Models;

/// <summary>
/// Property information for dropdown selection in the SEO Configuration dashboard.
/// </summary>
public class PropertyMetadataDto
{
	/// <summary>Gets or sets the property alias.</summary>
	public string Alias { get; set; } = string.Empty;

	/// <summary>Gets or sets the property name.</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Gets or sets the property editor alias.</summary>
	public string? EditorAlias { get; set; }

	/// <summary>Gets or sets the tab/group name.</summary>
	public string? GroupName { get; set; }
}

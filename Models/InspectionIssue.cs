namespace Umb.PageInspector.Models;

/// <summary>
/// Represents a single inspection finding with a stable code, message, and severity.
/// </summary>
public class InspectionIssue
{
	/// <summary>Gets or sets the severity of this issue.</summary>
	public InspectionSeverity Severity { get; set; }

	/// <summary>
	/// Gets or sets a stable issue code (e.g., SEO_TITLE_MISSING, IMAGE_ALT_MISSING).
	/// </summary>
	public string Code { get; set; } = string.Empty;

	/// <summary>Gets or sets the human-readable message.</summary>
	public string Message { get; set; } = string.Empty;

	/// <summary>Gets or sets the property alias related to this issue, if applicable.</summary>
	public string? PropertyAlias { get; set; }

	/// <summary>Gets or sets the property display name related to this issue, if applicable.</summary>
	public string? PropertyName { get; set; }

	/// <summary>Gets or sets the tab name where this property lives, if applicable.</summary>
	public string? TabName { get; set; }
}

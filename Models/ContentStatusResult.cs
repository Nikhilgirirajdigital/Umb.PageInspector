using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Result of content status analysis (published state, field validation).
/// </summary>
public class ContentStatusResult
{
	/// <summary>Gets or sets the list of content status issues.</summary>
	public List<InspectionIssue> Issues { get; set; } = new List<InspectionIssue>();

	/// <summary>Gets or sets the total number of properties inspected.</summary>
	public int TotalProperties { get; set; }

	/// <summary>Gets or sets the number of required properties that are empty.</summary>
	public int EmptyRequiredProperties { get; set; }

	/// <summary>Gets or sets the number of optional properties that are empty.</summary>
	public int EmptyOptionalProperties { get; set; }
}

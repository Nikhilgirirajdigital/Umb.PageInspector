using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Result of link inspection.
/// </summary>
public class LinkInspectionResult
{
	/// <summary>Gets or sets the list of link issues.</summary>
	public List<InspectionIssue> Issues { get; set; } = new List<InspectionIssue>();

	/// <summary>Gets or sets the total number of links found.</summary>
	public int TotalLinks { get; set; }

	/// <summary>Gets or sets the number of invalid links detected.</summary>
	public int InvalidLinks { get; set; }

	/// <summary>Gets or sets detailed information about each link found.</summary>
	public List<LinkItemInfo> LinkItems { get; set; } = new List<LinkItemInfo>();
}

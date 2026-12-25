using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Result of media inspection (image detection, trashed/missing checks, file health).
/// </summary>
public class MediaInspectionResult
{
	/// <summary>Gets or sets the list of media issues.</summary>
	public List<InspectionIssue> Issues { get; set; } = new List<InspectionIssue>();

	/// <summary>Gets or sets the total number of images found.</summary>
	public int TotalImages { get; set; }

	/// <summary>Gets or sets the number of trashed images in recycle bin.</summary>
	public int TrashedImages { get; set; }

	/// <summary>Gets or sets the number of missing/deleted media references.</summary>
	public int MissingImages { get; set; }

	/// <summary>Gets or sets detailed information about each media item found.</summary>
	public List<MediaItemInfo> MediaItems { get; set; } = new List<MediaItemInfo>();
}

using System;

namespace Umb.PageInspector.Models;

/// <summary>
/// Information about a media item found during inspection.
/// </summary>
public class MediaItemInfo
{
	/// <summary>Gets or sets the media name.</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Gets or sets the media key (GUID).</summary>
	public Guid? Key { get; set; }

	/// <summary>Gets or sets the file extension.</summary>
	public string? Extension { get; set; }

	/// <summary>Gets or sets whether the media is in the Recycle Bin.</summary>
	public bool IsTrashed { get; set; }

	/// <summary>Gets or sets whether the media reference is missing/deleted.</summary>
	public bool IsMissing { get; set; }

	/// <summary>Gets or sets the media health status ("Available", "Trashed", "Missing", "NoFile").</summary>
	public string Status { get; set; } = "Available";

	/// <summary>Gets or sets the file size in bytes if known.</summary>
	public long? FileSizeBytes { get; set; }

	/// <summary>Gets or sets image width in pixels if known.</summary>
	public int? Width { get; set; }

	/// <summary>Gets or sets image height in pixels if known.</summary>
	public int? Height { get; set; }

	/// <summary>Gets or sets the property display name where this media was found.</summary>
	public string? FoundInProperty { get; set; }

	/// <summary>Gets or sets the property alias where this media was found.</summary>
	public string? PropertyAlias { get; set; }

	/// <summary>Gets or sets the tab name where this media was found.</summary>
	public string? TabName { get; set; }
}

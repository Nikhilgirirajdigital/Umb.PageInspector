using System;

namespace Umb.PageInspector.Models;

/// <summary>
/// Basic information about the inspected content page.
/// </summary>
public class PageInfo
{
	/// <summary>Gets or sets the content key (GUID).</summary>
	public Guid Key { get; set; }

	/// <summary>Gets or sets the content integer ID.</summary>
	public int Id { get; set; }

	/// <summary>Gets or sets the content item name.</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Gets or sets the document type alias.</summary>
	public string DocumentType { get; set; } = string.Empty;

	/// <summary>Gets or sets whether the content is published.</summary>
	public bool Published { get; set; }

	/// <summary>Gets or sets the creation date.</summary>
	public DateTime CreatedDate { get; set; }

	/// <summary>Gets or sets the last update date.</summary>
	public DateTime UpdatedDate { get; set; }
}

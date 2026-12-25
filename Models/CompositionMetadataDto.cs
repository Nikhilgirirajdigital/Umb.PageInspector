using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Composition metadata DTO returned to the dashboard for selection.
/// </summary>
public class CompositionMetadataDto
{
	/// <summary>Gets or sets the Composition alias.</summary>
	public string Alias { get; set; } = string.Empty;

	/// <summary>Gets or sets the Composition name.</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Gets or sets the Composition icon.</summary>
	public string? Icon { get; set; }

	/// <summary>Gets or sets whether this content type is explicitly flagged as an Element Type.</summary>
	public bool IsElement { get; set; }

	/// <summary>Gets or sets the list of properties available on this Composition.</summary>
	public List<PropertyMetadataDto> Properties { get; set; } = new List<PropertyMetadataDto>();

	/// <summary>Gets or sets the names of Document Types currently using this Composition.</summary>
	public List<string> UsedInDocumentTypes { get; set; } = new List<string>();
}

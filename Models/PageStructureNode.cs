using System.Collections.Generic;

namespace Umb.PageInspector.Models;

/// <summary>
/// Represents a node in the page structure tree.
/// </summary>
public class PageStructureNode
{
	/// <summary>Gets or sets the display name of this node.</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the node type (e.g., "Group", "Property", "BlockList", "BlockGrid", "Block", "Media", "RichText", "Boolean", "Root").
	/// </summary>
	public string NodeType { get; set; } = string.Empty;

	/// <summary>Gets or sets the property alias, if this node represents a property.</summary>
	public string? PropertyAlias { get; set; }

	/// <summary>Gets or sets the property group name.</summary>
	public string? GroupName { get; set; }

	/// <summary>Gets or sets the tab name where this property lives.</summary>
	public string? TabName { get; set; }

	/// <summary>Gets or sets whether this property is mandatory.</summary>
	public bool IsMandatory { get; set; }

	/// <summary>Gets or sets whether this property is empty.</summary>
	public bool IsEmpty { get; set; }

	/// <summary>Gets or sets a human-readable summary of the property value.</summary>
	public string? ValueSummary { get; set; }

	/// <summary>
	/// Gets or sets the property editor alias, if applicable (e.g., "Umbraco.BlockList").
	/// </summary>
	public string? EditorAlias { get; set; }

	/// <summary>Gets or sets the sort order matching the backoffice editor.</summary>
	public int SortOrder { get; set; }

	/// <summary>
	/// Gets or sets the count for compact representation (e.g., "Feature Card × 6").
	/// </summary>
	public int? Count { get; set; }

	/// <summary>Gets or sets the child nodes.</summary>
	public List<PageStructureNode> Children { get; set; } = new List<PageStructureNode>();
}

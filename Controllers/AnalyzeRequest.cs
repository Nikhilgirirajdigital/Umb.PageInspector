using System;

namespace Umb.PageInspector.Controllers;

/// <summary>
/// Request payload for the analyze endpoint.
/// </summary>
public class AnalyzeRequest
{
	/// <summary>Gets or sets the content key (GUID) to analyze.</summary>
	public Guid ContentKey { get; set; }
}

namespace Umb.PageInspector.Models;

/// <summary>
/// Summary counts across all inspection categories.
/// </summary>
public class InspectionSummary
{
	/// <summary>Gets or sets the total number of successful checks.</summary>
	public int SuccessCount { get; set; }

	/// <summary>Gets or sets the total number of warnings.</summary>
	public int WarningCount { get; set; }

	/// <summary>Gets or sets the total number of errors.</summary>
	public int ErrorCount { get; set; }

	/// <summary>Gets or sets the total number of informational items.</summary>
	public int InfoCount { get; set; }
}

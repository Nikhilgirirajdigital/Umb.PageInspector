namespace Umb.PageInspector.Models;

/// <summary>
/// Severity level for an inspection issue.
/// </summary>
public enum InspectionSeverity
{
	/// <summary>Check passed successfully.</summary>
	Success,
	/// <summary>Informational note.</summary>
	Info,
	/// <summary>Potential issue that should be reviewed.</summary>
	Warning,
	/// <summary>Definite issue that should be fixed.</summary>
	Error
}

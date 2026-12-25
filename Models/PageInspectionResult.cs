namespace Umb.PageInspector.Models;

/// <summary>
/// Top-level result returned by the Page Inspector containing all analysis sections.
/// </summary>
public class PageInspectionResult
{
	/// <summary>Gets or sets the basic page information.</summary>
	public PageInfo Page { get; set; } = new PageInfo();

	/// <summary>Gets or sets the page structure tree.</summary>
	public PageStructureNode? Structure { get; set; }

	/// <summary>Gets or sets the content status analysis result.</summary>
	public ContentStatusResult ContentStatus { get; set; } = new ContentStatusResult();

	/// <summary>Gets or sets the SEO inspection result.</summary>
	public SeoInspectionResult Seo { get; set; } = new SeoInspectionResult();

	/// <summary>Gets or sets the media inspection result.</summary>
	public MediaInspectionResult Media { get; set; } = new MediaInspectionResult();

	/// <summary>Gets or sets the link inspection result.</summary>
	public LinkInspectionResult Links { get; set; } = new LinkInspectionResult();

	/// <summary>Gets or sets the overall inspection summary.</summary>
	public InspectionSummary Summary { get; set; } = new InspectionSummary();
}

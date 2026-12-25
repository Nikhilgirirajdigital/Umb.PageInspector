using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Umb.PageInspector.Extensions;
using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;

namespace Umb.PageInspector.Services;

/// <summary>
/// Orchestrates all page analyzers to produce a complete inspection result.
/// </summary>
public class PageInspectorService : IPageInspectorService
{
	private readonly IEntityService _entityService;

	private readonly IContentService _contentService;

	private readonly IStructureAnalyzer _structureAnalyzer;

	private readonly IContentStatusAnalyzer _contentStatusAnalyzer;

	private readonly ISeoAnalyzer _seoAnalyzer;

	private readonly IMediaAnalyzer _mediaAnalyzer;

	private readonly ILinkAnalyzer _linkAnalyzer;

	private readonly ILogger<PageInspectorService> _logger;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.PageInspectorService" /> class.
	/// </summary>
	public PageInspectorService(IEntityService entityService, IContentService contentService, IStructureAnalyzer structureAnalyzer, IContentStatusAnalyzer contentStatusAnalyzer, ISeoAnalyzer seoAnalyzer, IMediaAnalyzer mediaAnalyzer, ILinkAnalyzer linkAnalyzer, ILogger<PageInspectorService> logger)
	{
		_entityService = entityService;
		_contentService = contentService;
		_structureAnalyzer = structureAnalyzer;
		_contentStatusAnalyzer = contentStatusAnalyzer;
		_seoAnalyzer = seoAnalyzer;
		_mediaAnalyzer = mediaAnalyzer;
		_linkAnalyzer = linkAnalyzer;
		_logger = logger;
	}

	/// <inheritdoc />
	public PageInspectionResult Inspect(Guid contentKey)
	{
		IContent byId = _entityService.GetContent(_contentService, contentKey);
		if (byId == null)
		{
			throw new InvalidOperationException($"Content with key '{contentKey}' was not found.");
		}
		_logger.LogInformation("Inspecting page: {ContentName} ({ContentKey})", ((ITreeEntity)byId).Name, contentKey);
		PageInspectionResult pageInspectionResult = new PageInspectionResult();
		PageInfo obj = new PageInfo
		{
			Key = ((IEntity)byId).Key,
			Id = ((IEntity)byId).Id,
			Name = (((ITreeEntity)byId).Name ?? "Untitled")
		};
		ISimpleContentType contentType = ((IContentBase)byId).ContentType;
		obj.DocumentType = ((contentType != null) ? contentType.Alias : null) ?? "Unknown";
		obj.Published = byId.IsPublished();
		obj.CreatedDate = ((IEntity)byId).CreateDate;
		obj.UpdatedDate = ((IEntity)byId).UpdateDate;
		pageInspectionResult.Page = obj;
		pageInspectionResult.Structure = _structureAnalyzer.Analyze(byId);
		pageInspectionResult.ContentStatus = _contentStatusAnalyzer.Analyze(byId);
		pageInspectionResult.Seo = _seoAnalyzer.Analyze(byId);
		pageInspectionResult.Media = _mediaAnalyzer.Analyze(byId);
		pageInspectionResult.Links = _linkAnalyzer.Analyze(byId);
		pageInspectionResult.Summary = BuildSummary(pageInspectionResult);
		return pageInspectionResult;
	}

	private static InspectionSummary BuildSummary(PageInspectionResult result)
	{
		List<InspectionIssue> list = new List<InspectionIssue>();
		list.AddRange(result.ContentStatus.Issues);
		list.AddRange(result.Seo.Issues);
		list.AddRange(result.Media.Issues);
		list.AddRange(result.Links.Issues);
		return new InspectionSummary
		{
			SuccessCount = list.Count((InspectionIssue i) => i.Severity == InspectionSeverity.Success),
			WarningCount = list.Count((InspectionIssue i) => i.Severity == InspectionSeverity.Warning),
			ErrorCount = list.Count((InspectionIssue i) => i.Severity == InspectionSeverity.Error),
			InfoCount = list.Count((InspectionIssue i) => i.Severity == InspectionSeverity.Info)
		};
	}
}

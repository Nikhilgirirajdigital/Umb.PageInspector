using System;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umb.PageInspector.Models;
using Umb.PageInspector.Services;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Security.Authorization;
using Umbraco.Cms.Web.Common.Authorization;

namespace Umb.PageInspector.Controllers;

/// <summary>
/// API controller for the Page Inspector. Provides the analyze endpoint
/// that returns a complete inspection result for a content item.
/// </summary>
[ApiVersion("1.0")]
[VersionedApiBackOfficeRoute("page-inspector")]
[ApiExplorerSettings(GroupName = "Page Inspector")]
[Authorize(Policy = AuthorizationPolicies.SectionAccessContent)]
public class ExplainPageController : ManagementApiControllerBase
{
	private readonly IPageInspectorService _inspectorService;

	private readonly IAuthorizationService _authorizationService;

	private readonly ILogger<ExplainPageController> _logger;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Controllers.ExplainPageController" /> class.
	/// </summary>
	public ExplainPageController(IPageInspectorService inspectorService, IAuthorizationService authorizationService, ILogger<ExplainPageController> logger)
	{
		_inspectorService = inspectorService;
		_authorizationService = authorizationService;
		_logger = logger;
	}

	/// <summary>
	/// Analyzes a content item and returns a complete inspection result.
	/// </summary>
	/// <param name="request">The request containing the content key to analyze.</param>
	/// <returns>The page inspection result.</returns>
	[HttpPost("analyze")]
	public async Task<IActionResult> Analyze([FromBody] AnalyzeRequest request)
	{
		if (request.ContentKey == Guid.Empty)
		{
			return BadRequest(new
			{
				message = "A valid content key is required."
			});
		}
		// Section access alone is not enough: also honour the user's start nodes and browse permission.
		AuthorizationResult authorization = await _authorizationService.AuthorizeAsync(
			User,
			ContentPermissionResource.WithKeys(ActionBrowse.ActionLetter, new[] { request.ContentKey }),
			AuthorizationPolicies.ContentPermissionByResource);
		if (!authorization.Succeeded)
		{
			return Forbid();
		}
		try
		{
			PageInspectionResult value = _inspectorService.Inspect(request.ContentKey);
			return Ok(value);
		}
		catch (InvalidOperationException ex)
		{
			_logger.LogWarning(ex, "Content not found for key {ContentKey}", request.ContentKey);
			return NotFound(new
			{
				message = ex.Message
			});
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error analyzing content {ContentKey}", request.ContentKey);
			return StatusCode(500, new
			{
				message = "Unable to analyze this page. Please try again."
			});
		}
	}
}

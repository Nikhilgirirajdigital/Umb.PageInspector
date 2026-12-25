using System;
using System.Collections.Generic;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umb.PageInspector.Models;
using Umb.PageInspector.Services;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Web.Common.Authorization;

namespace Umb.PageInspector.Controllers;

/// <summary>
/// API controller for reading and saving central SEO Composition configurations
/// and querying available Compositions in the Umbraco Backoffice.
/// </summary>
[ApiVersion("1.0")]
[VersionedApiBackOfficeRoute("page-inspector/seo")]
[ApiExplorerSettings(GroupName = "Page Inspector")]
[Authorize(Policy = AuthorizationPolicies.SectionAccessSettings)]
public class SeoConfigurationController : ManagementApiControllerBase
{
	private readonly ISeoConfigurationService _seoConfigService;

	private readonly ILogger<SeoConfigurationController> _logger;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Controllers.SeoConfigurationController" /> class.
	/// </summary>
	public SeoConfigurationController(ISeoConfigurationService seoConfigService, ILogger<SeoConfigurationController> logger)
	{
		_seoConfigService = seoConfigService;
		_logger = logger;
	}

	/// <summary>
	/// Gets the current SEO Composition configuration.
	/// </summary>
	[HttpGet("config")]
	public IActionResult GetConfiguration()
	{
		try
		{
			SeoCompositionConfig configuration = _seoConfigService.GetConfiguration();
			return Ok(configuration);
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error getting SEO configuration.");
			return StatusCode(500, new
			{
				message = "Failed to load SEO configuration."
			});
		}
	}

	/// <summary>
	/// Saves the updated SEO Composition configuration.
	/// </summary>
	[HttpPost("config")]
	public IActionResult SaveConfiguration([FromBody] SeoCompositionConfig config)
	{
		if (config == null)
		{
			return BadRequest(new
			{
				message = "Configuration payload is required."
			});
		}
		try
		{
			// Only store a composition that exists, its own properties and known roles.
			CompositionMetadataDto? composition = null;
			if (!string.IsNullOrWhiteSpace(config.CompositionAlias))
			{
				composition = _seoConfigService.GetCompositions().FirstOrDefault(c => string.Equals(c.Alias, config.CompositionAlias, StringComparison.OrdinalIgnoreCase));
				if (composition == null)
				{
					return BadRequest(new
					{
						message = "The selected composition does not exist."
					});
				}
			}
			HashSet<string> roles = _seoConfigService.GetRoleDefinitions().Select(r => r.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
			HashSet<string> properties = (composition?.Properties ?? new List<PropertyMetadataDto>()).Select(p => p.Alias).ToHashSet(StringComparer.OrdinalIgnoreCase);
			config = new SeoCompositionConfig
			{
				CompositionAlias = composition?.Alias ?? string.Empty,
				CompositionName = composition?.Name,
				Mappings = (config.Mappings ?? new Dictionary<string, string>())
					.Where(m => roles.Contains(m.Key) && m.Value != null && properties.Contains(m.Value))
					.ToDictionary(m => m.Key, m => m.Value, StringComparer.OrdinalIgnoreCase)
			};
			_seoConfigService.SaveConfiguration(config);
			return Ok(new
			{
				success = true,
				message = "SEO Configuration saved successfully."
			});
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error saving SEO configuration.");
			return StatusCode(500, new
			{
				message = "Failed to save SEO configuration."
			});
		}
	}

	/// <summary>
	/// Gets all Compositions and their property metadata for dropdown selection.
	/// </summary>
	[HttpGet("compositions")]
	public IActionResult GetCompositions()
	{
		try
		{
			List<CompositionMetadataDto> compositions = _seoConfigService.GetCompositions();
			return Ok(compositions);
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error fetching Compositions metadata.");
			return StatusCode(500, new
			{
				message = "Failed to load Compositions metadata."
			});
		}
	}

	/// <summary>
	/// Gets all supported SEO role definitions for UI mapping.
	/// </summary>
	[HttpGet("roles")]
	public IActionResult GetRoles()
	{
		try
		{
			List<SeoRoleDefinitionDto> roleDefinitions = _seoConfigService.GetRoleDefinitions();
			return Ok(roleDefinitions);
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error fetching SEO role definitions.");
			return StatusCode(500, new
			{
				message = "Failed to load SEO role definitions."
			});
		}
	}
}

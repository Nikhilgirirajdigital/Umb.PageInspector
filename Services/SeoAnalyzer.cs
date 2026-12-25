using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umb.PageInspector.Configuration;
using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes SEO properties dynamically based on the central SEO Composition configured in Settings.
/// </summary>
public class SeoAnalyzer : ISeoAnalyzer
{
	private readonly IContentTypeService _contentTypeService;

	private readonly ISeoConfigurationService _seoConfigService;

	private readonly PageInspectorOptions _options;

	private readonly ILogger<SeoAnalyzer> _logger;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.SeoAnalyzer" /> class.
	/// </summary>
	public SeoAnalyzer(IContentTypeService contentTypeService, ISeoConfigurationService seoConfigService, IOptions<PageInspectorOptions> options, ILogger<SeoAnalyzer> logger)
	{
		_contentTypeService = contentTypeService;
		_seoConfigService = seoConfigService;
		_options = options.Value;
		_logger = logger;
	}

	/// <inheritdoc />
	public SeoInspectionResult Analyze(IContent content)
	{
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Invalid comparison between Unknown and I4
		SeoInspectionResult result = new SeoInspectionResult();
		try
		{
			SeoCompositionConfig configuration = _seoConfigService.GetConfiguration();
			IContentType val = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(((IContentBase)content).ContentTypeId);
			if (val == null)
			{
				return result;
			}
			HashSet<string> allPropertyAliases = ((IContentTypeComposition)val).CompositionPropertyTypes.Select((IPropertyType pt) => pt.Alias).ToHashSet<string>(StringComparer.OrdinalIgnoreCase);
			List<PropertyGroup> list = ((IContentTypeComposition)val).CompositionPropertyGroups.ToList();
			Dictionary<string, string> tabAliasToName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (PropertyGroup g in list)
			{
				if ((int)g.Type == 1 && !string.IsNullOrWhiteSpace(g.Alias) && !string.IsNullOrWhiteSpace(g.Name))
				{
					tabAliasToName[g.Alias.Trim()] = g.Name.Trim();
				}
			}

			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (PropertyGroup item in list)
			{
				string? value = null;
				if ((int)item.Type == 1 && !string.IsNullOrWhiteSpace(item.Name))
				{
					value = item.Name.Trim();
				}
				else if (!string.IsNullOrWhiteSpace(item.Alias) && item.Alias.Contains('/'))
				{
					string parentTabAlias = item.Alias.Split('/')[0].Trim();
					if (tabAliasToName.TryGetValue(parentTabAlias, out var parentTabName))
					{
						value = parentTabName;
					}
					else
					{
						value = parentTabAlias;
					}
				}

				if (item.PropertyTypes == null || string.IsNullOrWhiteSpace(value))
				{
					continue;
				}
				foreach (IPropertyType item2 in (Collection<IPropertyType>)(object)item.PropertyTypes)
				{
					dictionary[item2.Alias] = value;
				}
			}
			if (!string.IsNullOrWhiteSpace(configuration.CompositionAlias))
			{
				if (!_seoConfigService.ContentUsesSeoComposition(content, out IContentType _))
				{
					result.Issues.Add(new InspectionIssue
					{
						Severity = InspectionSeverity.Info,
						Code = "SEO_COMPOSITION_NOT_USED",
						Message = $"Document Type '{((ITreeEntity)val).Name}' does not use the configured SEO Composition ('{configuration.CompositionName ?? configuration.CompositionAlias}').",
						PropertyName = "SEO Composition"
					});
					return result;
				}
				Dictionary<string, string> mappings = configuration.Mappings ?? new Dictionary<string, string>();
				CheckMappedRole(content, mappings, "seoTitle", "SEO Title", "SEO_TITLE_PRESENT", "SEO_TITLE_MISSING", dictionary, allPropertyAliases, result, delegate(bool hasTitle)
				{
					result.HasTitle = hasTitle;
				}, isRequired: true);
				CheckMappedRole(content, mappings, "metaDescription", "Meta Description", "META_DESCRIPTION_PRESENT", "META_DESCRIPTION_MISSING", dictionary, allPropertyAliases, result, delegate(bool hasDescription)
				{
					result.HasDescription = hasDescription;
				}, isRequired: true);
				CheckMappedRole(content, mappings, "canonicalUrl", "Canonical URL", "CANONICAL_URL_PRESENT", "CANONICAL_URL_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "ogImage", "Social / OG Image", "OG_IMAGE_PRESENT", "OG_IMAGE_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "ogTitle", "Open Graph Title", "OG_TITLE_PRESENT", "OG_TITLE_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "ogDescription", "Open Graph Description", "OG_DESCRIPTION_PRESENT", "OG_DESCRIPTION_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "robotsNoIndex", "Robots NoIndex", "ROBOTS_NOINDEX_CONFIGURED", "ROBOTS_NOINDEX_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "metaKeywords", "Meta Keywords", "KEYWORDS_PRESENT", "KEYWORDS_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "twitterTitle", "Twitter Card Title", "TWITTER_TITLE_PRESENT", "TWITTER_TITLE_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "twitterDescription", "Twitter Card Description", "TWITTER_DESC_PRESENT", "TWITTER_DESC_MISSING", dictionary, allPropertyAliases, result);
				CheckMappedRole(content, mappings, "twitterImage", "Twitter Card Image", "TWITTER_IMAGE_PRESENT", "TWITTER_IMAGE_MISSING", dictionary, allPropertyAliases, result);
				return result;
			}
			CheckFallbackAliases(content, allPropertyAliases, dictionary, _options.Seo.TitleAliases, "SEO title", "SEO_TITLE_PRESENT", "SEO_TITLE_MISSING", result, delegate(bool hasTitle)
			{
				result.HasTitle = hasTitle;
			});
			CheckFallbackAliases(content, allPropertyAliases, dictionary, _options.Seo.DescriptionAliases, "Meta description", "META_DESCRIPTION_PRESENT", "META_DESCRIPTION_MISSING", result, delegate(bool hasDescription)
			{
				result.HasDescription = hasDescription;
			});
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error analyzing SEO for content {ContentId}", ((IEntity)content).Id);
		}
		return result;
	}

	private static void CheckMappedRole(IContent content, Dictionary<string, string> mappings, string roleKey, string displayName, string successCode, string missingCode, Dictionary<string, string?> tabLookup, HashSet<string> allPropertyAliases, SeoInspectionResult result, Action<bool>? setFlag = null, bool isRequired = false)
	{
		if (!mappings.TryGetValue(roleKey, out string propAlias) || string.IsNullOrWhiteSpace(propAlias))
		{
			return;
		}
		propAlias = propAlias.Trim();
		if (allPropertyAliases.Contains(propAlias))
		{
			IProperty? obj = ((IEnumerable<IProperty>)((IContentBase)content).Properties).FirstOrDefault((IProperty p) => string.Equals(p.Alias, propAlias, StringComparison.OrdinalIgnoreCase));
			string text = ((obj == null) ? null : obj.GetValue((string)null, (string)null, false)?.ToString()?.Trim());
			bool flag = !string.IsNullOrWhiteSpace(text) && text != "[]" && text != "{}" && text != "null";
			setFlag?.Invoke(flag);
			tabLookup.TryGetValue(propAlias, out string value);
			if (flag)
			{
				result.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = successCode,
					Message = displayName + " is set",
					PropertyAlias = propAlias,
					PropertyName = displayName,
					TabName = value
				});
			}
			else if (isRequired)
			{
				result.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Warning,
					Code = missingCode,
					Message = "Missing " + displayName.ToLowerInvariant(),
					PropertyAlias = propAlias,
					PropertyName = displayName,
					TabName = value
				});
			}
		}
	}

	private static void CheckFallbackAliases(IContent content, HashSet<string> allPropertyAliases, Dictionary<string, string?> tabLookup, List<string> aliasesToCheck, string displayName, string successCode, string missingCode, SeoInspectionResult result, Action<bool> setFlag)
	{
		string matchingAlias = null;
		foreach (string item in aliasesToCheck)
		{
			if (allPropertyAliases.Contains(item))
			{
				matchingAlias = item;
				break;
			}
		}
		if (matchingAlias != null)
		{
			IProperty? obj = ((IEnumerable<IProperty>)((IContentBase)content).Properties).FirstOrDefault((IProperty p) => string.Equals(p.Alias, matchingAlias, StringComparison.OrdinalIgnoreCase));
			string text = ((obj == null) ? null : obj.GetValue((string)null, (string)null, false)?.ToString()?.Trim());
			bool flag = !string.IsNullOrWhiteSpace(text) && text != "[]" && text != "{}";
			setFlag(flag);
			tabLookup.TryGetValue(matchingAlias, out string value);
			if (flag)
			{
				result.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = successCode,
					Message = displayName + " is set",
					PropertyAlias = matchingAlias,
					PropertyName = displayName,
					TabName = value
				});
			}
			else
			{
				result.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Warning,
					Code = missingCode,
					Message = "Missing " + displayName.ToLowerInvariant(),
					PropertyAlias = matchingAlias,
					PropertyName = displayName,
					TabName = value
				});
			}
		}
	}
}

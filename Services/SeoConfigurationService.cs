using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;

namespace Umb.PageInspector.Services;

/// <summary>
/// Service implementation for managing and persisting Composition-based SEO configuration.
/// </summary>
public class SeoConfigurationService : ISeoConfigurationService
{
	private readonly IContentTypeService _contentTypeService;

	private readonly IWebHostEnvironment _env;

	private readonly ILogger<SeoConfigurationService> _logger;

	private readonly object _lock = new object();

	private SeoCompositionConfig? _cachedConfig;

	private string? _filePath;

	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.SeoConfigurationService" /> class.
	/// </summary>
	public SeoConfigurationService(IContentTypeService contentTypeService, IWebHostEnvironment env, ILogger<SeoConfigurationService> logger)
	{
		_contentTypeService = contentTypeService;
		_env = env;
		_logger = logger;
	}

	private string GetConfigFilePath()
	{
		if (_filePath != null)
		{
			return _filePath;
		}
		string text = Path.Combine(_env.ContentRootPath, "umbraco", "Data");
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		_filePath = Path.Combine(text, "pageinspector-seo-config.json");
		return _filePath;
	}

	/// <inheritdoc />
	public SeoCompositionConfig GetConfiguration()
	{
		lock (_lock)
		{
			if (_cachedConfig != null)
			{
				return _cachedConfig;
			}
			string configFilePath = GetConfigFilePath();
			if (System.IO.File.Exists(configFilePath))
			{
				try
				{
					SeoCompositionConfig seoCompositionConfig = JsonSerializer.Deserialize<SeoCompositionConfig>(System.IO.File.ReadAllText(configFilePath), JsonOptions);
					if (seoCompositionConfig != null)
					{
						_cachedConfig = seoCompositionConfig;
						return _cachedConfig;
					}
				}
				catch (Exception exception)
				{
					_logger.LogError(exception, "Failed to read SEO configuration from {Path}. Initializing empty.", configFilePath);
				}
			}
			_cachedConfig = new SeoCompositionConfig();
			return _cachedConfig;
		}
	}

	/// <inheritdoc />
	public void SaveConfiguration(SeoCompositionConfig config)
	{
		lock (_lock)
		{
			string configFilePath = GetConfigFilePath();
			try
			{
				string contents = JsonSerializer.Serialize(config, JsonOptions);
				System.IO.File.WriteAllText(configFilePath, contents);
				_cachedConfig = config;
				_logger.LogInformation("Saved SEO Composition configuration for '{Alias}' to {Path}", config.CompositionAlias, configFilePath);
			}
			catch (Exception exception)
			{
				_logger.LogError(exception, "Failed to save SEO configuration to {Path}", configFilePath);
				throw;
			}
		}
	}

	/// <inheritdoc />
	public List<SeoRoleDefinitionDto> GetRoleDefinitions()
	{
		return new List<SeoRoleDefinitionDto>
		{
			new SeoRoleDefinitionDto
			{
				Key = "seoTitle",
				Label = "SEO Title",
				Description = "Primary page title used in search engine snippet headers (<title>).",
				Category = "Core SEO",
				SuggestedAliases = new List<string> { "pageTitle", "metaTitle", "seoTitle", "title", "heroHeader" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "metaDescription",
				Label = "Meta Description",
				Description = "Descriptive summary shown below the title in search engine results.",
				Category = "Core SEO",
				SuggestedAliases = new List<string> { "seoMetaDescription", "metaDescription", "seoDescription", "description", "bodyText" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "canonicalUrl",
				Label = "Canonical URL",
				Description = "Preferred URL used to consolidate indexing signals and avoid duplicate content.",
				Category = "Core SEO",
				SuggestedAliases = new List<string> { "canonicalUrl", "canonical", "seoCanonical" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "metaKeywords",
				Label = "Meta Keywords / Tags",
				Description = "Search keywords or topic tags associated with the page.",
				Category = "Core SEO",
				SuggestedAliases = new List<string> { "keywords", "metaKeywords", "tags" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "robotsNoIndex",
				Label = "Robots NoIndex / Hide",
				Description = "Boolean toggle instructing search engines not to index or show this page.",
				Category = "Robots & Indexing",
				SuggestedAliases = new List<string> { "noIndex", "hideFromSearchEngines", "robotsNoIndex", "umbracoNaviHide" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "ogTitle",
				Label = "Open Graph Title",
				Description = "Title displayed when shared on Facebook, LinkedIn, Discord, and Slack.",
				Category = "Open Graph / Social",
				SuggestedAliases = new List<string> { "ogTitle", "openGraphTitle", "socialTitle", "pageTitle" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "ogDescription",
				Label = "Open Graph Description",
				Description = "Description summary displayed in social network cards.",
				Category = "Open Graph / Social",
				SuggestedAliases = new List<string> { "ogDescription", "openGraphDescription", "socialDescription", "seoMetaDescription" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "ogImage",
				Label = "Open Graph / Social Image",
				Description = "Featured image thumbnail shown in social media preview cards.",
				Category = "Open Graph / Social",
				SuggestedAliases = new List<string> { "ogImage", "openGraphImage", "socialImage", "heroImage", "image" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "twitterTitle",
				Label = "Twitter Card Title",
				Description = "Title specifically formatted for Twitter / X preview cards.",
				Category = "Twitter Cards",
				SuggestedAliases = new List<string> { "twitterTitle", "ogTitle", "pageTitle" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "twitterDescription",
				Label = "Twitter Card Description",
				Description = "Summary snippet specifically formatted for Twitter / X preview cards.",
				Category = "Twitter Cards",
				SuggestedAliases = new List<string> { "twitterDescription", "ogDescription", "seoMetaDescription" }
			},
			new SeoRoleDefinitionDto
			{
				Key = "twitterImage",
				Label = "Twitter Card Image",
				Description = "Thumbnail image specifically formatted for Twitter / X preview cards.",
				Category = "Twitter Cards",
				SuggestedAliases = new List<string> { "twitterImage", "ogImage", "socialImage" }
			}
		};
	}

	/// <inheritdoc />
	public List<CompositionMetadataDto> GetCompositions()
	{
		List<CompositionMetadataDto> list = new List<CompositionMetadataDto>();
		try
		{
			List<IContentType> list2 = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).GetAll().ToList();
			Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
			foreach (IContentType item in list2)
			{
				foreach (IContentTypeComposition item2 in ((IContentTypeComposition)item).ContentTypeComposition)
				{
					if (!dictionary.TryGetValue(((IContentTypeBase)item2).Alias, out var value))
					{
						value = new List<string>();
						dictionary[((IContentTypeBase)item2).Alias] = value;
					}
					if (!value.Contains(((ITreeEntity)item).Name ?? ((IContentTypeBase)item).Alias))
					{
						value.Add(((ITreeEntity)item).Name ?? ((IContentTypeBase)item).Alias);
					}
				}
			}
			foreach (IContentType ct in list2.OrderBy((IContentType c) => ((ITreeEntity)c).Name))
			{
				CompositionMetadataDto compositionMetadataDto = new CompositionMetadataDto
				{
					Alias = ((IContentTypeBase)ct).Alias,
					Name = (((ITreeEntity)ct).Name ?? ((IContentTypeBase)ct).Alias),
					Icon = ((IContentTypeBase)ct).Icon,
					IsElement = ((IContentTypeBase)ct).IsElement
				};
				if (dictionary.TryGetValue(((IContentTypeBase)ct).Alias, out var value2))
				{
					compositionMetadataDto.UsedInDocumentTypes = value2;
				}
				List<PropertyMetadataDto> properties = ((IContentTypeBase)ct).PropertyTypes.OrderBy((IPropertyType p) => p.Name).Select(delegate(IPropertyType p)
				{
					PropertyMetadataDto obj = new PropertyMetadataDto
					{
						Alias = p.Alias,
						Name = (p.Name ?? p.Alias),
						EditorAlias = p.PropertyEditorAlias
					};
					PropertyGroup? obj2 = ((IEnumerable<PropertyGroup>)((IContentTypeBase)ct).PropertyGroups).FirstOrDefault((PropertyGroup g) => ((IEnumerable<IPropertyType>)g.PropertyTypes)?.Any((IPropertyType pt) => pt.Alias == p.Alias) ?? false);
					obj.GroupName = ((obj2 != null) ? obj2.Name : null);
					return obj;
				}).ToList();
				compositionMetadataDto.Properties = properties;
				list.Add(compositionMetadataDto);
			}
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error loading Compositions list for SEO configuration.");
		}
		return list;
	}

	/// <inheritdoc />
	public bool ContentUsesSeoComposition(IContent content, out IContentType? contentType)
	{
		contentType = null;
		SeoCompositionConfig configuration = GetConfiguration();
		if (string.IsNullOrWhiteSpace(configuration.CompositionAlias))
		{
			return false;
		}
		contentType = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(((IContentBase)content).ContentTypeId);
		if (contentType == null)
		{
			return false;
		}
		if (string.Equals(((IContentTypeBase)contentType).Alias, configuration.CompositionAlias, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return ContentTypeHasComposition((IContentTypeComposition)(object)contentType, configuration.CompositionAlias);
	}

	private static bool ContentTypeHasComposition(IContentTypeComposition contentType, string targetAlias)
	{
		foreach (IContentTypeComposition item in contentType.ContentTypeComposition)
		{
			if (string.Equals(((IContentTypeBase)item).Alias, targetAlias, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
			if (ContentTypeHasComposition(item, targetAlias))
			{
				return true;
			}
		}
		return false;
	}

	/// <inheritdoc />
	public Dictionary<string, string>? ResolveMappedPropertiesForContent(IContent content)
	{
		if (ContentUsesSeoComposition(content, out IContentType _))
		{
			return GetConfiguration().Mappings;
		}
		return null;
	}
}

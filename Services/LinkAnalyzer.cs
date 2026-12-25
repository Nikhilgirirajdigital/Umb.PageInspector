using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umb.PageInspector.Configuration;
using Umb.PageInspector.Extensions;
using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes links found in content properties including Multi URL Picker,
/// Rich Text Editor HTML, and Content Picker values.
/// </summary>
public partial class LinkAnalyzer : ILinkAnalyzer
{
	private readonly IEntityService _entityService;

	private readonly IContentTypeService _contentTypeService;
	private readonly IContentService _contentService;
	private readonly IMediaService _mediaService;
	private readonly PageInspectorOptions _options;
	private readonly ILogger<LinkAnalyzer> _logger;

	private static readonly HashSet<string> UrlPickerAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Umbraco.MultiUrlPicker", "Umbraco.UrlPicker.Single" };
	private static readonly HashSet<string> RteAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Umbraco.RichText", "Umbraco.TinyMCE", "Umbraco.RichText" };
	private static readonly HashSet<string> ContentPickerAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Umbraco.ContentPicker", "Umbraco.ContentPicker" };

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.LinkAnalyzer" /> class.
	/// </summary>
	public LinkAnalyzer(IEntityService entityService, IContentTypeService contentTypeService, IContentService contentService, IMediaService mediaService, IOptions<PageInspectorOptions> options, ILogger<LinkAnalyzer> logger)
	{
		_entityService = entityService;
		_contentTypeService = contentTypeService;
		_contentService = contentService;
		_mediaService = mediaService;
		_options = options.Value;
		_logger = logger;
	}

	/// <inheritdoc />
	public LinkInspectionResult Analyze(IContent content)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Invalid comparison between Unknown and I4
		LinkInspectionResult linkInspectionResult = new LinkInspectionResult();
		if (!_options.EnableLinkChecks)
		{
			return linkInspectionResult;
		}
		try
		{
			IContentType val = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(((IContentBase)content).ContentTypeId);
			if (val == null)
			{
				return linkInspectionResult;
			}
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
			foreach (IPropertyType propertyType in ((IContentTypeComposition)val).CompositionPropertyTypes)
			{
				IProperty val2 = ((IEnumerable<IProperty>)((IContentBase)content).Properties).FirstOrDefault((IProperty p) => p.Alias == propertyType.Alias);
				if (val2 == null)
				{
					continue;
				}
				string propertyEditorAlias = propertyType.PropertyEditorAlias;
				string text = val2.GetValue((string)null, (string)null, false)?.ToString();
				dictionary.TryGetValue(propertyType.Alias, out var value2);
				if (!string.IsNullOrWhiteSpace(text))
				{
					if (IsUrlPickerEditor(propertyEditorAlias))
					{
						ProcessUrlPickerValue(text, propertyType.Alias, propertyType.Name ?? propertyType.Alias, value2, linkInspectionResult);
					}
					else if (IsRteEditor(propertyEditorAlias))
					{
						ProcessRteValue(text, propertyType.Alias, propertyType.Name ?? propertyType.Alias, value2, linkInspectionResult);
					}
					else if (IsContentPickerEditor(propertyEditorAlias))
					{
						ProcessContentPickerValue(text, propertyType.Alias, propertyType.Name ?? propertyType.Alias, value2, linkInspectionResult);
					}
					else if (IsBlockListEditor(propertyEditorAlias) || IsBlockGridEditor(propertyEditorAlias))
					{
						ProcessBlocksForLinks(text, propertyType.Alias, propertyType.Name ?? propertyType.Alias, value2, linkInspectionResult, 0);
					}
				}
			}
			linkInspectionResult.TotalLinks = linkInspectionResult.LinkItems.Count;
			linkInspectionResult.InvalidLinks = linkInspectionResult.LinkItems.Count((LinkItemInfo l) => !l.IsValid);
			if (linkInspectionResult.TotalLinks > 0)
			{
				linkInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = "LINKS_FOUND",
					Message = $"{linkInspectionResult.TotalLinks} link{((linkInspectionResult.TotalLinks != 1) ? "s" : "")} found"
				});
			}
			if (linkInspectionResult.InvalidLinks > 0)
			{
				linkInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Warning,
					Code = "INVALID_LINK",
					Message = $"{linkInspectionResult.InvalidLinks} invalid link{((linkInspectionResult.InvalidLinks != 1) ? "s" : "")}"
				});
			}
			else if (linkInspectionResult.TotalLinks > 0)
			{
				linkInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = "NO_BROKEN_LINKS",
					Message = "No broken internal links"
				});
			}
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error analyzing links for content {ContentId}", ((IEntity)content).Id);
		}
		return linkInspectionResult;
	}

	private void ProcessUrlPickerValue(string json, string propertyAlias, string propertyName, string? tabName, LinkInspectionResult result)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item in rootElement.EnumerateArray())
				{
					ProcessUrlPickerItem(item, propertyAlias, propertyName, tabName, result);
				}
				return;
			}
			if (rootElement.ValueKind == JsonValueKind.Object)
			{
				ProcessUrlPickerItem(rootElement, propertyAlias, propertyName, tabName, result);
			}
		}
		catch (JsonException exception)
		{
			_logger.LogWarning(exception, "Failed to parse URL picker value for property {Property}", propertyName);
		}
	}

	private void ProcessUrlPickerItem(JsonElement item, string propertyAlias, string propertyName, string? tabName, LinkInspectionResult result)
	{
		string name = GetJsonString(item, "name") ?? GetJsonString(item, "Name") ?? "Link";
		string? url = GetJsonString(item, "url") ?? GetJsonString(item, "Url");
		string? type = GetJsonString(item, "type") ?? GetJsonString(item, "Type") ?? GetJsonString(item, "entityType") ?? GetJsonString(item, "EntityType");
		string? udi = GetJsonString(item, "udi") ?? GetJsonString(item, "Udi");
		string? unique = GetJsonString(item, "unique") ?? GetJsonString(item, "Unique");

		bool isValid = true;
		string linkType = "Internal";

		// 1. Try to extract GUID from unique or UDI
		Guid targetGuid = Guid.Empty;
		if (!string.IsNullOrEmpty(unique) && Guid.TryParse(unique, out var parsedUnique))
		{
			targetGuid = parsedUnique;
		}
		else if (!string.IsNullOrEmpty(udi))
		{
			string rawGuid = udi.Replace("umb://document/", "", StringComparison.OrdinalIgnoreCase)
			                    .Replace("umb://media/", "", StringComparison.OrdinalIgnoreCase)
			                    .Trim();
			Guid.TryParse(rawGuid, out targetGuid);
		}

		bool isDocument = string.Equals(type, "content", StringComparison.OrdinalIgnoreCase)
		               || string.Equals(type, "document", StringComparison.OrdinalIgnoreCase)
		               || (!string.IsNullOrEmpty(udi) && udi.StartsWith("umb://document/", StringComparison.OrdinalIgnoreCase))
		               || (targetGuid != Guid.Empty && !string.Equals(type, "media", StringComparison.OrdinalIgnoreCase));

		bool isMedia = string.Equals(type, "media", StringComparison.OrdinalIgnoreCase)
		            || (!string.IsNullOrEmpty(udi) && udi.StartsWith("umb://media/", StringComparison.OrdinalIgnoreCase));

		if (isDocument)
		{
			linkType = "Internal";
			if (targetGuid != Guid.Empty)
			{
				IContent? byId = _entityService.GetContent(_contentService, targetGuid);
				bool isTrashed = byId != null && ((ITreeEntity)byId).Trashed;
				isValid = byId != null && !isTrashed;
				if (byId != null)
				{
					if (string.Equals(name, "Link", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(name))
					{
						name = ((ITreeEntity)byId).Name ?? name;
					}
					if (isTrashed)
					{
						name += " (in Recycle Bin)";
					}
				}
			}
			else
			{
				isValid = !string.IsNullOrWhiteSpace(url) || !string.IsNullOrWhiteSpace(udi);
			}
		}
		else if (isMedia)
		{
			linkType = "Media";
			if (targetGuid != Guid.Empty)
			{
				IMedia? media = _entityService.GetMedia(_mediaService, targetGuid);
				bool isTrashed = media != null && ((ITreeEntity)media).Trashed;
				isValid = media != null && !isTrashed;
				if (media != null)
				{
					if (string.Equals(name, "Link", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(name))
					{
						name = ((ITreeEntity)media).Name ?? name;
					}
					if (isTrashed)
					{
						name += " (in Recycle Bin)";
					}
				}
			}
			else
			{
				isValid = targetGuid != Guid.Empty || !string.IsNullOrWhiteSpace(url) || !string.IsNullOrWhiteSpace(udi);
			}
		}
		else
		{
			if (!string.IsNullOrWhiteSpace(url) && (url.StartsWith('/') || url.StartsWith("~/")))
			{
				linkType = "Internal";
				isValid = true;
			}
			else
			{
				linkType = "External";
				isValid = !string.IsNullOrWhiteSpace(url);
			}
		}

		result.LinkItems.Add(new LinkItemInfo
		{
			Name = name,
			Url = url,
			LinkType = linkType,
			IsValid = isValid,
			FoundInProperty = propertyName,
			PropertyAlias = propertyAlias,
			TabName = tabName
		});
	}

	private void ProcessRteValue(string html, string propertyAlias, string propertyName, string? tabName, LinkInspectionResult result)
	{
		foreach (Match item in HrefRegex().Matches(html))
		{
			string value = item.Groups[1].Value;
			if (!string.IsNullOrWhiteSpace(value) && !value.StartsWith('#') && !value.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
			{
				bool isValid = !string.IsNullOrWhiteSpace(value);
				string linkType = "External";
				string name = value;

				if (value.StartsWith("/{localLink:", StringComparison.OrdinalIgnoreCase) || value.StartsWith("/{", StringComparison.OrdinalIgnoreCase) || value.StartsWith("umb://", StringComparison.OrdinalIgnoreCase))
				{
					linkType = "Internal";
					var guidMatch = Regex.Match(value, @"([a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12})", RegexOptions.IgnoreCase);
					if (guidMatch.Success && Guid.TryParse(guidMatch.Value, out var localGuid))
					{
						var doc = _entityService.GetContent(_contentService, localGuid);
						if (doc != null)
						{
							name = ((ITreeEntity)doc).Name ?? value;
							if (((ITreeEntity)doc).Trashed)
							{
								isValid = false;
								name += " (in Recycle Bin)";
							}
							else
							{
								isValid = true;
							}
						}
						else
						{
							var media = _entityService.GetMedia(_mediaService, localGuid);
							if (media != null)
							{
								linkType = "Media";
								name = ((ITreeEntity)media).Name ?? value;
								if (((ITreeEntity)media).Trashed)
								{
									isValid = false;
									name += " (in Recycle Bin)";
								}
								else
								{
									isValid = true;
								}
							}
							else
							{
								isValid = false;
							}
						}
					}
				}
				else if (value.StartsWith('/') || value.StartsWith("~/", StringComparison.Ordinal))
				{
					linkType = "Internal";
				}

				result.LinkItems.Add(new LinkItemInfo
				{
					Name = name,
					Url = value,
					LinkType = linkType,
					IsValid = isValid,
					FoundInProperty = propertyName,
					PropertyAlias = propertyAlias,
					TabName = tabName
				});
			}
		}
	}

	private void ProcessContentPickerValue(string value, string propertyAlias, string propertyName, string? tabName, LinkInspectionResult result)
	{
		Guid result3;
		if (Guid.TryParse(value.Trim(), out var result2))
		{
			IContent? byId = _entityService.GetContent(_contentService, result2);
			bool isTrashed = byId != null && ((ITreeEntity)byId).Trashed;
			bool isValid = byId != null && !isTrashed;
			string name = (((byId != null) ? ((ITreeEntity)byId).Name : null) ?? "Content Reference");
			if (isTrashed)
			{
				name += " (in Recycle Bin)";
			}
			result.LinkItems.Add(new LinkItemInfo
			{
				Name = name,
				Url = null,
				LinkType = "Internal",
				IsValid = isValid,
				FoundInProperty = propertyName,
				PropertyAlias = propertyAlias,
				TabName = tabName
			});
		}
		else if (value.Contains("umb://document/", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(value.Replace("umb://document/", "", StringComparison.OrdinalIgnoreCase).Trim(), out result3))
		{
			IContent? byId2 = _entityService.GetContent(_contentService, result3);
			bool isTrashed = byId2 != null && ((ITreeEntity)byId2).Trashed;
			bool isValid = byId2 != null && !isTrashed;
			string name = (((byId2 != null) ? ((ITreeEntity)byId2).Name : null) ?? "Content Reference");
			if (isTrashed)
			{
				name += " (in Recycle Bin)";
			}
			result.LinkItems.Add(new LinkItemInfo
			{
				Name = name,
				Url = null,
				LinkType = "Internal",
				IsValid = isValid,
				FoundInProperty = propertyName,
				PropertyAlias = propertyAlias,
				TabName = tabName
			});
		}
	}

	private static string? GetJsonString(JsonElement element, string propertyName)
	{
		if (element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString();
		}
		return null;
	}

	private static bool IsUrlPickerEditor(string? editorAlias)
	{
		if (string.IsNullOrEmpty(editorAlias))
		{
			return false;
		}
		return UrlPickerAliases.Contains(editorAlias);
	}

	private static bool IsRteEditor(string? editorAlias)
	{
		if (string.IsNullOrEmpty(editorAlias))
		{
			return false;
		}
		return RteAliases.Contains(editorAlias);
	}

	private static bool IsContentPickerEditor(string? editorAlias)
	{
		if (string.IsNullOrEmpty(editorAlias))
		{
			return false;
		}
		return ContentPickerAliases.Contains(editorAlias);
	}

	private void ProcessBlocksForLinks(string? json, string propertyAlias, string propertyName, string? tabName, LinkInspectionResult result, int depth)
	{
		if (string.IsNullOrWhiteSpace(json) || depth >= _options.MaxStructureDepth)
		{
			return;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (!jsonDocument.RootElement.TryGetProperty("contentData", out var value) || value.ValueKind != JsonValueKind.Array)
			{
				return;
			}
			foreach (JsonElement item in value.EnumerateArray())
			{
				foreach (JsonProperty item2 in item.EnumerateObject())
				{
					if (item2.Name == "contentTypeKey" || item2.Name == "key" || item2.Name == "udi" || item2.Name == "contentTypeAlias")
					{
						continue;
					}
					JsonElement value2 = item2.Value;
					JsonElement value3;
					if (value2.ValueKind == JsonValueKind.Array)
					{
						foreach (JsonElement item3 in value2.EnumerateArray())
						{
							if (item3.ValueKind == JsonValueKind.Object && (item3.TryGetProperty("url", out value3) || item3.TryGetProperty("udi", out value3) || item3.TryGetProperty("unique", out value3)))
							{
								ProcessUrlPickerItem(item3, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
							}
						}
					}
					else if (value2.ValueKind == JsonValueKind.Object)
					{
						if (value2.TryGetProperty("layout", out value3) && value2.TryGetProperty("contentData", out value3))
						{
							ProcessBlocksForLinks(value2.GetRawText(), propertyAlias, propertyName, tabName, result, depth + 1);
						}
						else if (value2.TryGetProperty("url", out value3) || value2.TryGetProperty("udi", out value3) || value2.TryGetProperty("unique", out value3))
						{
							ProcessUrlPickerItem(value2, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
						}
					}
					else
					{
						if (value2.ValueKind != JsonValueKind.String)
						{
							continue;
						}
						string text = value2.GetString();
						if (string.IsNullOrWhiteSpace(text))
						{
							continue;
						}
						string text2 = text.Trim();
						if (text2.StartsWith('{') || text2.StartsWith('['))
						{
							try
							{
								using JsonDocument jsonDocument2 = JsonDocument.Parse(text2);
								if (jsonDocument2.RootElement.TryGetProperty("layout", out value3) && jsonDocument2.RootElement.TryGetProperty("contentData", out value3))
								{
									ProcessBlocksForLinks(text2, propertyAlias, propertyName, tabName, result, depth + 1);
									continue;
								}
								value3 = jsonDocument2.RootElement;
								if (value3.ValueKind != JsonValueKind.Array)
								{
									continue;
								}
								value3 = jsonDocument2.RootElement;
								foreach (JsonElement item4 in value3.EnumerateArray())
								{
									if (item4.ValueKind == JsonValueKind.Object && (item4.TryGetProperty("url", out value3) || item4.TryGetProperty("udi", out value3) || item4.TryGetProperty("unique", out value3)))
									{
										ProcessUrlPickerItem(item4, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
									}
								}
							}
							catch (JsonException)
							{
							}
						}
						else if (text2.Contains("<a ") || text2.Contains("<a\n") || text2.Contains("<a\r"))
						{
							ProcessRteValue(text2, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
						}
						else if (text2.Contains("umb://document/"))
						{
							ProcessContentPickerValue(text2, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
						}
					}
				}
			}
		}
		catch (JsonException exception)
		{
			_logger.LogWarning(exception, "Failed to parse block JSON for link analysis");
		}
	}

	private static bool IsBlockListEditor(string? editorAlias)
	{
		return string.Equals(editorAlias, "Umbraco.BlockList", StringComparison.OrdinalIgnoreCase)
			|| string.Equals(editorAlias, "Umbraco.SingleBlock", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsBlockGridEditor(string? editorAlias)
	{
		if (!string.Equals(editorAlias, "Umbraco.BlockGrid", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(editorAlias, "Umbraco.BlockGrid", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	/// <remarks>
	/// Pattern:<br />
	/// <code>href=["']([^"']+)["']</code><br />
	/// Options:<br />
	/// <code>RegexOptions.IgnoreCase</code><br />
	/// Explanation:<br />
	/// <code>
	/// ○ Match a character in the set [Hh].<br />
	/// ○ Match a character in the set [Rr].<br />
	/// ○ Match a character in the set [Ee].<br />
	/// ○ Match a character in the set [Ff].<br />
	/// ○ Match '='.<br />
	/// ○ Match a character in the set ["'].<br />
	/// ○ 1st capture group.<br />
	///     ○ Match a character in the set [^"'] atomically at least once.<br />
	/// ○ Match a character in the set ["'].<br />
	/// </code>
	/// </remarks>
	[GeneratedRegex("href=[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase)]
	private static partial Regex HrefRegex();
}

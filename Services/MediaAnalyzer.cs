using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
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
/// Analyzes media references in content properties, including Media Picker values
/// and media inside Block Lists/Grids. Checks for Trashed media, Missing references, and file health.
/// </summary>
public class MediaAnalyzer : IMediaAnalyzer
{
	private readonly IEntityService _entityService;

	private readonly IContentTypeService _contentTypeService;

	private readonly IMediaService _mediaService;

	private readonly PageInspectorOptions _options;

	private readonly ILogger<MediaAnalyzer> _logger;

	private readonly Dictionary<Guid, IMedia?> _mediaCache = new Dictionary<Guid, IMedia>();

	private static readonly HashSet<string> MediaPickerAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Umbraco.MediaPicker3", "Umbraco.MediaPicker", "Umbraco.MediaPicker.Single" };

	private static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg", ".bmp", ".tiff", ".tif", ".ico",
		".avif"
	};

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.MediaAnalyzer" /> class.
	/// </summary>
	public MediaAnalyzer(IEntityService entityService, IContentTypeService contentTypeService, IMediaService mediaService, IOptions<PageInspectorOptions> options, ILogger<MediaAnalyzer> logger)
	{
		_entityService = entityService;
		_contentTypeService = contentTypeService;
		_mediaService = mediaService;
		_options = options.Value;
		_logger = logger;
	}

	/// <inheritdoc />
	public MediaInspectionResult Analyze(IContent content)
	{
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Invalid comparison between Unknown and I4
		MediaInspectionResult mediaInspectionResult = new MediaInspectionResult();
		_mediaCache.Clear();
		try
		{
			IContentType val = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(((IContentBase)content).ContentTypeId);
			if (val == null)
			{
				return mediaInspectionResult;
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
				if (val2 != null)
				{
					string propertyEditorAlias = propertyType.PropertyEditorAlias;
					string json = val2.GetValue((string)null, (string)null, false)?.ToString();
					dictionary.TryGetValue(propertyType.Alias, out var value2);
					if (IsMediaPickerEditor(propertyEditorAlias))
					{
						ProcessMediaPickerValue(json, propertyType.Alias, propertyType.Name ?? propertyType.Alias, value2, mediaInspectionResult);
					}
					else if (IsBlockListEditor(propertyEditorAlias) || IsBlockGridEditor(propertyEditorAlias))
					{
						ProcessBlocksForMedia(json, propertyType.Alias, propertyType.Name ?? propertyType.Alias, value2, mediaInspectionResult, 0);
					}
				}
			}
			mediaInspectionResult.TotalImages = mediaInspectionResult.MediaItems.Count;
			mediaInspectionResult.TrashedImages = mediaInspectionResult.MediaItems.Count((MediaItemInfo m) => m.IsTrashed);
			mediaInspectionResult.MissingImages = mediaInspectionResult.MediaItems.Count((MediaItemInfo m) => m.IsMissing);
			if (mediaInspectionResult.TotalImages > 0)
			{
				mediaInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = "IMAGES_FOUND",
					Message = $"{mediaInspectionResult.TotalImages} image{((mediaInspectionResult.TotalImages != 1) ? "s" : "")} referenced"
				});
			}
			else
			{
				mediaInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Info,
					Code = "NO_IMAGES",
					Message = "No images found"
				});
			}
			if (mediaInspectionResult.TrashedImages > 0)
			{
				mediaInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Error,
					Code = "MEDIA_TRASHED",
					Message = $"{mediaInspectionResult.TrashedImages} image{((mediaInspectionResult.TrashedImages != 1) ? "s" : "")} in Recycle Bin"
				});
			}
			if (mediaInspectionResult.MissingImages > 0)
			{
				mediaInspectionResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Error,
					Code = "MEDIA_MISSING",
					Message = $"{mediaInspectionResult.MissingImages} missing / deleted media reference{((mediaInspectionResult.MissingImages != 1) ? "s" : "")}"
				});
			}
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error analyzing media for content {ContentId}", ((IEntity)content).Id);
		}
		return mediaInspectionResult;
	}

	private void ProcessMediaPickerValue(string? json, string propertyAlias, string propertyName, string? tabName, MediaInspectionResult result)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item in rootElement.EnumerateArray())
				{
					ProcessMediaPickerItem(item, propertyAlias, propertyName, tabName, result);
				}
				return;
			}
			if (rootElement.ValueKind == JsonValueKind.Object)
			{
				ProcessMediaPickerItem(rootElement, propertyAlias, propertyName, tabName, result);
			}
			else if (rootElement.ValueKind == JsonValueKind.String)
			{
				string text = rootElement.GetString();
				if (!string.IsNullOrEmpty(text) && Guid.TryParse(text, out var result2))
				{
					ProcessMediaByKey(result2, propertyAlias, propertyName, tabName, result);
				}
			}
		}
		catch (JsonException)
		{
			if (Guid.TryParse(json.Trim(), out var result3))
			{
				ProcessMediaByKey(result3, propertyAlias, propertyName, tabName, result);
			}
		}
	}

	private void ProcessMediaPickerItem(JsonElement item, string propertyAlias, string propertyName, string? tabName, MediaInspectionResult result)
	{
		Guid? guid = null;
		if (item.TryGetProperty("mediaKey", out var value) && value.ValueKind == JsonValueKind.String && Guid.TryParse(value.GetString(), out var result2))
		{
			guid = result2;
		}
		if (!guid.HasValue && item.TryGetProperty("key", out var value2) && value2.ValueKind == JsonValueKind.String && Guid.TryParse(value2.GetString(), out var result3))
		{
			guid = result3;
		}
		if (guid.HasValue)
		{
			ProcessMediaByKey(guid.Value, propertyAlias, propertyName, tabName, result);
		}
	}

	private void ProcessMediaByKey(Guid mediaKey, string propertyAlias, string propertyName, string? tabName, MediaInspectionResult result)
	{
		IMedia mediaCached = GetMediaCached(mediaKey);
		if (mediaCached == null)
		{
			result.MediaItems.Add(new MediaItemInfo
			{
				Name = "Deleted / Missing Media",
				Key = mediaKey,
				Extension = null,
				IsMissing = true,
				Status = "Missing",
				FoundInProperty = propertyName,
				PropertyAlias = propertyAlias,
				TabName = tabName
			});
			result.Issues.Add(new InspectionIssue
			{
				Severity = InspectionSeverity.Error,
				Code = "MEDIA_MISSING",
				Message = "Missing media reference in '" + propertyName + "'",
				PropertyAlias = propertyAlias,
				PropertyName = propertyName,
				TabName = tabName
			});
			return;
		}
		string mediaExtension = GetMediaExtension(mediaCached);
		if (!IsImageExtension(mediaExtension))
		{
			return;
		}
		if (((ITreeEntity)mediaCached).Trashed)
		{
			result.MediaItems.Add(new MediaItemInfo
			{
				Name = (((ITreeEntity)mediaCached).Name ?? "Unnamed Image"),
				Key = mediaKey,
				Extension = mediaExtension,
				IsTrashed = true,
				Status = "Trashed",
				FoundInProperty = propertyName,
				PropertyAlias = propertyAlias,
				TabName = tabName
			});
			result.Issues.Add(new InspectionIssue
			{
				Severity = InspectionSeverity.Error,
				Code = "MEDIA_TRASHED",
				Message = $"Image '{((ITreeEntity)mediaCached).Name}' in '{propertyName}' is in the Recycle Bin",
				PropertyAlias = propertyAlias,
				PropertyName = propertyName,
				TabName = tabName
			});
			return;
		}
		long? fileSizeBytes = null;
		if (((IContentBase)mediaCached).HasProperty("umbracoBytes"))
		{
			object value = ((IContentBase)mediaCached).GetValue("umbracoBytes", (string)null, (string)null, false);
			long result2;
			if (value is long value2)
			{
				fileSizeBytes = value2;
			}
			else if (value != null && long.TryParse(value.ToString(), out result2))
			{
				fileSizeBytes = result2;
			}
		}
		int? width = null;
		if (((IContentBase)mediaCached).HasProperty("umbracoWidth"))
		{
			object value3 = ((IContentBase)mediaCached).GetValue("umbracoWidth", (string)null, (string)null, false);
			int result3;
			if (value3 is int value4)
			{
				width = value4;
			}
			else if (value3 != null && int.TryParse(value3.ToString(), out result3))
			{
				width = result3;
			}
		}
		int? height = null;
		if (((IContentBase)mediaCached).HasProperty("umbracoHeight"))
		{
			object value5 = ((IContentBase)mediaCached).GetValue("umbracoHeight", (string)null, (string)null, false);
			int result4;
			if (value5 is int value6)
			{
				height = value6;
			}
			else if (value5 != null && int.TryParse(value5.ToString(), out result4))
			{
				height = result4;
			}
		}
		string status = (string.IsNullOrWhiteSpace(((IContentBase)mediaCached).HasProperty("umbracoFile") ? ((IContentBase)mediaCached).GetValue<string>("umbracoFile", (string)null, (string)null, false) : null) ? "NoFile" : "Available");
		result.MediaItems.Add(new MediaItemInfo
		{
			Name = (((ITreeEntity)mediaCached).Name ?? "Unnamed Image"),
			Key = mediaKey,
			Extension = mediaExtension,
			Status = status,
			FileSizeBytes = fileSizeBytes,
			Width = width,
			Height = height,
			FoundInProperty = propertyName,
			PropertyAlias = propertyAlias,
			TabName = tabName
		});
	}

	private void ProcessBlocksForMedia(string? json, string propertyAlias, string propertyName, string? tabName, MediaInspectionResult result, int depth)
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
							if (item3.ValueKind == JsonValueKind.Object && (item3.TryGetProperty("mediaKey", out value3) || item3.TryGetProperty("key", out value3)))
							{
								ProcessMediaPickerItem(item3, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
							}
						}
					}
					else if (value2.ValueKind == JsonValueKind.Object)
					{
						if (value2.TryGetProperty("layout", out value3) && value2.TryGetProperty("contentData", out value3))
						{
							ProcessBlocksForMedia(value2.GetRawText(), propertyAlias, propertyName, tabName, result, depth + 1);
						}
						else if (value2.TryGetProperty("mediaKey", out value3))
						{
							ProcessMediaPickerItem(value2, propertyAlias, propertyName + " › " + item2.Name, tabName, result);
						}
					}
					else
					{
						if (value2.ValueKind != JsonValueKind.String)
						{
							continue;
						}
						string text = value2.GetString();
						if (string.IsNullOrWhiteSpace(text) || !text.TrimStart().StartsWith('{'))
						{
							continue;
						}
						try
						{
							using JsonDocument jsonDocument2 = JsonDocument.Parse(text);
							if (jsonDocument2.RootElement.TryGetProperty("layout", out value3) && jsonDocument2.RootElement.TryGetProperty("contentData", out value3))
							{
								ProcessBlocksForMedia(text, propertyAlias, propertyName, tabName, result, depth + 1);
							}
						}
						catch (JsonException)
						{
						}
					}
				}
			}
		}
		catch (JsonException exception)
		{
			_logger.LogWarning(exception, "Failed to parse block JSON for media analysis");
		}
	}

	private IMedia? GetMediaCached(Guid key)
	{
		if (_mediaCache.TryGetValue(key, out IMedia value))
		{
			return value;
		}
		IMedia byId = _entityService.GetMedia(_mediaService, key);
		_mediaCache[key] = byId;
		return byId;
	}

	private static string? GetMediaExtension(IMedia media)
	{
		if (((IContentBase)media).HasProperty("umbracoExtension"))
		{
			return ((IContentBase)media).GetValue<string>("umbracoExtension", (string)null, (string)null, false);
		}
		if (((IContentBase)media).HasProperty("umbracoFile"))
		{
			string value = ((IContentBase)media).GetValue<string>("umbracoFile", (string)null, (string)null, false);
			if (!string.IsNullOrEmpty(value))
			{
				return Path.GetExtension(value);
			}
		}
		return null;
	}

	private static bool IsImageExtension(string? extension)
	{
		if (string.IsNullOrEmpty(extension))
		{
			return true;
		}
		if (!extension.StartsWith('.'))
		{
			extension = "." + extension;
		}
		return ImageExtensions.Contains(extension);
	}

	private static bool IsMediaPickerEditor(string? editorAlias)
	{
		if (string.IsNullOrEmpty(editorAlias))
		{
			return false;
		}
		return MediaPickerAliases.Contains(editorAlias);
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
}

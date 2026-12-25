using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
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
/// Analyzes the complete page structure including all property groups, tabs,
/// properties, and nested structures dynamically for any document type.
/// Merges composition groups and maintains exact Backoffice display order.
/// </summary>
public class StructureAnalyzer : IStructureAnalyzer
{
	private class GroupAccumulator
	{
		public string Name { get; set; } = string.Empty;

		public string? TabName { get; set; }

		public int SortOrder { get; set; } = int.MaxValue;

		public List<(IPropertyType PropType, bool IsComposition)> Properties { get; set; } = new List<(IPropertyType, bool)>();
	}

	private static readonly Regex HtmlTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);

	private static readonly ConcurrentDictionary<string, string> GeoCodeCache = new ConcurrentDictionary<string, string>();

	private static readonly HttpClient GeoHttpClient = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(2.5),
		DefaultRequestHeaders = { { "User-Agent", "UmbracoPageInspector/1.0" } }
	};

	private readonly IEntityService _entityService;

	private readonly IContentTypeService _contentTypeService;

	private readonly IContentService _contentService;

	private readonly IMediaService _mediaService;

	private readonly PageInspectorOptions _options;

	private readonly ILogger<StructureAnalyzer> _logger;

	private readonly ConcurrentDictionary<Guid, string> _contentTypeNameCache = new ConcurrentDictionary<Guid, string>();

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.StructureAnalyzer" /> class.
	/// </summary>
	public StructureAnalyzer(IEntityService entityService, IContentTypeService contentTypeService, IContentService contentService, IMediaService mediaService, IOptions<PageInspectorOptions> options, ILogger<StructureAnalyzer> logger)
	{
		_entityService = entityService;
		_contentTypeService = contentTypeService;
		_contentService = contentService;
		_mediaService = mediaService;
		_options = options.Value;
		_logger = logger;
	}

	/// <inheritdoc />
	public PageStructureNode Analyze(IContent content)
	{
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Invalid comparison between Unknown and I4
		PageStructureNode pageStructureNode = new PageStructureNode
		{
			Name = (((ITreeEntity)content).Name ?? "Untitled"),
			NodeType = "Root"
		};
		try
		{
			IContentType val = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(((IContentBase)content).ContentTypeId);
			if (val == null)
			{
				return pageStructureNode;
			}
			List<PropertyGroup> list = ((IContentTypeComposition)val).CompositionPropertyGroups.ToList();
			List<IPropertyType> source = ((IContentTypeComposition)val).CompositionPropertyTypes.ToList();
			HashSet<int> hashSet = ((IEnumerable<PropertyGroup>)((IContentTypeBase)val).PropertyGroups).Select((PropertyGroup g) => ((EntityBase)g).Id).ToHashSet();
			HashSet<string> processedAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, GroupAccumulator> dictionary = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

			Dictionary<string, string> tabAliasToName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (PropertyGroup g in list)
			{
				if ((int)g.Type == 1 && !string.IsNullOrWhiteSpace(g.Alias) && !string.IsNullOrWhiteSpace(g.Name))
				{
					tabAliasToName[g.Alias.Trim()] = g.Name.Trim();
				}
			}

			foreach (PropertyGroup item5 in list)
			{
				string text = (string.IsNullOrWhiteSpace(item5.Name) ? "Content" : item5.Name.Trim());
				string? resolvedTabName = null;
				if ((int)item5.Type == 1)
				{
					resolvedTabName = text;
				}
				else if (!string.IsNullOrWhiteSpace(item5.Alias) && item5.Alias.Contains('/'))
				{
					string parentTabAlias = item5.Alias.Split('/')[0].Trim();
					if (tabAliasToName.TryGetValue(parentTabAlias, out var parentTabName))
					{
						resolvedTabName = parentTabName;
					}
					else
					{
						resolvedTabName = parentTabAlias;
					}
				}

				if (!dictionary.TryGetValue(text, out var value))
				{
					value = (dictionary[text] = new GroupAccumulator
					{
						Name = text,
						TabName = resolvedTabName,
						SortOrder = item5.SortOrder
					});
				}
				else if (item5.SortOrder < value.SortOrder)
				{
					value.SortOrder = item5.SortOrder;
				}
				bool item = !hashSet.Contains(((EntityBase)item5).Id);
				foreach (IPropertyType item6 in ((IEnumerable<IPropertyType>)item5.PropertyTypes)?.ToList() ?? new List<IPropertyType>())
				{
					value.Properties.Add((item6, item));
				}
			}
			foreach (GroupAccumulator item7 in dictionary.Values.OrderBy((GroupAccumulator g) => g.SortOrder))
			{
				PageStructureNode pageStructureNode2 = new PageStructureNode
				{
					Name = item7.Name,
					NodeType = "Group",
					GroupName = item7.Name,
					TabName = item7.TabName,
					SortOrder = item7.SortOrder
				};
				foreach (var item8 in (from p in item7.Properties
					orderby p.PropType.SortOrder, (!p.IsComposition) ? 1 : 0
					select p).ToList())
				{
					IPropertyType item2 = item8.Item1;
					if (processedAliases.Add(item2.Alias))
					{
						PageStructureNode item3 = BuildPropertyNode(content, item2, item7.Name, pageStructureNode2.TabName, 1);
						pageStructureNode2.Children.Add(item3);
					}
				}
				if (pageStructureNode2.Children.Count > 0)
				{
					pageStructureNode.Children.Add(pageStructureNode2);
				}
			}
			List<IPropertyType> list2 = (from p in source
				where !processedAliases.Contains(p.Alias)
				orderby p.SortOrder
				select p).ToList();
			if (list2.Count > 0)
			{
				PageStructureNode pageStructureNode3 = new PageStructureNode
				{
					Name = "General",
					NodeType = "Group",
					GroupName = "General",
					SortOrder = 9999
				};
				foreach (IPropertyType item9 in list2)
				{
					PageStructureNode item4 = BuildPropertyNode(content, item9, "General", null, 1);
					pageStructureNode3.Children.Add(item4);
				}
				pageStructureNode.Children.Add(pageStructureNode3);
			}
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error analyzing page structure for content {ContentId}", ((IEntity)content).Id);
		}
		return pageStructureNode;
	}

	private PageStructureNode BuildPropertyNode(IContent content, IPropertyType propertyType, string groupName, string? tabName, int depth)
	{
		IProperty? obj = ((IEnumerable<IProperty>)((IContentBase)content).Properties).FirstOrDefault((IProperty p) => string.Equals(p.Alias, propertyType.Alias, StringComparison.OrdinalIgnoreCase));
		object obj2 = ((obj != null) ? obj.GetValue((string)null, (string)null, false) : null);
		string text = propertyType.PropertyEditorAlias ?? string.Empty;
		string text2 = obj2?.ToString() ?? string.Empty;
		PageStructureNode pageStructureNode = new PageStructureNode
		{
			Name = ((!string.IsNullOrWhiteSpace(propertyType.Name)) ? propertyType.Name : propertyType.Alias),
			PropertyAlias = propertyType.Alias,
			GroupName = groupName,
			TabName = tabName,
			EditorAlias = text,
			IsMandatory = propertyType.Mandatory,
			SortOrder = propertyType.SortOrder,
			NodeType = "Property"
		};
		if (text.Contains("TrueFalse", StringComparison.OrdinalIgnoreCase) || text.Contains("Boolean", StringComparison.OrdinalIgnoreCase))
		{
			pageStructureNode.NodeType = "Boolean";
			bool flag = text2.Trim() == "1" || text2.Equals("true", StringComparison.OrdinalIgnoreCase);
			pageStructureNode.IsEmpty = false;
			pageStructureNode.ValueSummary = (flag ? "Toggle ON" : "Toggle OFF");
			return pageStructureNode;
		}
		if (IsBlockListEditor(text))
		{
			pageStructureNode.NodeType = "BlockList";
			if (!string.IsNullOrWhiteSpace(text2))
			{
				ProcessBlockListValue(text2, pageStructureNode, depth + 1);
			}
			int num = pageStructureNode.Children.Sum((PageStructureNode c) => c.Count ?? 1);
			if (num > 0)
			{
				pageStructureNode.ValueSummary = $"{num} block{((num != 1) ? "s" : "")}";
				pageStructureNode.IsEmpty = false;
			}
			else
			{
				pageStructureNode.ValueSummary = "(empty)";
				pageStructureNode.IsEmpty = true;
			}
			return pageStructureNode;
		}
		if (IsBlockGridEditor(text))
		{
			pageStructureNode.NodeType = "BlockGrid";
			if (!string.IsNullOrWhiteSpace(text2))
			{
				ProcessBlockGridValue(text2, pageStructureNode, depth + 1);
			}
			int num2 = pageStructureNode.Children.Sum((PageStructureNode c) => c.Count ?? 1);
			if (num2 > 0)
			{
				pageStructureNode.ValueSummary = $"{num2} block{((num2 != 1) ? "s" : "")}";
				pageStructureNode.IsEmpty = false;
			}
			else
			{
				pageStructureNode.ValueSummary = "(empty)";
				pageStructureNode.IsEmpty = true;
			}
			return pageStructureNode;
		}
		if (pageStructureNode.IsEmpty = IsPropertyValueEmpty(obj2))
		{
			pageStructureNode.ValueSummary = "(empty)";
			return pageStructureNode;
		}
		if (text.Contains("MediaPicker", StringComparison.OrdinalIgnoreCase))
		{
			pageStructureNode.NodeType = "Media";
			pageStructureNode.ValueSummary = FormatMediaValueSummary(text2);
			return pageStructureNode;
		}
		if (text.Contains("UrlPicker", StringComparison.OrdinalIgnoreCase))
		{
			pageStructureNode.NodeType = "Link";
			pageStructureNode.ValueSummary = FormatLinkValueSummary(text2);
			return pageStructureNode;
		}
		if (text.Contains("TinyMCE", StringComparison.OrdinalIgnoreCase) || text.Contains("RichText", StringComparison.OrdinalIgnoreCase) || text.Contains("TipTap", StringComparison.OrdinalIgnoreCase))
		{
			pageStructureNode.NodeType = "RichText";
			string text3 = ExtractRichText(text2);
			if (string.IsNullOrWhiteSpace(text3))
			{
				pageStructureNode.IsEmpty = true;
				pageStructureNode.ValueSummary = "(empty)";
			}
			else
			{
				pageStructureNode.ValueSummary = FormatTextSummary(text3);
			}
			return pageStructureNode;
		}
		if (text.Contains("Map", StringComparison.OrdinalIgnoreCase) || text.Contains("Osm", StringComparison.OrdinalIgnoreCase) || text.Contains("Geo", StringComparison.OrdinalIgnoreCase) || text.Contains("Location", StringComparison.OrdinalIgnoreCase) || text.Contains("Coordinate", StringComparison.OrdinalIgnoreCase))
		{
			pageStructureNode.NodeType = "Map";
			pageStructureNode.ValueSummary = FormatMapValueSummary(text2);
			if (pageStructureNode.ValueSummary == "(empty)")
			{
				pageStructureNode.IsEmpty = true;
			}
			return pageStructureNode;
		}
		if (text.Contains("Tags", StringComparison.OrdinalIgnoreCase) || text.Contains("MultipleTextstring", StringComparison.OrdinalIgnoreCase) || text.Contains("MultiNodeTreePicker", StringComparison.OrdinalIgnoreCase) || text.Contains("MemberPicker", StringComparison.OrdinalIgnoreCase) || text.Contains("ContentPicker", StringComparison.OrdinalIgnoreCase) || text.Contains("DocumentPicker", StringComparison.OrdinalIgnoreCase))
		{
			pageStructureNode.ValueSummary = FormatPickerSummary(text2);
			if (pageStructureNode.ValueSummary == "(empty)")
			{
				pageStructureNode.IsEmpty = true;
			}
			return pageStructureNode;
		}
		pageStructureNode.ValueSummary = FormatTextSummary(text2);
		return pageStructureNode;
	}

	private static bool IsPropertyValueEmpty(object? value)
	{
		if (value == null)
		{
			return true;
		}
		if (value is string text)
		{
			string text2 = text.Trim();
			if (string.IsNullOrWhiteSpace(text2))
			{
				return true;
			}
			switch (text2)
			{
			case "[]":
			case "{}":
			case "null":
				return true;
			default:
				if (text2.StartsWith('{') && text2.EndsWith('}'))
				{
					try
					{
						using JsonDocument jsonDocument = JsonDocument.Parse(text2);
						if (jsonDocument.RootElement.TryGetProperty("layout", out var value2) && value2.ValueKind == JsonValueKind.Object)
						{
							bool flag = false;
							foreach (JsonProperty item in value2.EnumerateObject())
							{
								if (item.Value.ValueKind == JsonValueKind.Array && item.Value.GetArrayLength() > 0)
								{
									flag = true;
									break;
								}
							}
							if (!flag)
							{
								return true;
							}
						}
					}
					catch
					{
					}
				}
				return false;
			}
		}
		string text3 = value.ToString()?.Trim();
		if (string.IsNullOrWhiteSpace(text3))
		{
			return true;
		}
		switch (text3)
		{
		case "[]":
		case "{}":
		case "null":
			return true;
		default:
			return false;
		}
	}

	private string ResolveSingleUdiOrGuid(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return string.Empty;
		}
		string text = input.Trim();
		if (text.StartsWith("umb://document/", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(text.Substring("umb://document/".Length).Trim(), out var result))
		{
			IContent byId = _entityService.GetContent(_contentService, result);
			if (byId != null && !string.IsNullOrWhiteSpace(((ITreeEntity)byId).Name))
			{
				return ((ITreeEntity)byId).Name;
			}
		}
		if (text.StartsWith("umb://media/", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(text.Substring("umb://media/".Length).Trim(), out var result2))
		{
			IMedia byId2 = _entityService.GetMedia(_mediaService, result2);
			if (byId2 != null && !string.IsNullOrWhiteSpace(((ITreeEntity)byId2).Name))
			{
				return ((ITreeEntity)byId2).Name;
			}
		}
		if (Guid.TryParse(text, out var result3))
		{
			IContent byId3 = _entityService.GetContent(_contentService, result3);
			if (byId3 != null && !string.IsNullOrWhiteSpace(((ITreeEntity)byId3).Name))
			{
				return ((ITreeEntity)byId3).Name;
			}
			IMedia byId4 = _entityService.GetMedia(_mediaService, result3);
			if (byId4 != null && !string.IsNullOrWhiteSpace(((ITreeEntity)byId4).Name))
			{
				return ((ITreeEntity)byId4).Name;
			}
		}
		return string.Empty;
	}

	private string ResolveUdiOrGuidName(string strVal)
	{
		if (string.IsNullOrWhiteSpace(strVal))
		{
			return "(empty)";
		}
		string text = strVal.Trim();
		if (text.StartsWith('[') && text.EndsWith(']'))
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(text);
				if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
				{
					List<string> list = new List<string>();
					foreach (JsonElement item in jsonDocument.RootElement.EnumerateArray())
					{
						if (item.ValueKind == JsonValueKind.String)
						{
							string text2 = item.GetString();
							if (!string.IsNullOrWhiteSpace(text2))
							{
								string text3 = ResolveSingleUdiOrGuid(text2);
								list.Add((!string.IsNullOrWhiteSpace(text3)) ? text3 : text2);
							}
						}
						else if (item.ValueKind == JsonValueKind.Number || item.ValueKind == JsonValueKind.True || item.ValueKind == JsonValueKind.False)
						{
							list.Add(item.ToString());
						}
					}
					if (list.Count > 0)
					{
						if (list.Count <= 3)
						{
							return string.Join(", ", list);
						}
						return $"{list.Count} items: {string.Join(", ", list.Take(2))}...";
					}
					return "(empty)";
				}
			}
			catch
			{
			}
		}
		if (text.Contains(','))
		{
			List<string> list2 = (from p in text.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries)
				select p.Trim() into p
				where !string.IsNullOrEmpty(p)
				select p).ToList();
			List<string> list3 = new List<string>();
			foreach (string item2 in list2)
			{
				string text4 = ResolveSingleUdiOrGuid(item2);
				list3.Add((!string.IsNullOrWhiteSpace(text4)) ? text4 : item2);
			}
			if (list3.Count > 0)
			{
				if (list3.Count <= 3)
				{
					return string.Join(", ", list3);
				}
				return $"{list3.Count} items: {string.Join(", ", list3.Take(2))}...";
			}
		}
		string text5 = ResolveSingleUdiOrGuid(text);
		if (!string.IsNullOrWhiteSpace(text5))
		{
			return text5;
		}
		return FormatTextSummary(text);
	}

	private static string ExtractRichText(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return string.Empty;
		}
		string text = input.Trim();
		if (text.StartsWith('{') && text.EndsWith('}'))
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(text);
				if (jsonDocument.RootElement.TryGetProperty("markup", out var value) && value.ValueKind == JsonValueKind.String)
				{
					text = value.GetString() ?? string.Empty;
				}
			}
			catch
			{
			}
		}
		return StripHtml(text);
	}

	private static string? ResolveLocationName(double lat, double lng)
	{
		string key = $"{lat:F4},{lng:F4}";
		if (GeoCodeCache.Count >= 1000)
		{
			GeoCodeCache.Clear();
		}
		if (GeoCodeCache.TryGetValue(key, out string value))
		{
			return value;
		}
		try
		{
			string requestUri = $"https://nominatim.openstreetmap.org/reverse?lat={lat.ToString(CultureInfo.InvariantCulture)}&lon={lng.ToString(CultureInfo.InvariantCulture)}&format=json&zoom=10";
			using JsonDocument jsonDocument = JsonDocument.Parse(GeoHttpClient.GetStringAsync(requestUri).GetAwaiter().GetResult());
			JsonElement rootElement = jsonDocument.RootElement;
			string text = null;
			string text2 = null;
			if (rootElement.TryGetProperty("address", out var value2) && value2.ValueKind == JsonValueKind.Object)
			{
				string[] array = new string[6] { "city", "town", "village", "municipality", "suburb", "county" };
				foreach (string propertyName in array)
				{
					if (value2.TryGetProperty(propertyName, out var value3) && !string.IsNullOrWhiteSpace(value3.GetString()))
					{
						text = value3.GetString();
						break;
					}
				}
				if (value2.TryGetProperty("country", out var value4))
				{
					text2 = value4.GetString();
				}
			}
			if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(text2))
			{
				string text3 = text + ", " + text2;
				GeoCodeCache[key] = text3;
				return text3;
			}
			if (!string.IsNullOrEmpty(text))
			{
				GeoCodeCache[key] = text;
				return text;
			}
			if (rootElement.TryGetProperty("name", out var value5) && !string.IsNullOrWhiteSpace(value5.GetString()))
			{
				string text4 = value5.GetString();
				GeoCodeCache[key] = text4;
				return text4;
			}
		}
		catch
		{
		}
		return null;
	}

	private static (double? Lat, double? Lng, string? Zoom, string? Name) ExtractMapCoordinates(JsonElement root)
	{
		string item = null;
		string item2 = null;
		double? lat = null;
		double? lng = null;
		if (root.TryGetProperty("zoom", out var value))
		{
			item = value.ToString();
		}
		string[] array = new string[7] { "address", "name", "city", "label", "formatted_address", "locationName", "title" };
		foreach (string propertyName in array)
		{
			if (root.TryGetProperty(propertyName, out var value2) && value2.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value2.GetString()))
			{
				item2 = value2.GetString().Trim();
				break;
			}
		}
		if (root.TryGetProperty("marker", out var value3) && value3.ValueKind == JsonValueKind.Object)
		{
			TryExtractFromObject(value3);
		}
		if ((!lat.HasValue || !lng.HasValue) && root.TryGetProperty("markers", out var value4) && value4.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item3 in value4.EnumerateArray())
			{
				if (item3.ValueKind == JsonValueKind.Object)
				{
					TryExtractFromObject(item3);
					if (lat.HasValue && lng.HasValue)
					{
						break;
					}
				}
			}
		}
		if ((!lat.HasValue || !lng.HasValue) && root.TryGetProperty("coordinates", out var value5))
		{
			if (value5.ValueKind == JsonValueKind.Object)
			{
				TryExtractFromObject(value5);
			}
			else if (value5.ValueKind == JsonValueKind.Array)
			{
				List<JsonElement> list = value5.EnumerateArray().ToList();
				if (list.Count >= 2 && double.TryParse(list[0].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result) && double.TryParse(list[1].ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result2))
				{
					lat = result;
					lng = result2;
				}
			}
		}
		if ((!lat.HasValue || !lng.HasValue) && root.TryGetProperty("center", out var value6) && value6.ValueKind == JsonValueKind.Object)
		{
			TryExtractFromObject(value6);
		}
		if (!lat.HasValue || !lng.HasValue)
		{
			TryExtractFromObject(root);
		}
		if ((!lat.HasValue || !lng.HasValue) && root.TryGetProperty("boundingBox", out var value7) && value7.ValueKind == JsonValueKind.Object)
		{
			double? num = null;
			double? num2 = null;
			double? num3 = null;
			double? num4 = null;
			if (value7.TryGetProperty("southWestCorner", out var value8) && value8.ValueKind == JsonValueKind.Object)
			{
				if (value8.TryGetProperty("latitude", out var value9) && double.TryParse(value9.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result3))
				{
					num = result3;
				}
				if (value8.TryGetProperty("longitude", out var value10) && double.TryParse(value10.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result4))
				{
					num2 = result4;
				}
			}
			if (value7.TryGetProperty("northEastCorner", out var value11) && value11.ValueKind == JsonValueKind.Object)
			{
				if (value11.TryGetProperty("latitude", out var value12) && double.TryParse(value12.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result5))
				{
					num3 = result5;
				}
				if (value11.TryGetProperty("longitude", out var value13) && double.TryParse(value13.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result6))
				{
					num4 = result6;
				}
			}
			if (num.HasValue && num3.HasValue && num2.HasValue && num4.HasValue)
			{
				lat = (num.Value + num3.Value) / 2.0;
				lng = (num2.Value + num4.Value) / 2.0;
			}
		}
		return (Lat: lat, Lng: lng, Zoom: item, Name: item2);
		void TryExtractFromObject(JsonElement obj)
		{
			if (!lat.HasValue || !lng.HasValue)
			{
				string[] array2 = new string[4] { "latitude", "lat", "latitudeDegrees", "y" };
				foreach (string propertyName2 in array2)
				{
					if (obj.TryGetProperty(propertyName2, out var value14) && double.TryParse(value14.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result7))
					{
						lat = result7;
						break;
					}
				}
				array2 = new string[5] { "longitude", "lng", "lon", "longitudeDegrees", "x" };
				foreach (string propertyName3 in array2)
				{
					if (obj.TryGetProperty(propertyName3, out var value15) && double.TryParse(value15.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result8))
					{
						lng = result8;
						break;
					}
				}
			}
		}
	}

	private string FormatMapValueSummary(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return "(empty)";
		}
		string text = json.Trim();
		if (text.StartsWith('{') && text.EndsWith('}'))
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(text);
				var (num, num2, text2, text3) = ExtractMapCoordinates(jsonDocument.RootElement);
				if (num.HasValue && num2.HasValue)
				{
					double value = num.Value;
					double value2 = num2.Value;
					string text4 = value.ToString("F4", CultureInfo.InvariantCulture);
					string text5 = value2.ToString("F4", CultureInfo.InvariantCulture);
					string value3 = text3 ?? (_options.EnableLocationLookup ? ResolveLocationName(value, value2) : null);
					if (!string.IsNullOrEmpty(value3))
					{
						return $"{value3}\n({text4}, {text5})";
					}
					return (!string.IsNullOrEmpty(text2)) ? $"{text4}, {text5}\n(Zoom {text2})" : (text4 + ", " + text5);
				}
				if (!string.IsNullOrEmpty(text3))
				{
					return text3;
				}
				if (!string.IsNullOrEmpty(text2))
				{
					return "Location Pin (Zoom " + text2 + ")";
				}
				return "Location Set";
			}
			catch
			{
			}
		}
		return FormatTextSummary(text);
	}

	private string FormatTextSummary(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return "(empty)";
		}
		string text2 = text.Trim();
		if (text2.StartsWith('[') && text2.EndsWith(']'))
		{
			try
			{
				using JsonDocument jsonDocument = JsonDocument.Parse(text2);
				if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
				{
					List<string> list = new List<string>();
					foreach (JsonElement item in jsonDocument.RootElement.EnumerateArray())
					{
						if (item.ValueKind == JsonValueKind.String)
						{
							string text3 = item.GetString();
							if (!string.IsNullOrWhiteSpace(text3))
							{
								list.Add(text3);
							}
						}
						else
						{
							list.Add(item.ToString());
						}
					}
					if (list.Count > 0)
					{
						string text4 = string.Join(", ", list);
						if (text4.Length <= 55)
						{
							return text4;
						}
						return text4.Substring(0, 52) + "...";
					}
					return "(empty)";
				}
			}
			catch
			{
			}
		}
		if (text2.StartsWith('{') && text2.EndsWith('}'))
		{
			if (text2.Contains("\"markup\""))
			{
				string text5 = ExtractRichText(text2);
				if (!string.IsNullOrWhiteSpace(text5))
				{
					return FormatTextSummary(text5);
				}
			}
			if (text2.Contains("\"zoom\"") || text2.Contains("\"boundingBox\"") || text2.Contains("\"coordinates\""))
			{
				return FormatMapValueSummary(text2);
			}
		}
		string text6 = text2.Replace("\r", " ").Replace("\n", " ");
		while (text6.Contains("  "))
		{
			text6 = text6.Replace("  ", " ");
		}
		if (text6.Length <= 55)
		{
			return text6;
		}
		return text6.Substring(0, 52) + "...";
	}

	private static string StripHtml(string html)
	{
		if (string.IsNullOrWhiteSpace(html))
		{
			return string.Empty;
		}
		return WebUtility.HtmlDecode(HtmlTagRegex.Replace(html, " ")).Trim();
	}

	private string FormatMediaValueSummary(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return "(empty)";
		}
		if (json.Trim().StartsWith("umb://", StringComparison.OrdinalIgnoreCase))
		{
			return ResolveUdiOrGuidName(json);
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
			{
				int arrayLength = jsonDocument.RootElement.GetArrayLength();
				return (arrayLength > 0) ? $"{arrayLength} image{((arrayLength != 1) ? "s" : "")}" : "(empty)";
			}
		}
		catch
		{
			if (Guid.TryParse(json.Trim(), out var _))
			{
				return ResolveUdiOrGuidName(json);
			}
		}
		return ResolveUdiOrGuidName(json);
	}

	private string FormatLinkValueSummary(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return "(empty)";
		}
		if (json.Trim().StartsWith("umb://", StringComparison.OrdinalIgnoreCase))
		{
			return ResolveUdiOrGuidName(json);
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
			{
				List<JsonElement> list = jsonDocument.RootElement.EnumerateArray().ToList();
				if (list.Count == 0)
				{
					return "(empty)";
				}
				JsonElement jsonElement = list[0];
				if (jsonElement.TryGetProperty("name", out var value) && !string.IsNullOrWhiteSpace(value.GetString()))
				{
					return value.GetString();
				}
				if (jsonElement.TryGetProperty("udi", out var value2) && !string.IsNullOrWhiteSpace(value2.GetString()))
				{
					return ResolveUdiOrGuidName(value2.GetString());
				}
				if (!jsonElement.TryGetProperty("url", out var value3) || string.IsNullOrWhiteSpace(value3.GetString()))
				{
					return $"{list.Count} link{((list.Count != 1) ? "s" : "")}";
				}
				string text = value3.GetString();
				return text.StartsWith("umb://", StringComparison.OrdinalIgnoreCase) ? ResolveUdiOrGuidName(text) : text;
			}
			if (jsonDocument.RootElement.ValueKind == JsonValueKind.Object)
			{
				if (jsonDocument.RootElement.TryGetProperty("name", out var value4) && !string.IsNullOrWhiteSpace(value4.GetString()))
				{
					return value4.GetString();
				}
				if (jsonDocument.RootElement.TryGetProperty("udi", out var value5) && !string.IsNullOrWhiteSpace(value5.GetString()))
				{
					return ResolveUdiOrGuidName(value5.GetString());
				}
			}
		}
		catch
		{
		}
		return ResolveUdiOrGuidName(json);
	}

	private string FormatPickerSummary(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return "(empty)";
		}
		if (json.Trim().StartsWith("umb://", StringComparison.OrdinalIgnoreCase))
		{
			return ResolveUdiOrGuidName(json);
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
			{
				List<JsonElement> list = jsonDocument.RootElement.EnumerateArray().ToList();
				if (list.Count == 0)
				{
					return "(empty)";
				}
				List<string> list2 = (from i in list
					select (i.ValueKind != JsonValueKind.String) ? i.ToString() : ResolveUdiOrGuidName(i.GetString()) into s
					where !string.IsNullOrWhiteSpace(s) && s != "(empty)"
					select s).ToList();
				if (list2.Count > 0)
				{
					return string.Join(", ", list2);
				}
				return $"{list.Count} items";
			}
		}
		catch
		{
		}
		return ResolveUdiOrGuidName(json);
	}

	private void ProcessBlockListValue(string jsonValue, PageStructureNode parent, int depth)
	{
		if (depth >= _options.MaxStructureDepth)
		{
			return;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(jsonValue);
			JsonElement rootElement = jsonDocument.RootElement;
			if (!rootElement.TryGetProperty("layout", out var value) || !rootElement.TryGetProperty("contentData", out var value2))
			{
				return;
			}
			Dictionary<string, JsonElement> dictionary = new Dictionary<string, JsonElement>();
			if (value2.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item in value2.EnumerateArray())
				{
					string blockKey = GetBlockKey(item);
					if (!string.IsNullOrEmpty(blockKey))
					{
						dictionary[blockKey] = item.Clone();
					}
				}
			}
			JsonElement value4;
			if (value.TryGetProperty("Umbraco.BlockList", out var value3) && value3.ValueKind == JsonValueKind.Array)
			{
				ProcessLayoutItems(value3, dictionary, parent, depth);
			}
			else if (value.TryGetProperty("Umbraco.SingleBlock", out value4) && value4.ValueKind == JsonValueKind.Array)
			{
				ProcessLayoutItems(value4, dictionary, parent, depth);
			}
		}
		catch (JsonException exception)
		{
			_logger.LogWarning(exception, "Failed to parse Block List JSON");
		}
	}

	private void ProcessBlockGridValue(string jsonValue, PageStructureNode parent, int depth)
	{
		if (depth >= _options.MaxStructureDepth)
		{
			return;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(jsonValue);
			JsonElement rootElement = jsonDocument.RootElement;
			if (!rootElement.TryGetProperty("layout", out var value) || !rootElement.TryGetProperty("contentData", out var value2))
			{
				return;
			}
			Dictionary<string, JsonElement> dictionary = new Dictionary<string, JsonElement>();
			if (value2.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item in value2.EnumerateArray())
				{
					string blockKey = GetBlockKey(item);
					if (!string.IsNullOrEmpty(blockKey))
					{
						dictionary[blockKey] = item.Clone();
					}
				}
			}
			JsonElement value4;
			if (value.TryGetProperty("Umbraco.BlockGrid", out var value3) && value3.ValueKind == JsonValueKind.Array)
			{
				ProcessBlockGridLayoutItems(value3, dictionary, parent, depth);
			}
			else if (value.TryGetProperty("Umbraco.BlockGrid", out value4) && value4.ValueKind == JsonValueKind.Array)
			{
				ProcessBlockGridLayoutItems(value4, dictionary, parent, depth);
			}
		}
		catch (JsonException exception)
		{
			_logger.LogWarning(exception, "Failed to parse Block Grid JSON");
		}
	}

	private void ProcessLayoutItems(JsonElement layoutArray, Dictionary<string, JsonElement> contentDataMap, PageStructureNode parent, int depth)
	{
		List<(string, int, JsonElement?)> list = new List<(string, int, JsonElement?)>();
		string text = null;
		int num = 0;
		JsonElement? item = null;
		foreach (JsonElement item5 in layoutArray.EnumerateArray())
		{
			string layoutContentKey = GetLayoutContentKey(item5);
			string text2 = "Unknown Block";
			if (!string.IsNullOrEmpty(layoutContentKey) && contentDataMap.TryGetValue(layoutContentKey, out var value))
			{
				text2 = GetContentTypeName(value);
			}
			if (text2 == text)
			{
				num++;
				continue;
			}
			if (text != null)
			{
				list.Add((text, num, item));
			}
			text = text2;
			num = 1;
			item = ((!string.IsNullOrEmpty(layoutContentKey) && contentDataMap.ContainsKey(layoutContentKey)) ? new JsonElement?(contentDataMap[layoutContentKey]) : ((JsonElement?)null));
		}
		if (text != null)
		{
			list.Add((text, num, item));
		}
		foreach (var item6 in list)
		{
			string item2 = item6.Item1;
			int item3 = item6.Item2;
			JsonElement? item4 = item6.Item3;
			PageStructureNode pageStructureNode = new PageStructureNode
			{
				Name = item2,
				NodeType = "Block",
				Count = ((item3 > 1) ? new int?(item3) : ((int?)null)),
				ValueSummary = ((item3 > 1) ? $"{item3} items" : "1 item")
			};
			if (item4.HasValue)
			{
				ProcessBlockContentProperties(item4.Value, pageStructureNode, depth + 1);
			}
			parent.Children.Add(pageStructureNode);
		}
	}

	private void ProcessBlockGridLayoutItems(JsonElement layoutArray, Dictionary<string, JsonElement> contentDataMap, PageStructureNode parent, int depth)
	{
		List<(string, int, JsonElement?, JsonElement)> list = new List<(string, int, JsonElement?, JsonElement)>();
		string text = null;
		int num = 0;
		JsonElement? item = null;
		JsonElement item2 = default(JsonElement);
		foreach (JsonElement item7 in layoutArray.EnumerateArray())
		{
			string layoutContentKey = GetLayoutContentKey(item7);
			string text2 = "Unknown Block";
			if (!string.IsNullOrEmpty(layoutContentKey) && contentDataMap.TryGetValue(layoutContentKey, out var value))
			{
				text2 = GetContentTypeName(value);
			}
			if (text2 == text)
			{
				num++;
				continue;
			}
			if (text != null)
			{
				list.Add((text, num, item, item2));
			}
			text = text2;
			num = 1;
			item = ((!string.IsNullOrEmpty(layoutContentKey) && contentDataMap.ContainsKey(layoutContentKey)) ? new JsonElement?(contentDataMap[layoutContentKey]) : ((JsonElement?)null));
			item2 = item7;
		}
		if (text != null)
		{
			list.Add((text, num, item, item2));
		}
		foreach (var item8 in list)
		{
			string item3 = item8.Item1;
			int item4 = item8.Item2;
			JsonElement? item5 = item8.Item3;
			JsonElement item6 = item8.Item4;
			PageStructureNode pageStructureNode = new PageStructureNode
			{
				Name = item3,
				NodeType = "Block",
				Count = ((item4 > 1) ? new int?(item4) : ((int?)null)),
				ValueSummary = ((item4 > 1) ? $"{item4} items" : "1 item")
			};
			if (item5.HasValue)
			{
				ProcessBlockContentProperties(item5.Value, pageStructureNode, depth + 1);
			}
			if (item6.TryGetProperty("areas", out var value2) && value2.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item9 in value2.EnumerateArray())
				{
					if (item9.TryGetProperty("items", out var value3) && value3.ValueKind == JsonValueKind.Array)
					{
						ProcessBlockGridLayoutItems(value3, contentDataMap, pageStructureNode, depth + 1);
					}
				}
			}
			parent.Children.Add(pageStructureNode);
		}
	}

	private void ProcessBlockContentProperties(JsonElement blockContent, PageStructureNode parent, int depth)
	{
		if (depth >= _options.MaxStructureDepth)
		{
			return;
		}
		foreach (JsonProperty item in blockContent.EnumerateObject())
		{
			if (item.Name == "contentTypeKey" || item.Name == "key" || item.Name == "udi" || item.Name == "contentTypeAlias")
			{
				continue;
			}
			JsonElement value = item.Value;
			if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("layout", out var value2) && value.TryGetProperty("contentData", out value2))
			{
				PageStructureNode pageStructureNode = new PageStructureNode
				{
					Name = item.Name,
					NodeType = "BlockList"
				};
				ProcessBlockListValue(value.GetRawText(), pageStructureNode, depth + 1);
				parent.Children.Add(pageStructureNode);
			}
			else
			{
				if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
				{
					continue;
				}
				string text = value.GetString();
				if (!text.TrimStart().StartsWith('{'))
				{
					continue;
				}
				try
				{
					using JsonDocument jsonDocument = JsonDocument.Parse(text);
					if (jsonDocument.RootElement.TryGetProperty("layout", out value2) && jsonDocument.RootElement.TryGetProperty("contentData", out value2))
					{
						PageStructureNode pageStructureNode2 = new PageStructureNode
						{
							Name = item.Name,
							NodeType = "BlockList"
						};
						ProcessBlockListValue(text, pageStructureNode2, depth + 1);
						parent.Children.Add(pageStructureNode2);
					}
				}
				catch (JsonException)
				{
				}
			}
		}
	}

	private static string GetBlockKey(JsonElement item)
	{
		if (item.TryGetProperty("key", out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString() ?? string.Empty;
		}
		if (item.TryGetProperty("udi", out var value2) && value2.ValueKind == JsonValueKind.String)
		{
			return value2.GetString() ?? string.Empty;
		}
		return string.Empty;
	}

	private static string GetLayoutContentKey(JsonElement layoutItem)
	{
		if (layoutItem.TryGetProperty("contentKey", out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString() ?? string.Empty;
		}
		if (layoutItem.TryGetProperty("contentUdi", out var value2) && value2.ValueKind == JsonValueKind.String)
		{
			return value2.GetString() ?? string.Empty;
		}
		return string.Empty;
	}

	private string GetContentTypeName(JsonElement blockContent)
	{
		if (blockContent.TryGetProperty("contentTypeAlias", out var value) && value.ValueKind == JsonValueKind.String)
		{
			string text = value.GetString();
			if (!string.IsNullOrEmpty(text))
			{
				return FormatTypeName(text);
			}
		}
		if (blockContent.TryGetProperty("contentTypeKey", out var value2) && value2.ValueKind == JsonValueKind.String && Guid.TryParse(value2.GetString(), out var result))
		{
			if (_contentTypeNameCache.TryGetValue(result, out string value3))
			{
				return value3;
			}
			IContentType val = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(result);
			if (val != null)
			{
				string text2 = ((!string.IsNullOrWhiteSpace(((ITreeEntity)val).Name)) ? ((ITreeEntity)val).Name : FormatTypeName(((IContentTypeBase)val).Alias));
				_contentTypeNameCache[result] = text2;
				return text2;
			}
		}
		string[] array = new string[6] { "heading", "title", "name", "caption", "label", "headline" };
		foreach (string propertyName in array)
		{
			if (blockContent.TryGetProperty(propertyName, out var value4) && value4.ValueKind == JsonValueKind.String)
			{
				string text3 = value4.GetString();
				if (!string.IsNullOrWhiteSpace(text3) && text3.Length <= 40)
				{
					return text3.Trim();
				}
			}
		}
		return "Content Block";
	}

	private static string FormatTypeName(string alias)
	{
		if (string.IsNullOrEmpty(alias))
		{
			return alias;
		}
		List<char> list = new List<char>();
		for (int i = 0; i < alias.Length; i++)
		{
			if (i == 0)
			{
				list.Add(char.ToUpper(alias[i]));
			}
			else if (char.IsUpper(alias[i]))
			{
				list.Add(' ');
				list.Add(alias[i]);
			}
			else
			{
				list.Add(alias[i]);
			}
		}
		return new string(list.ToArray());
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

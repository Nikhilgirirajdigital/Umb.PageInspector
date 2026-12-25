using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Extensions.Logging;
using Umb.PageInspector.Extensions;
using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;

namespace Umb.PageInspector.Services;

/// <summary>
/// Analyzes content status including published state, required and optional field validation.
/// </summary>
public class ContentStatusAnalyzer : IContentStatusAnalyzer
{
	private readonly IContentTypeService _contentTypeService;

	private readonly ILogger<ContentStatusAnalyzer> _logger;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:Umb.PageInspector.Services.ContentStatusAnalyzer" /> class.
	/// </summary>
	public ContentStatusAnalyzer(IContentTypeService contentTypeService, ILogger<ContentStatusAnalyzer> logger)
	{
		_contentTypeService = contentTypeService;
		_logger = logger;
	}

	/// <inheritdoc />
	public ContentStatusResult Analyze(IContent content)
	{
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Invalid comparison between Unknown and I4
		ContentStatusResult contentStatusResult = new ContentStatusResult();
		try
		{
			if (content.IsPublished())
			{
				contentStatusResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = "CONTENT_PUBLISHED",
					Message = "Published"
				});
			}
			else
			{
				contentStatusResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Warning,
					Code = "CONTENT_NOT_PUBLISHED",
					Message = "Not published"
				});
			}
			IContentType val = ((IContentTypeBaseService<IContentType>)(object)_contentTypeService).Get(((IContentBase)content).ContentTypeId);
			if (val == null)
			{
				return contentStatusResult;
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
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			foreach (IPropertyType propertyType in ((IContentTypeComposition)val).CompositionPropertyTypes)
			{
				num3++;
				IProperty? obj = ((IEnumerable<IProperty>)((IContentBase)content).Properties).FirstOrDefault((IProperty p) => p.Alias == propertyType.Alias);
				bool flag = IsPropertyValueEmpty((obj != null) ? obj.GetValue((string)null, (string)null, false) : null);
				dictionary.TryGetValue(propertyType.Alias, out var value2);
				if (propertyType.Mandatory & flag)
				{
					num++;
					contentStatusResult.Issues.Add(new InspectionIssue
					{
						Severity = InspectionSeverity.Error,
						Code = "REQUIRED_PROPERTY_EMPTY",
						Message = "Required field \"" + propertyType.Name + "\" is empty",
						PropertyAlias = propertyType.Alias,
						PropertyName = propertyType.Name,
						TabName = value2
					});
				}
				else if (!propertyType.Mandatory & flag)
				{
					num2++;
					contentStatusResult.Issues.Add(new InspectionIssue
					{
						Severity = InspectionSeverity.Info,
						Code = "OPTIONAL_PROPERTY_EMPTY",
						Message = "Optional field \"" + propertyType.Name + "\" is empty",
						PropertyAlias = propertyType.Alias,
						PropertyName = propertyType.Name,
						TabName = value2
					});
				}
			}
			contentStatusResult.TotalProperties = num3;
			contentStatusResult.EmptyRequiredProperties = num;
			contentStatusResult.EmptyOptionalProperties = num2;
			if (num == 0)
			{
				contentStatusResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Success,
					Code = "REQUIRED_FIELDS_COMPLETE",
					Message = "Required fields complete"
				});
			}
			if (num2 > 0)
			{
				contentStatusResult.Issues.Add(new InspectionIssue
				{
					Severity = InspectionSeverity.Warning,
					Code = "OPTIONAL_FIELDS_EMPTY",
					Message = $"{num2} empty optional field{((num2 != 1) ? "s" : "")}"
				});
			}
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Error analyzing content status for content {ContentId}", ((IEntity)content).Id);
		}
		return contentStatusResult;
	}

	private static bool IsPropertyValueEmpty(object? value)
	{
		if (value == null)
		{
			return true;
		}
		if (value is string value2)
		{
			return string.IsNullOrWhiteSpace(value2);
		}
		string text = value.ToString();
		if (string.IsNullOrWhiteSpace(text))
		{
			return true;
		}
		switch (text.Trim())
		{
		case "[]":
		case "{}":
		case "null":
			return true;
		default:
			return false;
		}
	}
}

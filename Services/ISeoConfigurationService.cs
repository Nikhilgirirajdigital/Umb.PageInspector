using System.Collections.Generic;
using Umb.PageInspector.Models;
using Umbraco.Cms.Core.Models;

namespace Umb.PageInspector.Services;

/// <summary>
/// Service for managing Composition-based SEO configuration and resolving SEO properties for content.
/// </summary>
public interface ISeoConfigurationService
{
	/// <summary>
	/// Gets the current persistent SEO Composition configuration.
	/// </summary>
	SeoCompositionConfig GetConfiguration();

	/// <summary>
	/// Saves the SEO Composition configuration to persistent storage.
	/// </summary>
	void SaveConfiguration(SeoCompositionConfig config);

	/// <summary>
	/// Gets all Compositions available in the Backoffice along with their properties and usage.
	/// </summary>
	List<CompositionMetadataDto> GetCompositions();

	/// <summary>
	/// Gets all supported SEO role definitions for mapping.
	/// </summary>
	List<SeoRoleDefinitionDto> GetRoleDefinitions();

	/// <summary>
	/// Checks if a content item's Document Type uses the configured SEO Composition.
	/// </summary>
	bool ContentUsesSeoComposition(IContent content, out IContentType? contentType);

	/// <summary>
	/// Resolves the effective mapped property aliases for the given content item.
	/// Returns null if the content does not use the configured SEO Composition.
	/// </summary>
	Dictionary<string, string>? ResolveMappedPropertiesForContent(IContent content);
}

using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Umb.PageInspector.Extensions;

/// <summary>
/// Lookups that work with one build on Umbraco 17, 18 and 19. GetById(Guid) and IContent.Published
/// moved to other interfaces in Umbraco 18, so calling them directly compiles against every version
/// but throws MissingMethodException at runtime. GetById(int) and Content.Published are stable.
/// </summary>
internal static class UmbracoCompatibilityExtensions
{
	public static IContent? GetContent(this IEntityService entityService, IContentService contentService, Guid key)
	{
		var id = entityService.GetId(key, UmbracoObjectTypes.Document);
		return id.Success ? contentService.GetById(id.Result) : null;
	}

	public static IMedia? GetMedia(this IEntityService entityService, IMediaService mediaService, Guid key)
	{
		var id = entityService.GetId(key, UmbracoObjectTypes.Media);
		return id.Success ? mediaService.GetById(id.Result) : null;
	}

	public static bool IsPublished(this IContent content) => content is Content { Published: true };
}

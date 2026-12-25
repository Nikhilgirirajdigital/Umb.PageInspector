using Umb.PageInspector.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Umb.PageInspector.Composers;

/// <summary>
/// Automatically registers Page Inspector services with Umbraco.
/// </summary>
public sealed class PageInspectorComposer : IComposer, IDiscoverable
{
	/// <inheritdoc />
	public void Compose(IUmbracoBuilder builder)
	{
		builder.Services.AddPageInspector(builder.Config);
	}
}

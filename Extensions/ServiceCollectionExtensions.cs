using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Umb.PageInspector.Configuration;
using Umb.PageInspector.Services;

namespace Umb.PageInspector.Extensions;

/// <summary>
/// Extension methods for registering Page Inspector services with DI.
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Adds Page Inspector options and core services to the service collection.
	/// </summary>
	/// <param name="services">The service collection.</param>
	/// <param name="configuration">The configuration instance.</param>
	/// <returns>The updated service collection.</returns>
	public static IServiceCollection AddPageInspector(this IServiceCollection services, IConfiguration configuration)
	{
		services.Configure<PageInspectorOptions>(configuration.GetSection("Umbraco:PageInspector"));
		services.AddSingleton<ISeoConfigurationService, SeoConfigurationService>();
		services.AddScoped<IPageInspectorService, PageInspectorService>();
		services.AddScoped<IStructureAnalyzer, StructureAnalyzer>();
		services.AddScoped<IContentStatusAnalyzer, ContentStatusAnalyzer>();
		services.AddScoped<ISeoAnalyzer, SeoAnalyzer>();
		services.AddScoped<IMediaAnalyzer, MediaAnalyzer>();
		services.AddScoped<ILinkAnalyzer, LinkAnalyzer>();
		return services;
	}
}

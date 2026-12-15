using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;

namespace MultiTenant.ApiCore.Versioning
{
    public static class VersioningSetup
    {
        public static void SetupVersioning(
            this IServiceCollection services)
        {
            services
                .AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.ReportApiVersions = true;
                })
                .AddMvc()
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });
        }
    }
}

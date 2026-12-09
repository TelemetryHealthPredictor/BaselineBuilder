using Microsoft.Extensions.Hosting;
using MongoLib;
using ThpUtils.Naming;

namespace BaselineBuilderNew.Build
{
    internal static class HostBuilderExtensions
    {
        public static void AddAppServices(this HostApplicationBuilder builder)
        {
            builder.Services.AddMongoLib(builder.Configuration);
            builder.Services.AddNaming(builder.Configuration);

            builder.Services
                .AddBuilderSettings(builder.Configuration)
                .AddFlightSelection()
                .AddStatePersistence()
                .AddPasses()
                .AddOutput()
                .AddOrchestration();
        }
    }
}

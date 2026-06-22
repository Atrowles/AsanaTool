using AsanaInterface.Config;
using AsanaInterface.Interfaces;
using AsanaInterface.Repository;
using AsanaInterface.Services;
using AsanaTableStorage;
using AsanaTableStorage.Classes;
using AsanaTableStorage.Interfaces;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

[assembly: FunctionsStartup(typeof(AsanaInterface.Startup))]

namespace AsanaInterface
{
    public class Startup : FunctionsStartup
    {
        public override void Configure(IFunctionsHostBuilder builder)
        {
            builder.Services.AddOptions<ConfigSettings>()
                .Configure<IConfiguration>((settings, configuration) =>
                {
                    configuration.GetSection("ConfigSettings").Bind(settings);
                });

            builder.Services.AddOptions<DataSettings>()
                .Configure<IConfiguration>((settings, configuration) =>
                {
                    configuration.GetSection("DataSettings").Bind(settings);
                });


            builder.Services.AddTransient<IAsanaService, AsanaService>();
            builder.Services.AddTransient<IAsanaBase, AsanaBase>();
            builder.Services.AddTransient<ITableStorageRepository, TableStorageRepository>();
        }
    }
}

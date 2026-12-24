using DotMake.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using WinDurango.CoverGenerator.Commands;

namespace WinDurango.CoverGenerator;

internal class Program
{
    private static void Main(string[] args)
    {
        Cli.Ext.ConfigureServices(services =>
        {
            Log.Logger = new LoggerConfiguration()
                        .WriteTo.Console(outputTemplate: Constants.ConsoleOutputTemplate)
                        .CreateLogger();
            
            services.AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.AddSerilog(Log.Logger, dispose: true);
            });
        });
        
        Cli.Run<RootCommand>(args);
    }
}

using Shoko.Abstractions.Plugin;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Renamer.Melon;

public class Plugin : IPlugin, IPluginServiceRegistration
{
    public Guid ID { get; } =
        new("2417d265-b589-4a99-afee-385aa105ffac");

    public string Name => "MelonRenamer";
    public string Description => "Melon Custom Renamer (Linux), heavily inspired by CazzarRenamer";

    public static void RegisterServices(
        IServiceCollection serviceCollection,
        IApplicationPaths applicationPaths)
    {
        // Register custom services here if needed.
    }
}

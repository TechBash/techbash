using TechBash.StaticGen;

var command = args.Length == 0 ? "build" : args[0].ToLowerInvariant();
var root = Directory.GetCurrentDirectory();
var siteRoot = Path.Combine(root, "site");
var outputRoot = Path.Combine(root, "dist");

if (!Directory.Exists(siteRoot))
{
    Console.Error.WriteLine($"Missing required folder: {siteRoot}");
    return 1;
}

var compiler = new StaticSiteCompiler(siteRoot, outputRoot);

switch (command)
{
    case "build":
        await compiler.BuildAsync();
        Console.WriteLine("Build completed.");
        return 0;

    case "serve":
        await compiler.ServeAsync(ParsePort(args, defaultPort: 4281));
        return 0;

    case "all":
        await compiler.BuildAsync();
        Console.WriteLine("Build completed.");
        await compiler.ServeAsync(ParsePort(args, defaultPort: 4281));
        return 0;

    default:
        Console.Error.WriteLine("Unknown command. Use: build | serve | all");
        return 1;
}

static int ParsePort(string[] args, int defaultPort)
{
    var portFlagIndex = Array.FindIndex(args, x => x.Equals("--port", StringComparison.OrdinalIgnoreCase));
    if (portFlagIndex >= 0 && portFlagIndex < args.Length - 1 && int.TryParse(args[portFlagIndex + 1], out var port))
    {
        return port;
    }

    return defaultPort;
}

using System.Text.Json;
using YamlDotNet.Serialization;

namespace TechBash.StaticGen;

public sealed record BlogPostInfo(
    string Title,
    DateTimeOffset Date,
    string Summary,
    string Author,
    IReadOnlyList<string> Tags,
    string Url,
    string SourcePath);

public sealed record ParsedDocument(Dictionary<string, string> Metadata, string Body);

public sealed class SiteDataLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly string _dataRoot;
    private readonly IDeserializer _yaml;
    private readonly Dictionary<string, JsonElement> _cache = new(StringComparer.OrdinalIgnoreCase);

    public SiteDataLoader(string dataRoot)
    {
        _dataRoot = dataRoot;
        _yaml = new DeserializerBuilder().Build();
    }

    public JsonElement GetData(string relativePath)
    {
        if (_cache.TryGetValue(relativePath, out var cached))
        {
            return cached;
        }

        var fullPath = ResolveSafePath(relativePath);
        var text = File.ReadAllText(fullPath);
        var ext = Path.GetExtension(fullPath).ToLowerInvariant();

        JsonElement element;
        if (ext is ".yaml" or ".yml")
        {
            var obj = _yaml.Deserialize<object?>(text);
            var json = JsonSerializer.Serialize(obj, JsonOptions);
            using var doc = JsonDocument.Parse(json);
            element = doc.RootElement.Clone();
        }
        else
        {
            using var doc = JsonDocument.Parse(text, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });
            element = doc.RootElement.Clone();
        }

        _cache[relativePath] = element;
        return element;
    }

    public T? LoadData<T>(string relativePath)
    {
        var element = GetData(relativePath);
        return element.Deserialize<T>(JsonOptions);
    }

    public bool Exists(string relativePath)
    {
        if (!Directory.Exists(_dataRoot))
        {
            return false;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_dataRoot, relativePath));
        return IsInsideRoot(fullPath, _dataRoot) && File.Exists(fullPath);
    }

    private string ResolveSafePath(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_dataRoot, relativePath));
        if (!IsInsideRoot(fullPath, _dataRoot))
        {
            throw new InvalidOperationException($"Data path must stay under data root: {relativePath}");
        }

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Data file not found: {relativePath}", fullPath);
        }

        return fullPath;
    }

    internal static bool IsInsideRoot(string fullPath, string rootPath)
    {
        var normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        var normalizedFull = Path.GetFullPath(fullPath);
        return normalizedFull.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class RazorPageModel
{
    private readonly StaticSiteCompiler _compiler;
    private readonly string _currentFile;
    private readonly Stack<string> _includeStack;

    public RazorPageModel(
        StaticSiteCompiler compiler,
        string currentFile,
        Dictionary<string, string> metadata,
        Stack<string> includeStack,
        SiteDataLoader data,
        IReadOnlyList<BlogPostInfo> blogPosts,
        string currentUrl)
    {
        _compiler = compiler;
        _currentFile = currentFile;
        Metadata = metadata;
        _includeStack = includeStack;
        Data = data;
        BlogPosts = blogPosts;
        CurrentUrl = currentUrl;
    }

    public Dictionary<string, string> Metadata { get; }
    public SiteDataLoader Data { get; }
    public IReadOnlyList<BlogPostInfo> BlogPosts { get; }
    public string CurrentUrl { get; }

    public string Get(string key, string fallback = "")
    {
        return Metadata.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : fallback;
    }

    public Task<string> IncludeAsync(string includePath)
    {
        return _compiler.RenderIncludeAsync(_currentFile, includePath, _includeStack, callerMetadata: Metadata, currentUrl: CurrentUrl);
    }
}

public sealed class RazorTemplateModel
{
    private readonly StaticSiteCompiler _compiler;
    private readonly string _templateFile;
    private readonly Stack<string> _includeStack;

    public RazorTemplateModel(
        StaticSiteCompiler compiler,
        string templateFile,
        string content,
        Dictionary<string, string> metadata,
        string sourcePath,
        string currentUrl,
        bool isMarkdownSource,
        SiteDataLoader data,
        IReadOnlyList<BlogPostInfo> blogPosts)
    {
        _compiler = compiler;
        _templateFile = templateFile;
        Content = content;
        Metadata = metadata;
        SourcePath = sourcePath;
        CurrentUrl = currentUrl;
        IsMarkdownSource = isMarkdownSource;
        Data = data;
        BlogPosts = blogPosts;
        _includeStack = new Stack<string>();
    }

    public string Content { get; }
    public Dictionary<string, string> Metadata { get; }
    public string SourcePath { get; }
    public string CurrentUrl { get; }
    public bool IsMarkdownSource { get; }
    public SiteDataLoader Data { get; }
    public IReadOnlyList<BlogPostInfo> BlogPosts { get; }

    public string Get(string key, string fallback = "")
    {
        return Metadata.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : fallback;
    }

    public Task<string> IncludeAsync(string includePath)
    {
        return _compiler.RenderIncludeAsync(_templateFile, includePath, _includeStack, callerMetadata: Metadata, currentUrl: CurrentUrl);
    }
}

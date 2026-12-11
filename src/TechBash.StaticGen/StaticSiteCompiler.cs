using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Markdig;
using RazorLight;
using YamlDotNet.Serialization;

namespace TechBash.StaticGen;

public sealed class StaticSiteCompiler
{
    private static readonly string[] PageExtensions = [".md", ".markdown", ".html", ".htm", ".cshtml", ".razor"];
    private static readonly Regex TokenRegex = new(@"\{\{\s*(.*?)\s*\}\}", RegexOptions.Compiled);
    private static readonly Regex BlogPathDateRegex = new(
        @"^blog/(?<year>\d{4})/(?<month>\d{2})/(?<day>\d{2})/(?<slug>[^/]+)\.(md|markdown)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly string _siteRoot;
    private readonly string _contentRoot;
    private readonly string _dataRoot;
    private readonly string _staticRoot;
    private readonly string _outputRoot;
    private readonly RazorLightEngine _razor;
    private readonly MarkdownPipeline _markdown;
    private readonly IDeserializer _yaml;

    private SiteDataLoader _dataLoader;
    private IReadOnlyList<BlogPostInfo> _blogPosts = Array.Empty<BlogPostInfo>();

    public StaticSiteCompiler(string siteRoot, string outputRoot)
    {
        _siteRoot = Path.GetFullPath(siteRoot);
        _contentRoot = Path.Combine(_siteRoot, "content");
        _dataRoot = Path.Combine(_siteRoot, "data");
        _staticRoot = Path.Combine(_siteRoot, "static");
        _outputRoot = Path.GetFullPath(outputRoot);

        _razor = new RazorLightEngineBuilder()
            .UseFileSystemProject(_siteRoot)
            .UseMemoryCachingProvider()
            .AddDefaultNamespaces("System", "System.Collections.Generic", "System.Linq", "System.Text.Json")
            .Build();

        _markdown = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        _yaml = new DeserializerBuilder()
            .IgnoreUnmatchedProperties()
            .Build();

        _dataLoader = new SiteDataLoader(_dataRoot);
    }

    public async Task BuildAsync()
    {
        if (!Directory.Exists(_contentRoot))
        {
            throw new DirectoryNotFoundException($"Missing required content folder: {_contentRoot}");
        }

        _dataLoader = new SiteDataLoader(_dataRoot);

        if (Directory.Exists(_outputRoot))
        {
            Directory.Delete(_outputRoot, recursive: true);
        }

        Directory.CreateDirectory(_outputRoot);

        CopyStaticFiles();

        var allContentFiles = Directory.GetFiles(_contentRoot, "*", SearchOption.AllDirectories);
        var pageFiles = allContentFiles
            .Where(IsPageSource)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Copy non-page files inside content (if any) preserving relative paths.
        foreach (var file in allContentFiles.Where(f => !IsPageSource(f)))
        {
            if (Path.GetFileName(file).Equals(".gitkeep", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var rel = Path.GetRelativePath(_contentRoot, file);
            var outFile = Path.Combine(_outputRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(outFile)!);
            File.Copy(file, outFile, overwrite: true);
        }

        _blogPosts = ScanBlogPosts(pageFiles);

        var sitemapUrls = new List<string>();
        var baseUrl = GetSiteBaseUrl();

        foreach (var file in pageFiles)
        {
            var routeUrl = GetRouteUrl(file);
            var (html, metadata) = await RenderPageFileAsync(file, routeUrl);
            var outputFile = GetOutputPath(file);
            Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
            await File.WriteAllTextAsync(outputFile, html, Encoding.UTF8);

            var is404 = Path.GetFileName(outputFile).Equals("404.html", StringComparison.OrdinalIgnoreCase);
            var noIndex = metadata.TryGetValue("noindex", out var ni) && ni.Equals("true", StringComparison.OrdinalIgnoreCase);
            if (!is404 && !noIndex)
            {
                sitemapUrls.Add(CombineUrl(baseUrl, routeUrl));
            }
        }

        await WriteRssFeedAsync(baseUrl);
        await WriteSitemapAsync(sitemapUrls);
    }

    private void CopyStaticFiles()
    {
        if (!Directory.Exists(_staticRoot))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(_staticRoot, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).Equals(".gitkeep", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var rel = Path.GetRelativePath(_staticRoot, file);
            var outFile = Path.Combine(_outputRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(outFile)!);
            File.Copy(file, outFile, overwrite: true);
        }
    }

    private IReadOnlyList<BlogPostInfo> ScanBlogPosts(IEnumerable<string> pageFiles)
    {
        var posts = new List<BlogPostInfo>();

        foreach (var file in pageFiles)
        {
            var rel = Path.GetRelativePath(_contentRoot, file).Replace('\\', '/');
            var match = BlogPathDateRegex.Match(rel);
            if (!match.Success)
            {
                continue;
            }

            var text = File.ReadAllText(file);
            var doc = ParseFrontMatter(text);
            var slug = match.Groups["slug"].Value;

            var title = doc.Metadata.TryGetValue("title", out var t) && !string.IsNullOrWhiteSpace(t)
                ? t
                : slug.Replace('-', ' ');

            DateTimeOffset date;
            if (doc.Metadata.TryGetValue("date", out var d) && DateTimeOffset.TryParse(d, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedDate))
            {
                date = parsedDate;
            }
            else
            {
                var year = int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture);
                var month = int.Parse(match.Groups["month"].Value, CultureInfo.InvariantCulture);
                var day = int.Parse(match.Groups["day"].Value, CultureInfo.InvariantCulture);
                date = new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero);
            }

            var summary = doc.Metadata.TryGetValue("summary", out var s) && !string.IsNullOrWhiteSpace(s)
                ? s
                : (doc.Metadata.TryGetValue("metaDescription", out var md) ? md : string.Empty);

            var author = doc.Metadata.TryGetValue("author", out var a) && !string.IsNullOrWhiteSpace(a)
                ? a
                : "TechBash";

            var tags = doc.Metadata.TryGetValue("tags", out var rawTags) && !string.IsNullOrWhiteSpace(rawTags)
                ? rawTags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                : Array.Empty<string>();

            var url = GetRouteUrl(file);
            posts.Add(new BlogPostInfo(title, date, summary, author, tags, url, rel));
        }

        return posts
            .OrderByDescending(p => p.Date)
            .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private string GetSiteBaseUrl()
    {
        if (_dataLoader.Exists("site.json"))
        {
            var site = _dataLoader.GetData("site.json");
            if (site.ValueKind == JsonValueKind.Object &&
                site.TryGetProperty("baseUrl", out var prop) &&
                prop.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(prop.GetString()))
            {
                return prop.GetString()!.TrimEnd('/');
            }
        }

        return "https://techbash.com";
    }

    private string GetSiteTitle()
    {
        if (_dataLoader.Exists("site.json"))
        {
            var site = _dataLoader.GetData("site.json");
            if (site.ValueKind == JsonValueKind.Object &&
                site.TryGetProperty("siteName", out var prop) &&
                prop.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(prop.GetString()))
            {
                return prop.GetString()!;
            }
        }

        return "TechBash";
    }

    private string GetSiteDescription()
    {
        if (_dataLoader.Exists("site.json"))
        {
            var site = _dataLoader.GetData("site.json");
            if (site.ValueKind == JsonValueKind.Object &&
                site.TryGetProperty("defaultDescription", out var prop) &&
                prop.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(prop.GetString()))
            {
                return prop.GetString()!;
            }
        }

        return "TechBash Developer Conference news and updates.";
    }

    private async Task WriteRssFeedAsync(string baseUrl)
    {
        var channel = new XElement("channel",
            new XElement("title", $"{GetSiteTitle()} Blog"),
            new XElement("link", CombineUrl(baseUrl, "/blog/")),
            new XElement("description", GetSiteDescription()),
            new XElement("language", "en-us"),
            new XElement("lastBuildDate", (_blogPosts.FirstOrDefault()?.Date ?? DateTimeOffset.UtcNow).ToString("R", CultureInfo.InvariantCulture)));

        foreach (var post in _blogPosts)
        {
            var absoluteUrl = CombineUrl(baseUrl, post.Url);
            channel.Add(new XElement("item",
                new XElement("title", post.Title),
                new XElement("link", absoluteUrl),
                new XElement("guid", new XAttribute("isPermaLink", "true"), absoluteUrl),
                new XElement("pubDate", post.Date.ToString("R", CultureInfo.InvariantCulture)),
                new XElement("description", post.Summary)));
        }

        var rss = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("rss",
                new XAttribute("version", "2.0"),
                channel));

        var feedPath = Path.Combine(_outputRoot, "feed.xml");
        await File.WriteAllTextAsync(feedPath, rss.Declaration + Environment.NewLine + rss.Root, Encoding.UTF8);
    }

    private async Task WriteSitemapAsync(IEnumerable<string> urls)
    {
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urlset = new XElement(ns + "urlset");

        foreach (var url in urls.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(u => u, StringComparer.OrdinalIgnoreCase))
        {
            urlset.Add(new XElement(ns + "url", new XElement(ns + "loc", url)));
        }

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), urlset);
        var sitemapPath = Path.Combine(_outputRoot, "sitemap.xml");
        await File.WriteAllTextAsync(sitemapPath, doc.Declaration + Environment.NewLine + doc.Root, Encoding.UTF8);
    }

    private static string CombineUrl(string baseUrl, string routeUrl)
    {
        var cleanBase = baseUrl.TrimEnd('/');
        if (string.IsNullOrEmpty(routeUrl) || routeUrl == "/")
        {
            return cleanBase + "/";
        }

        return cleanBase + (routeUrl.StartsWith('/') ? routeUrl : "/" + routeUrl);
    }

    public string GetOutputPath(string sourceFile)
    {
        var rel = Path.GetRelativePath(_contentRoot, sourceFile);
        var relDir = Path.GetDirectoryName(rel) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(rel);

        if (baseName.Equals("index", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(_outputRoot, relDir, "index.html");
        }

        if (string.IsNullOrEmpty(relDir) && baseName.Equals("404", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(_outputRoot, "404.html");
        }

        return Path.Combine(_outputRoot, relDir, baseName, "index.html");
    }

    public string GetRouteUrl(string sourceFile)
    {
        var rel = Path.GetRelativePath(_contentRoot, sourceFile).Replace('\\', '/');
        var relDir = Path.GetDirectoryName(rel)?.Replace('\\', '/') ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(rel);

        if (string.IsNullOrEmpty(relDir) && baseName.Equals("404", StringComparison.OrdinalIgnoreCase))
        {
            return "/404.html";
        }

        if (baseName.Equals("index", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrEmpty(relDir) ? "/" : $"/{relDir}/";
        }

        return string.IsNullOrEmpty(relDir) ? $"/{baseName}/" : $"/{relDir}/{baseName}/";
    }

    private static bool IsPageSource(string file)
    {
        return PageExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsMarkdownSource(string file)
    {
        var ext = Path.GetExtension(file);
        return ext.Equals(".md", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".markdown", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<(string Html, Dictionary<string, string> Metadata)> RenderPageFileAsync(string sourceFile, string routeUrl)
    {
        var includeStack = new Stack<string>();
        var text = await File.ReadAllTextAsync(sourceFile);
        var doc = ParseFrontMatter(text);
        var metadata = new Dictionary<string, string>(doc.Metadata, StringComparer.OrdinalIgnoreCase);

        includeStack.Push(Path.GetFullPath(sourceFile));
        string body;
        try
        {
            body = await RenderBodyAsync(sourceFile, doc.Body, metadata, includeStack, routeUrl);
        }
        finally
        {
            includeStack.Pop();
        }

        var template = metadata.TryGetValue("template", out var explicitTemplate) ? explicitTemplate : null;
        if (string.IsNullOrWhiteSpace(template))
        {
            var fallback = Path.Combine(_siteRoot, "templates", "default.cshtml");
            if (File.Exists(fallback))
            {
                template = "templates/default.cshtml";
            }
        }

        if (string.IsNullOrWhiteSpace(template))
        {
            return (body, metadata);
        }

        var normalizedTemplate = template.Replace('\\', '/');
        if (!normalizedTemplate.StartsWith("templates/", StringComparison.OrdinalIgnoreCase))
        {
            normalizedTemplate = $"templates/{normalizedTemplate}";
        }

        var templateFullPath = Path.GetFullPath(Path.Combine(_siteRoot, normalizedTemplate.Replace('/', Path.DirectorySeparatorChar)));
        if (!SiteDataLoader.IsInsideRoot(templateFullPath, _siteRoot))
        {
            throw new InvalidOperationException($"Template path must stay under site root: {template}");
        }

        var relativeSourcePath = Path.GetRelativePath(_contentRoot, sourceFile).Replace('\\', '/');
        var model = new RazorTemplateModel(
            this,
            templateFullPath,
            body,
            metadata,
            relativeSourcePath,
            routeUrl,
            IsMarkdownSource(sourceFile),
            _dataLoader,
            _blogPosts);

        var rendered = await _razor.CompileRenderAsync(normalizedTemplate, model);
        return (rendered, metadata);
    }

    public async Task<string> RenderIncludeAsync(
        string currentFile,
        string includePath,
        Stack<string> includeStack,
        Dictionary<string, string>? callerMetadata = null,
        string currentUrl = "/")
    {
        var normalized = includePath.Replace('\\', '/').Trim();
        var baseDir = Path.GetDirectoryName(currentFile) ?? _siteRoot;

        string candidate;
        var relativeToCaller = Path.GetFullPath(Path.Combine(baseDir, normalized));
        if (SiteDataLoader.IsInsideRoot(relativeToCaller, _siteRoot) && File.Exists(relativeToCaller))
        {
            candidate = relativeToCaller;
        }
        else
        {
            var relativeToSite = Path.GetFullPath(Path.Combine(_siteRoot, normalized));
            if (!SiteDataLoader.IsInsideRoot(relativeToCaller, _siteRoot) && normalized.StartsWith("..", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Include path must stay under site root: {includePath}");
            }

            if (!SiteDataLoader.IsInsideRoot(relativeToSite, _siteRoot))
            {
                throw new InvalidOperationException($"Include path must stay under site root: {includePath}");
            }

            candidate = relativeToSite;
        }

        if (!File.Exists(candidate))
        {
            throw new FileNotFoundException($"Include file not found: {includePath}", candidate);
        }

        if (includeStack.Contains(candidate, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Circular include detected: {candidate}");
        }

        includeStack.Push(candidate);
        try
        {
            var text = await File.ReadAllTextAsync(candidate);
            var doc = ParseFrontMatter(text);

            var merged = callerMetadata is { Count: > 0 }
                ? new Dictionary<string, string>(callerMetadata, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var kv in doc.Metadata)
            {
                merged[kv.Key] = kv.Value;
            }

            return await RenderBodyAsync(candidate, doc.Body, merged, includeStack, currentUrl);
        }
        finally
        {
            includeStack.Pop();
        }
    }

    private async Task<string> RenderBodyAsync(
        string sourceFile,
        string body,
        Dictionary<string, string> metadata,
        Stack<string> includeStack,
        string currentUrl)
    {
        var ext = Path.GetExtension(sourceFile).ToLowerInvariant();

        if (ext is ".md" or ".markdown")
        {
            var withTokens = await ReplaceTokensAsync(sourceFile, body, metadata, includeStack, currentUrl);
            return Markdown.ToHtml(withTokens, _markdown);
        }

        if (ext is ".html" or ".htm")
        {
            return await ReplaceTokensAsync(sourceFile, body, metadata, includeStack, currentUrl);
        }

        if (ext is ".cshtml" or ".razor")
        {
            var key = Path.GetRelativePath(_siteRoot, sourceFile).Replace('\\', '/');
            var model = new RazorPageModel(this, sourceFile, metadata, includeStack, _dataLoader, _blogPosts, currentUrl);
            var rendered = await _razor.CompileRenderStringAsync(key, body, model);
            return await ReplaceTokensAsync(sourceFile, rendered, metadata, includeStack, currentUrl);
        }

        return body;
    }

    private async Task<string> ReplaceTokensAsync(
        string sourceFile,
        string input,
        Dictionary<string, string> metadata,
        Stack<string> includeStack,
        string currentUrl)
    {
        var sb = new StringBuilder();
        var lastIndex = 0;

        foreach (Match match in TokenRegex.Matches(input))
        {
            sb.Append(input, lastIndex, match.Index - lastIndex);
            var token = match.Groups[1].Value.Trim();

            if (token.StartsWith('>'))
            {
                var includePath = token[1..].Trim();
                var includeValue = await RenderIncludeAsync(sourceFile, includePath, includeStack, callerMetadata: metadata, currentUrl: currentUrl);
                sb.Append(includeValue);
            }
            else if (metadata.TryGetValue(token, out var value))
            {
                sb.Append(value);
            }
            else
            {
                sb.Append(match.Value);
            }

            lastIndex = match.Index + match.Length;
        }

        sb.Append(input, lastIndex, input.Length - lastIndex);
        return sb.ToString();
    }

    public ParsedDocument ParseFrontMatter(string text)
    {
        if (!text.StartsWith("---", StringComparison.Ordinal))
        {
            return new ParsedDocument(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), text);
        }

        using var reader = new StringReader(text);
        var firstLine = reader.ReadLine();
        if (!string.Equals(firstLine?.Trim(), "---", StringComparison.Ordinal))
        {
            return new ParsedDocument(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), text);
        }

        var yamlLines = new List<string>();
        while (true)
        {
            var line = reader.ReadLine();
            if (line is null)
            {
                return new ParsedDocument(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), text);
            }

            if (line.Trim() == "---")
            {
                break;
            }

            yamlLines.Add(line);
        }

        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (yamlLines.Count > 0)
        {
            var yaml = string.Join(Environment.NewLine, yamlLines);
            var parsed = _yaml.Deserialize<Dictionary<string, object?>>(yaml) ?? new Dictionary<string, object?>();
            foreach (var item in parsed)
            {
                if (item.Value is IEnumerable<object> list && item.Value is not string)
                {
                    metadata[item.Key] = string.Join(", ", list.Select(x => x?.ToString() ?? string.Empty));
                }
                else
                {
                    metadata[item.Key] = item.Value?.ToString() ?? string.Empty;
                }
            }
        }

        var body = reader.ReadToEnd();
        return new ParsedDocument(metadata, body);
    }

    public (int StatusCode, string? FilePath, string ContentType) ResolveServePath(string requestPath)
    {
        var relativePath = Uri.UnescapeDataString((requestPath ?? "/").TrimStart('/'));
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            relativePath = "index.html";
        }

        var candidate = Path.GetFullPath(Path.Combine(_outputRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        if (!SiteDataLoader.IsInsideRoot(candidate, _outputRoot))
        {
            return (404, null, "text/plain; charset=utf-8");
        }

        if (Directory.Exists(candidate))
        {
            candidate = Path.Combine(candidate, "index.html");
        }

        if (File.Exists(candidate))
        {
            return (200, candidate, GetContentType(candidate));
        }

        var notFoundPage = Path.Combine(_outputRoot, "404.html");
        if (File.Exists(notFoundPage))
        {
            return (404, notFoundPage, "text/html; charset=utf-8");
        }

        return (404, null, "text/plain; charset=utf-8");
    }

    public async Task ServeAsync(int port, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_outputRoot))
        {
            Console.WriteLine("No dist folder found. Running build first.");
            await BuildAsync();
        }

        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();

        Console.WriteLine($"Serving {_outputRoot} on http://localhost:{port}");
        Console.WriteLine("Press Ctrl+C to stop.");

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ConsoleCancelEventHandler handler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            linkedCts.Cancel();
            listener.Stop();
        };
        Console.CancelKeyPress += handler;

        using var reg = linkedCts.Token.Register(() =>
        {
            try { listener.Stop(); } catch { /* ignore */ }
        });

        try
        {
            while (!linkedCts.IsCancellationRequested)
            {
                var context = await listener.GetContextAsync();
                _ = Task.Run(() => ProcessRequestAsync(context), linkedCts.Token);
            }
        }
        catch (HttpListenerException)
        {
            // Stopped cleanly.
        }
        catch (ObjectDisposedException)
        {
            // Stopped cleanly.
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }
    }

    private async Task ProcessRequestAsync(HttpListenerContext context)
    {
        var requestedPath = context.Request.Url?.AbsolutePath ?? "/";
        var (statusCode, filePath, contentType) = ResolveServePath(requestedPath);

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = contentType;

        if (filePath is null)
        {
            var bytes = Encoding.UTF8.GetBytes("Not Found");
            context.Response.ContentLength64 = bytes.LongLength;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
            return;
        }

        var fileBytes = await File.ReadAllBytesAsync(filePath);
        context.Response.ContentLength64 = fileBytes.LongLength;
        await context.Response.OutputStream.WriteAsync(fileBytes);
        context.Response.Close();
    }

    public static string GetContentType(string file)
    {
        return Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".htm" or ".html" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".xml" => "application/xml; charset=utf-8",
            ".svg" => "image/svg+xml",
            ".ico" => "image/x-icon",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".woff2" => "font/woff2",
            ".pdf" => "application/pdf",
            _ => "application/octet-stream"
        };
    }
}

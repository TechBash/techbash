using System.Xml.Linq;
using TechBash.StaticGen;
using Xunit;

namespace TechBash.StaticGen.Tests;

public sealed class StaticSiteCompilerTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _siteRoot;
    private readonly string _outputRoot;

    public StaticSiteCompilerTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "techbash-staticgen-tests-" + Guid.NewGuid().ToString("N"));
        _siteRoot = Path.Combine(_tempRoot, "site");
        _outputRoot = Path.Combine(_tempRoot, "dist");

        Directory.CreateDirectory(Path.Combine(_siteRoot, "content"));
        Directory.CreateDirectory(Path.Combine(_siteRoot, "data"));
        Directory.CreateDirectory(Path.Combine(_siteRoot, "templates"));
        Directory.CreateDirectory(Path.Combine(_siteRoot, "partials"));
        Directory.CreateDirectory(Path.Combine(_siteRoot, "static"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private void WriteSiteFile(string relativePath, string content)
    {
        var full = Path.Combine(_siteRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    [Fact]
    public async Task CompilesMarkdownRazorAndHtmlWithCleanUrlsAndStaticPassthrough()
    {
        WriteSiteFile("templates/default.cshtml", """
            @model TechBash.StaticGen.RazorTemplateModel
            <!doctype html>
            <html><head><title>@Model.Get("title", "Default")</title></head><body>@Raw(Model.Content)</body></html>
            """);

        WriteSiteFile("content/index.html", """
            ---
            title: Home Page
            ---
            <h1>Welcome {{title}}</h1>
            """);

        WriteSiteFile("content/aboutus.md", """
            ---
            title: About Us
            ---
            # About TechBash
            """);

        WriteSiteFile("content/dynamic.cshtml", """
            @model TechBash.StaticGen.RazorPageModel
            @{ var count = 2 + 2; }
            <p>Total: @count</p>
            """);

        WriteSiteFile("static/robots.txt", "User-agent: *");

        var compiler = new StaticSiteCompiler(_siteRoot, _outputRoot);
        await compiler.BuildAsync();

        var homeHtml = await File.ReadAllTextAsync(Path.Combine(_outputRoot, "index.html"));
        Assert.Contains("<title>Home Page</title>", homeHtml);
        Assert.Contains("<h1>Welcome Home Page</h1>", homeHtml);

        var aboutHtml = await File.ReadAllTextAsync(Path.Combine(_outputRoot, "aboutus", "index.html"));
        Assert.Contains("<title>About Us</title>", aboutHtml);
        Assert.Contains("<h1 id=\"about-techbash\">About TechBash</h1>", aboutHtml);

        var razorHtml = await File.ReadAllTextAsync(Path.Combine(_outputRoot, "dynamic", "index.html"));
        Assert.Contains("<p>Total: 4</p>", razorHtml);

        Assert.True(File.Exists(Path.Combine(_outputRoot, "robots.txt")));
        Assert.False(Directory.Exists(Path.Combine(_outputRoot, "templates")));
        Assert.False(Directory.Exists(Path.Combine(_outputRoot, "partials")));
        Assert.False(Directory.Exists(Path.Combine(_outputRoot, "data")));
    }

    [Fact]
    public async Task ResolvesNestedIncludesWithMetadataInheritance()
    {
        WriteSiteFile("templates/default.cshtml", "@model TechBash.StaticGen.RazorTemplateModel\n@Raw(Model.Content)");
        WriteSiteFile("partials/badge.cshtml", """
            ---
            label: Partial Override
            ---
            @model TechBash.StaticGen.RazorPageModel
            <span>@Model.Get("label") | @Model.Get("callerOnly")</span>
            """);

        WriteSiteFile("content/page.md", """
            ---
            label: Caller Value
            callerOnly: From Caller
            ---
            {{> partials/badge.cshtml}}
            """);

        var compiler = new StaticSiteCompiler(_siteRoot, _outputRoot);
        await compiler.BuildAsync();

        var html = await File.ReadAllTextAsync(Path.Combine(_outputRoot, "page", "index.html"));
        Assert.Contains("Partial Override | From Caller", html);
        Assert.DoesNotContain("label: Partial Override", html);
    }

    [Fact]
    public async Task RejectsCircularIncludes()
    {
        WriteSiteFile("partials/a.html", "{{> b.html}}");
        WriteSiteFile("partials/b.html", "{{> a.html}}");
        WriteSiteFile("content/index.html", "{{> partials/a.html}}");

        var compiler = new StaticSiteCompiler(_siteRoot, _outputRoot);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => compiler.BuildAsync());
        Assert.Contains("Circular include", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RejectsPathTraversalIncludes()
    {
        File.WriteAllText(Path.Combine(_tempRoot, "secret.txt"), "top-secret");
        WriteSiteFile("content/index.html", "{{> ../../secret.txt}}");

        var compiler = new StaticSiteCompiler(_siteRoot, _outputRoot);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => compiler.BuildAsync());
        Assert.Contains("site root", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadsJsonAndYamlDataAndScansBlogPostsNewestFirst()
    {
        WriteSiteFile("data/site.json", """
            {
              "siteName": "TechBash",
              "baseUrl": "https://techbash.com",
              "defaultDescription": "Conference updates"
            }
            """);

        WriteSiteFile("data/sponsors.yaml", """
            headline:
              - name: Acme Corp
            """);

        WriteSiteFile("content/blog/2025/01/10/older-post.md", """
            ---
            title: Older Post
            date: 2025-01-10
            summary: Older summary
            ---
            Body 1
            """);

        WriteSiteFile("content/blog/2026/09/29/newer-post.md", """
            ---
            title: Newer Post
            date: 2026-09-29
            summary: Newer summary
            ---
            Body 2
            """);

        WriteSiteFile("content/blog/index.cshtml", """
            @model TechBash.StaticGen.RazorPageModel
            @{
                var sponsors = Model.Data.GetData("sponsors.yaml");
                var firstSponsor = sponsors.GetProperty("headline")[0].GetProperty("name").GetString();
            }
            <div id="sponsor">@firstSponsor</div>
            <ol>
            @foreach (var post in Model.BlogPosts)
            {
                <li><a href="@post.Url">@post.Title</a></li>
            }
            </ol>
            """);

        WriteSiteFile("content/404.md", """
            ---
            title: Not Found
            ---
            Missing
            """);

        var compiler = new StaticSiteCompiler(_siteRoot, _outputRoot);
        await compiler.BuildAsync();

        var blogIndex = await File.ReadAllTextAsync(Path.Combine(_outputRoot, "blog", "index.html"));
        Assert.Contains("Acme Corp", blogIndex);
        Assert.True(blogIndex.IndexOf("Newer Post", StringComparison.Ordinal) < blogIndex.IndexOf("Older Post", StringComparison.Ordinal));

        var feed = XDocument.Load(Path.Combine(_outputRoot, "feed.xml"));
        Assert.Equal("rss", feed.Root?.Name.LocalName);
        Assert.Equal("2.0", feed.Root?.Attribute("version")?.Value);
        var items = feed.Descendants("item").ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("Newer Post", items[0].Element("title")?.Value);
        Assert.Equal("https://techbash.com/blog/2026/09/29/newer-post/", items[0].Element("link")?.Value);

        var sitemap = XDocument.Load(Path.Combine(_outputRoot, "sitemap.xml"));
        XNamespace sm = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var locs = sitemap.Descendants(sm + "loc").Select(e => e.Value).ToList();
        Assert.Contains("https://techbash.com/blog/2026/09/29/newer-post/", locs);
        Assert.DoesNotContain(locs, l => l.Contains("404", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task LocalServerResolvesCleanUrlsAndReturns404ForUnknownPaths()
    {
        WriteSiteFile("content/aboutus.md", "# About");
        WriteSiteFile("content/404.md", "# Not Found");

        var compiler = new StaticSiteCompiler(_siteRoot, _outputRoot);
        await compiler.BuildAsync();

        var ok = compiler.ResolveServePath("/aboutus");
        Assert.Equal(200, ok.StatusCode);
        Assert.Equal("text/html; charset=utf-8", ok.ContentType);
        Assert.EndsWith(Path.Combine("aboutus", "index.html"), ok.FilePath);

        var missing = compiler.ResolveServePath("/does-not-exist");
        Assert.Equal(404, missing.StatusCode);
        Assert.EndsWith("404.html", missing.FilePath);
    }
}

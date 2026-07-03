using System.Text.RegularExpressions;

namespace VnExpressCrawler.Producer.Services;

public class UrlFilterService
{
    private static readonly Regex ArticleUrlPattern = new(
        @"^https?://(?:www\.)?vnexpress\.net/[\w\-]+-\d+\.html$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly string[] ExcludedPathSegments =
    [
        "/tag/",
        "/topic/",
        "/video/",
        "/photo/",
        "/interactive/",
        "/podcast/",
        "/infographics/",
        "/javascript:",
        "/mailto:",
        "/the-thao-p",
        "/the-thao/video",
        "/the-thao/photo"
    ];

    public bool IsValidArticleUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var normalizedUrl = NormalizeUrl(url);

        if (!Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!uri.Host.Equals("vnexpress.net", StringComparison.OrdinalIgnoreCase)
            && !uri.Host.Equals("www.vnexpress.net", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (ExcludedPathSegments.Any(segment =>
                normalizedUrl.Contains(segment, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return ArticleUrlPattern.IsMatch(normalizedUrl);
    }

    public string NormalizeUrl(string url)
    {
        var trimmed = url.Trim();

        if (trimmed.StartsWith("//", StringComparison.Ordinal))
        {
            trimmed = "https:" + trimmed;
        }
        else if (trimmed.StartsWith('/'))
        {
            trimmed = "https://vnexpress.net" + trimmed;
        }
        else if (!trimmed.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = "https://vnexpress.net/" + trimmed.TrimStart('/');
        }

        var questionMarkIndex = trimmed.IndexOf('?');
        if (questionMarkIndex >= 0)
        {
            trimmed = trimmed[..questionMarkIndex];
        }

        var hashIndex = trimmed.IndexOf('#');
        if (hashIndex >= 0)
        {
            trimmed = trimmed[..hashIndex];
        }

        return trimmed.TrimEnd('/');
    }
}

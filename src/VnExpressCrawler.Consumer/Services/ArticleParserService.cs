using HtmlAgilityPack;
using VnExpressCrawler.Data.Models;

namespace VnExpressCrawler.Consumer.Services;

public interface IArticleParserService
{
    Task<Article?> ParseArticleAsync(string url, CancellationToken cancellationToken = default);
}

public class ArticleParserService : IArticleParserService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ArticleParserService> _logger;

    public ArticleParserService(HttpClient httpClient, ILogger<ArticleParserService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Article?> ParseArticleAsync(string url, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Đang truy cập bài viết: {Url}", url);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) VnExpressCrawler/1.0");

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Không thể tải bài viết (HTTP {StatusCode}): {Url}",
                (int)response.StatusCode, url);
            return null;
        }

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var title = ExtractTitle(document);
        var description = ExtractDescription(document);
        var content = ExtractContent(document);

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            _logger.LogWarning("Không bóc tách được nội dung bài viết: {Url}", url);
            return null;
        }

        return new Article
        {
            Title = Truncate(title, 500),
            Description = Truncate(string.IsNullOrWhiteSpace(description) ? title : description, 1000),
            Content = content,
            Url = url,
            CrawledAt = DateTime.UtcNow
        };
    }

    private static string ExtractTitle(HtmlDocument document)
    {
        return document.DocumentNode
                   .SelectSingleNode("//h1[contains(@class,'title-detail')]")
                   ?.InnerText?.Trim()
               ?? document.DocumentNode
                   .SelectSingleNode("//meta[@property='og:title']")
                   ?.GetAttributeValue("content", string.Empty)
                   ?.Trim()
               ?? string.Empty;
    }

    private static string ExtractDescription(HtmlDocument document)
    {
        return document.DocumentNode
                   .SelectSingleNode("//p[contains(@class,'description')]")
                   ?.InnerText?.Trim()
               ?? document.DocumentNode
                   .SelectSingleNode("//meta[@name='description']")
                   ?.GetAttributeValue("content", string.Empty)
                   ?.Trim()
               ?? string.Empty;
    }

    private static string ExtractContent(HtmlDocument document)
    {
        var contentNode = document.DocumentNode
            .SelectSingleNode("//article[contains(@class,'fck_detail')]")
            ?? document.DocumentNode.SelectSingleNode("//div[contains(@class,'fck_detail')]");

        if (contentNode is null)
        {
            return string.Empty;
        }

        contentNode.Descendants()
            .Where(node => node.Name is "script" or "style" or "iframe")
            .ToList()
            .ForEach(node => node.Remove());

        return HtmlEntity.DeEntitize(contentNode.InnerText).Trim();
    }

    private static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength];
    }
}

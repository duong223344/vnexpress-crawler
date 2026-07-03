using HtmlAgilityPack;
using Microsoft.Extensions.Options;
using VnExpressCrawler.Shared.Options;

namespace VnExpressCrawler.Producer.Services;

public interface IArticleLinkCrawlerService
{
    Task<IReadOnlyList<string>> CrawlArticleLinksAsync(CancellationToken cancellationToken = default);
}

public class ArticleLinkCrawlerService : IArticleLinkCrawlerService
{
    private readonly HttpClient _httpClient;
    private readonly CrawlerOptions _options;
    private readonly UrlFilterService _urlFilter;
    private readonly ILogger<ArticleLinkCrawlerService> _logger;

    public ArticleLinkCrawlerService(
        HttpClient httpClient,
        IOptions<CrawlerOptions> options,
        UrlFilterService urlFilter,
        ILogger<ArticleLinkCrawlerService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _urlFilter = urlFilter;
        _logger = logger;
    }

    public async Task<IReadOnlyList<string>> CrawlArticleLinksAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Đang truy cập chuyên mục Thể thao: {Url}", _options.CategoryUrl);

        using var request = new HttpRequestMessage(HttpMethod.Get, _options.CategoryUrl);
        request.Headers.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) VnExpressCrawler/1.0");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var rawLinks = document.DocumentNode
            .SelectNodes("//a[@href]")
            ?.Select(node => node.GetAttributeValue("href", string.Empty))
            .Where(href => !string.IsNullOrWhiteSpace(href))
            .ToList() ?? [];

        var links = rawLinks
            .Select(_urlFilter.NormalizeUrl)
            .Where(_urlFilter.IsValidArticleUrl)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(_options.MaxArticlesPerRun)
            .ToList();

        _logger.LogInformation(
            "Tổng {Total} thẻ <a>, sau lọc còn {Valid} liên kết bài viết hợp lệ.",
            rawLinks.Count,
            links.Count);
        return links;
    }
}

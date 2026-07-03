using Microsoft.Extensions.Options;
using VnExpressCrawler.Producer.Services;
using VnExpressCrawler.Shared.Options;

namespace VnExpressCrawler.Producer;

public class Worker : BackgroundService
{
    private readonly IArticleLinkCrawlerService _crawler;
    private readonly IMessagePublisherService _publisher;
    private readonly CrawlerOptions _options;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IArticleLinkCrawlerService crawler,
        IMessagePublisherService publisher,
        IOptions<CrawlerOptions> options,
        ILogger<Worker> logger)
    {
        _crawler = crawler;
        _publisher = publisher;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Producer Service đã khởi động. Chuyên mục: {Url}", _options.CategoryUrl);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("Bắt đầu thu thập liên kết bài viết...");
                var urls = await _crawler.CrawlArticleLinksAsync(stoppingToken);

                foreach (var url in urls)
                {
                    if (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    try
                    {
                        await _publisher.PublishUrlAsync(url, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Không thể gửi URL vào hàng đợi: {Url}", url);
                    }
                }

                _logger.LogInformation(
                    "Hoàn tất chu kỳ thu thập. Chờ {Minutes} phút trước chu kỳ tiếp theo.",
                    _options.CrawlIntervalMinutes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong chu kỳ thu thập dữ liệu.");
            }

            await Task.Delay(TimeSpan.FromMinutes(_options.CrawlIntervalMinutes), stoppingToken);
        }
    }
}

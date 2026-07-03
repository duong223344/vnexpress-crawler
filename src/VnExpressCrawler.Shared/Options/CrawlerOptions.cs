namespace VnExpressCrawler.Shared.Options;

public class CrawlerOptions
{
    public const string SectionName = "Crawler";

    public string CategoryUrl { get; set; } = "https://vnexpress.net/the-thao";
    public int CrawlIntervalMinutes { get; set; } = 30;
    public int MaxArticlesPerRun { get; set; } = 50;
}

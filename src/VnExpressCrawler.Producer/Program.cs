using VnExpressCrawler.Producer;
using VnExpressCrawler.Producer.Services;
using VnExpressCrawler.Shared.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<CrawlerOptions>(
    builder.Configuration.GetSection(CrawlerOptions.SectionName));

builder.Services.AddHttpClient<IArticleLinkCrawlerService, ArticleLinkCrawlerService>();
builder.Services.AddSingleton<UrlFilterService>();
builder.Services.AddSingleton<IMessagePublisherService, MessagePublisherService>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();

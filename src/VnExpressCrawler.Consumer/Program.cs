using Microsoft.EntityFrameworkCore;
using VnExpressCrawler.Consumer.Services;
using VnExpressCrawler.Data.Data;
using VnExpressCrawler.Shared.Options;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddHttpClient<IArticleParserService, ArticleParserService>();
builder.Services.AddScoped<IArticleRepositoryService, ArticleRepositoryService>();
builder.Services.AddHostedService<MessageConsumerService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

host.Run();

using Microsoft.EntityFrameworkCore;
using VnExpressCrawler.Data.Data;
using VnExpressCrawler.Data.Models;

namespace VnExpressCrawler.Consumer.Services;

public interface IArticleRepositoryService
{
    Task<bool> SaveArticleAsync(Article article, CancellationToken cancellationToken = default);
}

public class ArticleRepositoryService : IArticleRepositoryService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<ArticleRepositoryService> _logger;

    public ArticleRepositoryService(AppDbContext dbContext, ILogger<ArticleRepositoryService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<bool> SaveArticleAsync(Article article, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Articles
            .AnyAsync(a => a.Url == article.Url, cancellationToken);

        if (exists)
        {
            _logger.LogInformation("Bài viết đã tồn tại (bỏ qua): {Url}", article.Url);
            return false;
        }

        try
        {
            _dbContext.Articles.Add(article);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Đã lưu bài viết: [{Title}]", article.Title);
            return true;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Xung đột khi lưu bài viết (có thể do consumer khác đã lưu): {Url}", article.Url);
            return false;
        }
    }
}

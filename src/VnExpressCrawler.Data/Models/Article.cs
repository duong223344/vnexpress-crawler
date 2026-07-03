using System.ComponentModel.DataAnnotations;

namespace VnExpressCrawler.Data.Models;

public class Article
{
    public int Id { get; set; }

    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    [StringLength(1000)]
    public string Url { get; set; } = string.Empty;

    public DateTime CrawledAt { get; set; }
}

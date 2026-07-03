using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using VnExpressCrawler.Shared.Constants;
using VnExpressCrawler.Shared.Options;

namespace VnExpressCrawler.Producer.Services;

public interface IMessagePublisherService
{
    Task PublishUrlAsync(string url, CancellationToken cancellationToken = default);
}

public class MessagePublisherService : IMessagePublisherService, IAsyncDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<MessagePublisherService> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private IConnection? _connection;
    private IChannel? _channel;

    public MessagePublisherService(
        IOptions<RabbitMqOptions> options,
        ILogger<MessagePublisherService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        await EnsureChannelAsync(cancellationToken);

        var body = Encoding.UTF8.GetBytes(url);
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "text/plain",
            DeliveryMode = DeliveryModes.Persistent
        };

        await _channel!.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: RabbitMqConstants.ArticleQueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Đã gửi URL vào hàng đợi: {Url}", url);
    }

    private async Task EnsureChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_channel is { IsOpen: true })
            {
                return;
            }

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: RabbitMqConstants.ArticleQueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: RabbitMqConstants.ArticleErrorQueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Đã kết nối RabbitMQ và khai báo hàng đợi bền vững.");
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync();
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }

        _connectionLock.Dispose();
    }
}

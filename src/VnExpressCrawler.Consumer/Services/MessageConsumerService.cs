using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using VnExpressCrawler.Shared.Constants;
using VnExpressCrawler.Shared.Options;

namespace VnExpressCrawler.Consumer.Services;

public class MessageConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<MessageConsumerService> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    public MessageConsumerService(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<MessageConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConnectAndConsumeAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Lỗi kết nối RabbitMQ. Thử lại sau 5 giây...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConnectAndConsumeAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: RabbitMqConstants.ArticleQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: RabbitMqConstants.ArticleErrorQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            await HandleMessageAsync(eventArgs, stoppingToken);
        };

        await _channel.BasicConsumeAsync(
            queue: RabbitMqConstants.ArticleQueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("Consumer đang lắng nghe hàng đợi: {Queue}", RabbitMqConstants.ArticleQueueName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleMessageAsync(BasicDeliverEventArgs eventArgs, CancellationToken stoppingToken)
    {
        var url = Encoding.UTF8.GetString(eventArgs.Body.ToArray());

        try
        {
            _logger.LogInformation("Đang xử lý URL: {Url}", url);

            using var scope = _scopeFactory.CreateScope();
            var parser = scope.ServiceProvider.GetRequiredService<IArticleParserService>();
            var repository = scope.ServiceProvider.GetRequiredService<IArticleRepositoryService>();

            var article = await parser.ParseArticleAsync(url, stoppingToken);

            if (article is null)
            {
                await PublishToErrorQueueAsync(eventArgs.Body, stoppingToken);
                await _channel!.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, stoppingToken);
                _logger.LogWarning("Đã chuyển URL lỗi sang hàng đợi lỗi: {Url}", url);
                return;
            }

            await repository.SaveArticleAsync(article, stoppingToken);
            await _channel!.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xử lý URL: {Url}", url);

            try
            {
                await PublishToErrorQueueAsync(eventArgs.Body, stoppingToken);
                await _channel!.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception ackEx)
            {
                _logger.LogError(ackEx, "Không thể xác nhận hoặc chuyển message lỗi: {Url}", url);
            }
        }
    }

    private async Task PublishToErrorQueueAsync(ReadOnlyMemory<byte> body, CancellationToken stoppingToken)
    {
        var properties = new BasicProperties
        {
            Persistent = true,
            DeliveryMode = DeliveryModes.Persistent
        };

        await _channel!.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: RabbitMqConstants.ArticleErrorQueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.CloseAsync(cancellationToken);
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync(cancellationToken);
            await _connection.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}

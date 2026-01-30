using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace RestServiceB.Services
{
    public class RabbitMqConsumerService : BackgroundService
    {
        private readonly ILogger<RabbitMqConsumerService> _logger;
        private IConnection? _connection;
        private IChannel? _channel;
        private const string QueueName = "outbox-queue";
        private const string FilePath = "data/messages.txt";

        public RabbitMqConsumerService(ILogger<RabbitMqConsumerService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

                ConnectionFactory factory = new ConnectionFactory()
                {
                    HostName = "localhost",
                };

                _connection = await factory.CreateConnectionAsync();
                _channel = await _connection.CreateChannelAsync();

                await _channel.QueueDeclareAsync(
                    queue: QueueName,
                    exclusive: false,
                    autoDelete: false
                );

                AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(_channel);

                consumer.ReceivedAsync += async (sender, ea) =>
                {
                    if (stoppingToken.IsCancellationRequested)
                        return;

                    try
                    {
                        string message = Encoding.UTF8.GetString(ea.Body.ToArray());

                        _logger.LogInformation("Received message: {Message}", message);

                        File.Delete(FilePath);

                        await File.AppendAllTextAsync(FilePath, message + Environment.NewLine);

                        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing message");
                        await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                    }
                };

                await _channel.BasicConsumeAsync(
                    queue: QueueName,
                    autoAck: false,
                    consumer: consumer
                );

                _logger.LogInformation("RabbitMQ consumer started");

                // Keep the background service alive
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch
            {
                this.Dispose();
            }
            
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("RabbitMQ consumer stopping");
            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            base.Dispose();
        }
    }
}

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using System.Text;

namespace OutboxWorker
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            using var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddConsole();
            });
            ILogger logger = loggerFactory.CreateLogger<Program>();

            string connectionString = "Server=localhost,1433;Database=grpcserverdatabase;User Id=sa;Password=StrongPassword@123;TrustServerCertificate=True;";

            logger.LogInformation("Outbox worker started at {Time}", DateTime.Now);
            while (true)
            {
                try
                {
                    string selectSql = @"
                        SELECT TOP 1 Message, CreatedAt
                        FROM outbox
                        ORDER BY CreatedAt ASC; 
                    ";

                    int messageValue = 0;
                    DateTime createdAt = DateTime.MinValue;
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        using (SqlCommand selectCmd = new SqlCommand(selectSql, connection))
                        using (SqlDataReader reader = selectCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                messageValue = reader.GetInt32(0);
                                createdAt = reader.GetDateTime(1);
                            }
                            else
                            {
                                reader.Close();
                                Thread.Sleep(1000); // 1 second delay
                                continue;
                            }
                        }
                        connection.Close();
                    }
                    logger.LogInformation("Processing message {Message} createdAt {CreatedAt}", messageValue, createdAt);
                    await PushToRabbitMQ(messageValue);


                    string deleteSql = @"
                        DELETE FROM outbox
                        WHERE CreatedAt = (
                            SELECT TOP 1 CreatedAt
                            FROM outbox
                            ORDER BY CreatedAt ASC
                        );
                    ";
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        using (SqlCommand deleteCmd = new SqlCommand(deleteSql, connection))
                        {
                            int rowsDeleted = deleteCmd.ExecuteNonQuery();

                            if (rowsDeleted > 0)
                                logger.LogInformation("Row deleted successfully.");
                            else
                                logger.LogWarning("Row not deleted with message {Message} createdAt {CreatedAt}. It may have been processed by another process.", messageValue, createdAt);
                        }
                        connection.Close();
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, ex.Message);
                }
            }

        }

        static async Task PushToRabbitMQ(int message)
        {
            ConnectionFactory connectionFactory = new ConnectionFactory()
            {
                HostName = "localhost"
            };
            using IConnection connection = await connectionFactory.CreateConnectionAsync();
            using IChannel channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync("outbox-queue", autoDelete: false, exclusive: false);

            byte[] body = Encoding.UTF8.GetBytes(message.ToString());

            await channel.BasicPublishAsync(exchange: string.Empty, routingKey: "outbox-queue", body: body, mandatory: true, basicProperties: new BasicProperties { Persistent = true });
        }
    }
}

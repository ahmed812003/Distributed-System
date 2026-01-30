using Microsoft.Data.SqlClient;

namespace GrpcServiceA.Services
{
    public class SumService : Calculator.CalculatorBase
    {
        private readonly ILogger<SumService> _logger;
        private readonly string _connectionString;
        public SumService(ILogger<SumService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        }
        public override Task<SumReply> ComputeSum(SumRequest request, Grpc.Core.ServerCallContext context)
        {
            try
            {
                _logger.LogInformation("Received ComputeSum request: {FirstNumber} + {SecondNumber}", request.FirstNumber, request.SecondNumber);
                int sum = request.FirstNumber + request.SecondNumber;
                _logger.LogInformation("Computed sum: {Sum}", sum);
                _logger.LogInformation("Sending ComputeSum response: {Sum}", sum);


                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string insertSql = "INSERT INTO outbox (Message) VALUES (@Sum)";

                    using (SqlCommand cmd = new SqlCommand(insertSql, connection))
                    {
                        cmd.Parameters.AddWithValue("@Sum", sum);
                        cmd.ExecuteNonQuery();
                    }
                }

                return Task.FromResult(new SumReply
                {
                    Sum = sum
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while computing sum");
                throw;
            }
        }
    }
}

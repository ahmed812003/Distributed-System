using GrpcServiceA.Services;
using Microsoft.Data.SqlClient;

namespace GrpcServiceA
{
    public class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            
            
            // Add services to the container.
            builder.Services.AddGrpc();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy
                        .AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });
            });

            WebApplication app = builder.Build();

            app.UseCors("AllowAll");
            // Configure the HTTP request pipeline.
            app.MapGrpcService<GreeterService>().EnableGrpcWeb().RequireCors("AllowAll");
            app.MapGrpcService<SumService>().EnableGrpcWeb().RequireCors("AllowAll"); ;
            
            app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client. To learn how to create a client, visit: https://go.microsoft.com/fwlink/?linkid=2086909");

            BuildDatabase();

            app.Run();
        }

        public static void BuildDatabase()
        {
            string masterConnection = "Server=localhost,1433;Database=master;User Id=sa;Password=StrongPassword@123;TrustServerCertificate=True;";
            string dbName = "grpcserverdatabase";

            using (SqlConnection connection = new SqlConnection(masterConnection))
            {
                connection.Open();

                // 1️ Create database if not exists
                string createDb = $@"
                    IF DB_ID('{dbName}') IS NULL
                    BEGIN
                        CREATE DATABASE {dbName};
                    END
                ";
                using (SqlCommand cmd = new SqlCommand(createDb, connection))
                {
                    cmd.ExecuteNonQuery();
                }
            }

            // 2️ Create table inside the new database
            string dbConnection = $"Server=localhost,1433;Database={dbName};User Id=sa;Password=StrongPassword@123;TrustServerCertificate=True;";
            using (SqlConnection connection = new SqlConnection(dbConnection))
            {
                connection.Open();

                string createTable = @"
                    IF OBJECT_ID('outbox', 'U') IS NULL
                    BEGIN
                        CREATE TABLE outbox (
                            Message INT,
                            CreatedAt DATETIME2 DEFAULT GETDATE()
                        );
                    END
                ";

                using (SqlCommand cmd = new SqlCommand(createTable, connection))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
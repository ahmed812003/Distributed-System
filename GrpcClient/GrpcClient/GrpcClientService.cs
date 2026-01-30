using Grpc.Net.Client;

namespace GrpcClient
{
    public class GrpcClientService
    {
        public async Task<int> CallGrpcServer(int number1, int number2)
        {
            using GrpcChannel grpcChannel = GrpcChannel.ForAddress("http://localhost:5059");

            Calculator.CalculatorClient client = new Calculator.CalculatorClient(grpcChannel);

            SumReply reply = await client.ComputeSumAsync(new SumRequest
            {
                FirstNumber = number1,
                SecondNumber = number2
            });

            return reply.Sum;
        }

        public async Task<string> CallGrpcServer(string name)
        {
            using GrpcChannel grpcChannel = GrpcChannel.ForAddress("http://localhost:5059");

            Greeter.GreeterClient client = new Greeter.GreeterClient(grpcChannel);

            HelloReply reply = await client.SayHelloAsync(new HelloRequest
            {
                Name = name
            });

            return reply.Message;
        }
    }
}

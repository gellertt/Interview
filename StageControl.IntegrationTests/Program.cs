using StageControl.Core.Models;
using StageControl.Core.Implementation;
using StageControl.Simulation;

namespace StageControl.IntegrationTests
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Starting Integration Test...");

            int port = 9001;
            string ip = "127.0.0.1";

            // Start Server
            Console.WriteLine("Starting Server...");
            var server = new SimulatedMotor("TestAxis", 0);
            server.Start(ip, port);

            // Start Client
            Console.WriteLine("Starting Client...");
            // Give server a moment to bind
            await Task.Delay(500);

            var motorConfig = new TcpMotorConfig
            {
                Ip = ip,
                Port = port,
            };

            using (var client = new TcpMotor(motorConfig))
            {
                Console.WriteLine("Connected.");

                // Test Home
                Console.WriteLine("Homing...");
                client.Home();

                await Task.Delay(500);
                if (!client.IsHomed)
                {
                    Console.WriteLine("FAILURE: Client not homed.");
                }
                else
                {
                    Console.WriteLine("SUCCESS: Client homed.");
                }

                await TestMoveTo(client, 50, 50);
                await TestMoveTo(client, 150, 150);

            }

            server.StopServer();
            Console.WriteLine("Test Complete.");
        }

        private static async Task TestMoveTo(TcpMotor client, int targetPos, int expectedPos)
        {
            // Test Move
            Console.WriteLine($"Moving to {targetPos}...");
            client.MoveTo(targetPos);

            // Wait for movement
            int timeout = 0;
            while (client.Position != expectedPos && timeout < 5000)
            {
                await Task.Delay(100);
                timeout += 100;
                Console.WriteLine($"Position: {client.Position}");
            }

            if (client.Position == expectedPos)
            {
                Console.WriteLine($"SUCCESS: Moved to {targetPos}.");
            }
            else
            {
                Console.WriteLine($"FAILURE: Position is {client.Position}, expected {expectedPos}.");
            }
        }
    }
}

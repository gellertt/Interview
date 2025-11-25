using System;
using System.Threading.Tasks;
using StageControl.Core.Models;
using StageControl.Core.Implementation;
using StageControl.Simulation;
using System.Collections.Generic;

namespace StageControl.IntegrationTests
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Starting Integration Test...");

            int port = 9001;
            var config = new AppConfig
            {
                Axes = new Dictionary<string, AxisConfig>
                {
                    { "TestAxis", new AxisConfig
                        {
                            Ip = "127.0.0.1",
                            Port = port,
                            Motor = new MotorConfig { Speed = 1000, InitialPosition = 0 }
                        }
                    }
                }
            };

            // Start Server
            Console.WriteLine("Starting Server...");
            var server = new SimulatedMotor(0);
            server.Start("127.0.0.1", port);

            // Start Client
            Console.WriteLine("Starting Client...");
            // Give server a moment to bind
            await Task.Delay(500);

            var motorConfig = new TcpMotorConfig
            {
                Ip = "127.0.0.1",
                Port = port,
                Speed = 1000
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

                // Test Move
                Console.WriteLine("Moving to 50...");
                client.MoveTo(50);

                // Wait for movement
                int timeout = 0;
                while (client.Position != 50 && timeout < 5000)
                {
                    await Task.Delay(100);
                    timeout += 100;
                    Console.WriteLine($"Position: {client.Position}");
                }

                if (client.Position == 50)
                {
                    Console.WriteLine("SUCCESS: Moved to 50.");
                }
                else
                {
                    Console.WriteLine($"FAILURE: Position is {client.Position}, expected 50.");
                }
            }

            server.StopServer();
            Console.WriteLine("Test Complete.");
        }
    }
}

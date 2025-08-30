using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using TcpClient;

class Program
{
    static async Task Main()
    {
        const string serverIp = "127.0.0.1";
        const int port = 5000;

        Console.WriteLine("TCP Client started. Type 'exit' to quit.");

        while (true)
        {
            Console.Write("Enter message to send: ");
            string message = Console.ReadLine() ?? "";

            if (message.Trim().ToLower() == "exit")
                break;

            string encryptedMessage = AesEncryption.Encrypt(message);

            try
            {
                using System.Net.Sockets.TcpClient client = new System.Net.Sockets.TcpClient();
                await client.ConnectAsync(serverIp, port);
                Console.WriteLine($"Connected to server at {serverIp}:{port}");

                using NetworkStream stream = client.GetStream();

                byte[] data = Encoding.UTF8.GetBytes(encryptedMessage);
                await stream.WriteAsync(data, 0, data.Length);

                var buffer = new byte[1024];

                while (true)
                {
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break; // server closed connection

                    string encryptedResponse = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    string decryptedResponse = AesEncryption.Decrypt(encryptedResponse);
                    Console.WriteLine($"> (encrypted): {encryptedResponse}");
                    Console.WriteLine($"> (decrypted): {decryptedResponse}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Connection error: {ex.Message}");
            }

            Console.WriteLine("Server disconnected.");
        }

        Console.WriteLine("Client shutting down.");
    }
}

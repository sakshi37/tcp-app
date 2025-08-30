using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TcpServer;


// cd C:\bhushan\tcp-dotnet\Solution1
// dotnet run --project TcpServer
// dotnet run --project TcpClient

class Program
{
    static int clientCounter = 0; // global client ID counter
    static Dictionary<string, List<Dictionary<string, int>>> collection = GenerateCollection();

    static async Task Main()
    {
        Console.WriteLine(JsonSerializer.Serialize(collection));
        
        const int port = 5000;
        TcpListener server = new TcpListener(IPAddress.Any, port);
        server.Start();
        Console.WriteLine($"Server started on port {port}.");

        while (true)
        {
            TcpClient client = await server.AcceptTcpClientAsync();
            clientCounter++;
            int clientId = clientCounter;
            Console.WriteLine($"Client {clientId} connected.");

            _ = HandleClientAsync(client, clientId);
        }
    }

    static async Task HandleClientAsync(TcpClient client, int clientId)
    {
        using NetworkStream stream = client.GetStream();
        var buffer = new byte[1024];

        var invalidMessage = "EMPTY";

        try
        {
            // Read initial message
            int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
            if (bytesRead == 0) return;

            string encryptedMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead);
            Console.WriteLine($"[Client {clientId}] Received (encrypted): {encryptedMessage}");
            string decryptedMessage = AesEncryption.Decrypt(encryptedMessage);
            Console.WriteLine($"[Client {clientId}] Received (decrypted): {decryptedMessage}");

            var parts = decryptedMessage.Split('-');
            Console.WriteLine(parts[0]);
            if (parts.Length != 2)
            {
                await Respond(clientId, invalidMessage, stream);
                Console.WriteLine("Invalid message format. Expected: 'SetName-Key'");
                return;
            };

            var setName = parts[0];
            var keyName = parts[1];

            if (!collection.ContainsKey(setName))
            {
                await Respond(clientId, invalidMessage, stream);
                Console.WriteLine($"Set not found: {setName}");
                return;
            };

            var itemsInSet = collection[setName];
            var matchingItem = itemsInSet.FirstOrDefault(item => item.ContainsKey(keyName));
            if (matchingItem == null)
            {
                await Respond(clientId, invalidMessage, stream);
                Console.WriteLine($"Key not found in set '{setName}': {keyName}");
                return;
            };

            var repeatCount = matchingItem[keyName];

            // Send multiple responses with logging
            for (int i = 0; i < repeatCount; i++)
            {
                string response = DateTime.Now.ToString("o");
                await Respond(clientId, response, stream);
                await Task.Delay(1000); // 1-second interval
            }

            Console.WriteLine($"[Client {clientId}] Finished sending responses.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Client {clientId}] Connection error: {ex.Message}");
        }
        finally
        {
            client.Close();
            Console.WriteLine($"Client {clientId} disconnected.");
        }
    }


    static Dictionary<string, List<Dictionary<string, int>>> GenerateCollection()
    {
        var numberWords = new[]
        {
            "One", "Two", "Three", "Four", "Five",
            "Six", "Seven", "Eight", "Nine", "Ten"
        };

        var collection = new Dictionary<string, List<Dictionary<string, int>>>();
        int number = 1;

        for (char c = 'A'; number <= 10; c++)
        {
            string setName = $"Set{c}";
            var list = new List<Dictionary<string, int>>();

            for (int i = 0; i < 2 && number <= 10; i++)
            {
                var word = numberWords[number - 1]; // convert number to word
                var item = new Dictionary<string, int>
                {
                    { word, number }
                };
                list.Add(item);
                number++;
            }

            collection[setName] = list;
        }

        return collection;
    }

    static async Task Respond(int clientId, string response, NetworkStream stream)
    {
        string encryptedResponse = AesEncryption.Encrypt(response);
        byte[] responseBytes = Encoding.UTF8.GetBytes(encryptedResponse);

        await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
        Console.WriteLine($"[Client {clientId}] Sent (decrypted): {response}");
        Console.WriteLine($"[Client {clientId}] Sent (encrypted): {encryptedResponse}");
    }
}
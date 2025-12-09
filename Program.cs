using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    private const string connectionString = "YOUR_STORAGE_CONNECTION_STRING";
    private const string queueName = "reminders";

    static async Task Main()
    {
        QueueClient queue = new QueueClient(connectionString, queueName);
        await queue.CreateIfNotExistsAsync();

        Console.WriteLine("=== Azure Delayed Reminder System ===");

        _ = Task.Run(() => BackgroundWorker(queue));

        while (true)
        {
            Console.Write("Введіть текст нагадування: ");
            string text = Console.ReadLine();

            Console.Write("Через скільки хвилин прислати нагадування? ");
            int minutes = int.Parse(Console.ReadLine());

            await AddReminder(queue, text, minutes);

            Console.WriteLine("Нагадування встановлено!\n");
        }
    }

    private static async Task AddReminder(QueueClient queue, string text, int delayMinutes)
    {
        var payload = new
        {
            message = text,
            created = DateTime.Now.ToString("u")
        };

        string json = JsonSerializer.Serialize(payload);

        await queue.SendMessageAsync(
            json,
            visibilityTimeout: TimeSpan.FromMinutes(delayMinutes),
            timeToLive: TimeSpan.FromDays(1)
        );
    }


    private static async Task BackgroundWorker(QueueClient queue)
    {
        while (true)
        {
            QueueMessage msg = null;

            try
            {
                var response = await queue.ReceiveMessageAsync(visibilityTimeout: TimeSpan.FromSeconds(5));

                msg = response.Value;

                if (msg != null)
                {

                    var data = JsonSerializer.Deserialize<ReminderMessage>(msg.MessageText);

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"\n🔔 НАГАДУВАННЯ ({DateTime.Now:T})");
                    Console.WriteLine($"Текст: {data.message}");
                    Console.WriteLine($"Створено: {data.created}\n");
                    Console.ResetColor();

                    await queue.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Помилка обробки: " + ex.Message);
            }

            await Task.Delay(10000);
        }
    }

    private class ReminderMessage
    {
        public string message { get; set; }
        public string created { get; set; }
    }
}

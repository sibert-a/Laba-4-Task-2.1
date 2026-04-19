using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Controller
{
    class Program
    {
        static bool isRunning = true;

        static void Main()
        {
            Console.Title = "КОНТРОЛЛЕР ТЕХНОЛОГИЧЕСКОГО ПРОЦЕССА";
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("                   КОНТРОЛЛЕР ТЕХНОЛОГИЧЕСКОГО ПРОЦЕССА             ");
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write("Введите IP-адрес пульта диспетчера (по умолчанию 127.0.0.1): ");
            string ip = Console.ReadLine();
            if (string.IsNullOrEmpty(ip)) ip = "127.0.0.1";

            Console.Write("Введите порт пульта диспетчера (по умолчанию 8889): ");
            string portStr = Console.ReadLine();
            int port = string.IsNullOrEmpty(portStr) ? 8889 : int.Parse(portStr);

            TcpClient client = new TcpClient();
            client.Connect(ip, port);
            NetworkStream stream = client.GetStream();
            Random rnd = new Random();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($" ПОДКЛЮЧЕНО К ПУЛЬТУ ДИСПЕТЧЕРА [{ip}:{port}]");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(" НАЧАЛО ПЕРЕДАЧИ ДАННЫХ (каждую секунду)");
            Console.WriteLine();
            Console.WriteLine("Нажмите 'Q' для выхода...\n");
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("╔═══════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                  КОНТРОЛЛЕР - ПЕРЕДАЧА ДАННЫХ                     ║");
            Console.WriteLine("╠═══════════════════════════════════════════════════════════════════╣");
            Console.WriteLine("║     ВРЕМЯ    │  ТЕМПЕРАТУРА │    ДАВЛЕНИЕ   │    ПРИМЕЧАНИЕ       ║");
            Console.WriteLine("╠══════════════╪══════════════╪═══════════════╪═════════════════════╣");
            Console.ForegroundColor = ConsoleColor.White;

            Thread inputThread = new Thread(() =>
            {
                while (isRunning)
                {
                    if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Q)
                    {
                        isRunning = false;
                        break;
                    }
                    Thread.Sleep(100);
                }
            });
            inputThread.IsBackground = true;
            inputThread.Start();

            while (isRunning)
            {
                // Генерация случайных значений по равномерному закону
                double temperature = rnd.NextDouble() * 100;      // 0 - 100°C
                double pressure = rnd.NextDouble() * 6;           // 0 - 6 атм

                // Форматирование времени
                string time = DateTime.Now.ToString("HH:mm:ss");

                // Отправка данных на пульт
                string data = $"{time}|{temperature:F2}|{pressure:F3}\n";
                byte[] buffer = Encoding.UTF8.GetBytes(data);
                stream.Write(buffer, 0, buffer.Length);
                stream.Flush();

                // Вывод в консоль контроллера
                Console.Write($"║   {time}   │");

                // Цвет температуры
                if (temperature < 30)
                    Console.ForegroundColor = ConsoleColor.Cyan;
                else if (temperature < 70)
                    Console.ForegroundColor = ConsoleColor.Yellow;
                else
                    Console.ForegroundColor = ConsoleColor.Red;

                if (temperature < 10)
                    Console.Write($"    {temperature:F2}°C    ");
                else if (temperature < 100)
                    Console.Write($"   {temperature:F2}°C    ");
                else
                    Console.Write($"  {temperature:F2}°C    ");

                Console.Write("│");

                // Цвет давления
                if (pressure < 2)
                    Console.ForegroundColor = ConsoleColor.Cyan;
                else if (pressure < 4)
                    Console.ForegroundColor = ConsoleColor.Yellow;
                else
                    Console.ForegroundColor = ConsoleColor.Red;

                if (pressure < 1)
                    Console.Write($"   {pressure:F3} атм   ");
                else if (pressure < 10)
                    Console.Write($"   {pressure:F3} атм   ");
                else
                    Console.Write($"  {pressure:F3} атм   ");

                Console.Write("│");

                // Примечания
                Console.ForegroundColor = ConsoleColor.White;
                if (temperature > 85 && pressure > 5.5)
                    Console.Write("КРИТИЧЕСКОЕ СОСТОЯНИЕ");
                else if (temperature > 85)
                    Console.Write("             ПЕРЕГРЕВ");
                else if (pressure > 5.5)
                    Console.Write("       ПЕРЕДАТИВЛЕНИЕ");
                else if (temperature > 70)
                    Console.Write("  ВЫСОКАЯ ТЕМПЕРАТУРА");
                else if (pressure > 4)
                    Console.Write("     ВЫСОКОЕ ДАВЛЕНИЕ");
                else
                    Console.Write("                НОРМА");

                Console.WriteLine("║");
                Console.ForegroundColor = ConsoleColor.White;

                Thread.Sleep(1000);
            }

            // НИЖНЯЯ РАМКА - ВЫВОДИТСЯ ПРИ ЗАВЕРШЕНИИ ПРОГРАММЫ
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("╚═══════════════════════════════════════════════════════════════════╝");

            // Закрытие соединения
            stream.Close();
            client.Close();

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\nСоединение закрыто. Работа контроллера завершена.");
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}
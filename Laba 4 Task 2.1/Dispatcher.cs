using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Dispatcher
{
    class Program
    {
        static bool serverRunning = true;
        static int clientCount = 0;

        static void Main()
        {
            Console.Title = "ПУЛЬТ ДИСПЕТЧЕРА";
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("                        ПУЛЬТ ДИСПЕТЧЕРА                                         ");
            Console.WriteLine("               ПРИЁМ ДАННЫХ ОТ КОНТРОЛЛЕРА ТЕХНОЛОГИЧЕСКОГО ПРОЦЕССА              ");
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write("Введите порт для приёма данных (по умолчанию 8889): ");
            string portStr = Console.ReadLine();
            int port = string.IsNullOrEmpty(portStr) ? 8889 : int.Parse(portStr);

            TcpListener listener = new TcpListener(IPAddress.Any, port);
            listener.Start();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($" СЕРВЕР ЗАПУЩЕН НА ПОРТУ {port}");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(" ОЖИДАНИЕ ПОДКЛЮЧЕНИЯ КОНТРОЛЛЕРА...");
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("Нажмите 'Q' для выхода...");
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.White;

            // Поток для остановки сервера по клавише Q
            Thread inputThread = new Thread(() =>
            {
                while (serverRunning)
                {
                    if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Q)
                    {
                        serverRunning = false;
                        listener.Stop();
                        break;
                    }
                    Thread.Sleep(100);
                }
            });
            inputThread.IsBackground = true;
            inputThread.Start();

            // Основной цикл приёма подключений
            while (serverRunning)
            {
                try
                {
                    if (listener.Pending())
                    {
                        TcpClient client = listener.AcceptTcpClient();
                        clientCount++;
                        string clientIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();

                        Console.ForegroundColor = ConsoleColor.Green;

                        Console.WriteLine($"         КОНТРОЛЛЕР #{clientCount} ПОДКЛЮЧИЛСЯ [{clientIp}]         ");
                        Console.WriteLine();
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════╗");
                        Console.WriteLine("║     ВРЕМЯ    │ ТЕМПЕРАТУРА  │   ДАВЛЕНИЕ    │ СОСТОЯНИЕ / ПРИМЕЧАНИЕ ║");
                        Console.WriteLine("╠══════════════╪══════════════╪═══════════════╪════════════════════════╣");
                        Console.ForegroundColor = ConsoleColor.White;

                        // Обработка данных от контроллера
                        NetworkStream stream = client.GetStream();
                        byte[] buffer = new byte[1024];
                        int bytesRead;

                        while (client.Connected && serverRunning)
                        {
                            if (stream.DataAvailable)
                            {
                                bytesRead = stream.Read(buffer, 0, buffer.Length);
                                string received = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                                string[] parts = received.Trim().Split('|');

                                if (parts.Length == 3)
                                {
                                    string time = parts[0];
                                    double temperature = double.Parse(parts[1]);
                                    double pressure = double.Parse(parts[2]);

                                    Console.Write($"║   {time}   │");

                                    // Цвет температуры
                                    if (temperature < 30)
                                        Console.ForegroundColor = ConsoleColor.Cyan;
                                    else if (temperature < 70)
                                        Console.ForegroundColor = ConsoleColor.Yellow;
                                    else
                                        Console.ForegroundColor = ConsoleColor.Red;

                                    // Выравнивание температуры (всегда 5 символов + °C)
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

                                    // Выравнивание давления (всегда 5 символов + атм)
                                    if (pressure < 1)
                                        Console.Write($"   {pressure:F3} атм   ");
                                    else if (pressure < 10)
                                        Console.Write($"   {pressure:F3} атм   ");
                                    else
                                        Console.Write($"  {pressure:F3} атм   ");

                                    Console.Write("│");

                                    // Состояние и примечания
                                    Console.ForegroundColor = ConsoleColor.White;
                                    if (temperature > 85 && pressure > 5.5)
                                    {
                                        Console.ForegroundColor = ConsoleColor.Red;
                                        Console.Write("      T>85°C И P>5.5 атм");
                                    }
                                    else if (temperature > 85)
                                    {
                                        Console.ForegroundColor = ConsoleColor.Red;
                                        Console.Write("       ПЕРЕГРЕВ (T>85°C)");
                                    }
                                    else if (pressure > 5.5)
                                    {
                                        Console.ForegroundColor = ConsoleColor.Red;
                                        Console.Write("ПЕРЕДАТИВЛЕНИЕ P>5.5 атм");
                                    }
                                    else if (temperature > 70)
                                    {
                                        Console.ForegroundColor = ConsoleColor.Yellow;
                                        Console.Write("     ВЫСОКАЯ ТЕМПЕРАТУРА");
                                    }
                                    else if (pressure > 4)
                                    {
                                        Console.ForegroundColor = ConsoleColor.Yellow;
                                        Console.Write("        ВЫСОКОЕ ДАВЛЕНИЕ");
                                    }
                                    else
                                    {
                                        Console.ForegroundColor = ConsoleColor.Green;
                                        Console.Write("                   НОРМА");
                                    }

                                    Console.WriteLine("║");
                                    Console.ForegroundColor = ConsoleColor.White;
                                }
                            }
                            Thread.Sleep(10);
                        }

                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════╝");
                        Console.WriteLine();
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"           КОНТРОЛЛЕР #{clientCount} ОТКЛЮЧИЛСЯ        ");
                        Console.WriteLine();
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("ОЖИДАНИЕ НОВОГО ПОДКЛЮЧЕНИЯ...");
                        Console.WriteLine();
                        Console.ForegroundColor = ConsoleColor.White;

                        stream.Close();
                        client.Close();
                    }
                    Thread.Sleep(100);
                }
                catch (Exception ex)
                {
                    if (serverRunning)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"Ошибка: {ex.Message}");
                        Console.ForegroundColor = ConsoleColor.White;
                    }
                }
            }

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\nСервер остановлен.");
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}
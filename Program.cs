using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Text.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;


/*
 * SToP AND START THREADS
 1. Create a CancellationTokenSource in Main:
CancellationTokenSource cts = new CancellationTokenSource();

2. Pass the token to your loop method:
Task.Run(() => RunDisplayLoop(schedule, todayRuns, lockObj, cts.Token));

3. Update the loop method to honor the token:
void RunDisplayLoop(Schedule schedule, List<Run> todayRuns, object lockObj, CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        // your loop logic
        Thread.Sleep(1000);
    }

    Console.WriteLine("Display loop stopped.");
}

4. To stop it, call:
cts.Cancel();

🧠 You can use the same token for all loops:

Just pass the same cts.Token to each method.

Let me know if you want to stop all loops on a key press like "Q".
 * 
 * 
 * 
*/



namespace SprinklerController
{
    internal class Program
    {
        private const string ConfigFilePath = "config.json";
        int[][] schedule;
        public static TimeSpan startTime = new TimeSpan();
        public static DateTime LastFileTimestamp;
        //public static DateTime LastWriteTime;
        public static DefaultLayout DL = new DefaultLayout();
        public static ManualLayout ML = new ManualLayout();
        public static DisplayMode Mode = DisplayMode.Default;
        public static CancellationTokenSource ctsDefaultDisplay = new CancellationTokenSource();
        //public static CancellationTokenSource ctsManualDisplay = new CancellationTokenSource();
        public static string[] days = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

        static void Main(string[] args)
        {
            Console.Clear(); // Clear screen at the top of the new process
            LastFileTimestamp = File.GetLastWriteTime("config.json");
            var config = LoadConfig(ConfigFilePath);

            var schedule = config.Schedule.Select(row => row.ToArray()).ToArray();
            var hh = config.StartTimeHours;
            var mm = config.StartTimeMinutes;
            startTime = new TimeSpan(hh, mm, 0); // 6:00 AM
            object lockObj = new object();
            List<ValveRun> todayRuns = BuildTodaySchedule(schedule, startTime);

            //ctsManualDisplay.Cancel();

            Task.Run(() => RunKeyboardLoop(schedule, todayRuns, lockObj));
            Task.Run(() => RunDefaultDisplayLoop(schedule, todayRuns, lockObj, Mode, ctsDefaultDisplay.Token));
            //Task.Run(() => RunManualDisplayLoop(schedule, todayRuns, lockObj, ctsManualDisplay.Token));
            //Task.Run(() => RunRelayLoop(todayRuns, lockObj, ctsManualDisplay.Token));

            Thread.Sleep(Timeout.Infinite);
            //Console.ReadLine(); // Keep the main thread alive
        }

        static SprinklerConfig LoadConfig(string path)
        {
            if (!File.Exists(path))
            {
                AnsiConsole.MarkupLine($"[red]Config file not found: {path}[/]");
                Environment.Exit(1);
            }

            string json = File.ReadAllText(path);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<SprinklerConfig>(json, options)!;
        }

        static List<int> GetOnRelays(string readallResponse)
        {
            // Accepts "0x51" or "81"
            int value = readallResponse.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? Convert.ToInt32(readallResponse, 16)
                : int.Parse(readallResponse);

            var onRelays = new List<int>();

            for (int i = 0; i < 8; i++)
            {
                if ((value & (1 << i)) != 0)
                {
                    onRelays.Add(i);
                }
            }

            return onRelays;
        }

        bool ClearAllRelays(SerialPort rPort)
        {
            try
            {
                rPort.WriteLine("relay readall\r");
                var response = rPort.ReadLine().Trim();
                var onRelays = GetOnRelays(response);
                foreach (var relay in onRelays)
                {
                    rPort.WriteLine($"relay off {relay}");
                }
                return true;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Failed to clear relays: {ex.Message}[/]");
                return false;
            }
        }

        static List<ValveRun> BuildTodaySchedule(int[][] schedule, TimeSpan startTime)
        {
            int day = (int)DateTime.Now.DayOfWeek;

            var list = new List<ValveRun>();
            TimeSpan current = startTime;

            for (int valve = 0; valve < schedule[day].Length; valve++)
            {
                int minutes = schedule[day][valve];
                if (minutes > 0)
                {
                    list.Add(new ValveRun
                    {
                        ValveIndex = valve,
                        Start = current,
                        End = current.Add(TimeSpan.FromMinutes(minutes))
                    });
                    current = current.Add(TimeSpan.FromMinutes(minutes));
                }
            }

            return list;
        }

        static void RunDefaultDisplayLoop(int[][] schedule, List<ValveRun> todayRuns, object lockObj, DisplayMode Mode, CancellationToken token)
        {
            //if (Mode == DisplayMode.Default)
            //DL.DL(schedule, todayRuns, startTime, lockObj, Mode, token);

            Debug.WriteLine($"token.IsCancellationRequested {token.IsCancellationRequested}");
            //while (!token.IsCancellationRequested)
            {
                AnsiConsole.Live(new Panel("")).Start(ctx =>
                {
                    while (!token.IsCancellationRequested)
                    {
                        var layout = new Grid();
                        layout.AddColumn();
                        layout.AddColumn();
                        var m = Program.Mode;
                        var table = new Table().Border(TableBorder.Rounded);
                        table.AddColumn("[yellow]Day[/]");
                        for (int i = 0; i < schedule[0].Length; i++)
                            table.AddColumn($"V{i + 1}");

                        for (int day = 0; day < 7; day++)
                        {
                            var row = new List<IRenderable>
                        {
                            new Markup(day == (int)DateTime.Now.DayOfWeek ? $"[bold green]{days[day]}[/]" : days[day])
                        };

                            for (int valve = 0; valve < schedule[day].Length; valve++)
                                row.Add(new Markup(schedule[day][valve] > 0 ? schedule[day][valve].ToString() : "-"));

                            table.AddRow(row);
                        }

                        string status = "[gray]All valves are OFF[/]";
                        var now = DateTime.Now.TimeOfDay;

                        lock (lockObj)
                        {
                            foreach (var run in todayRuns)
                            {
                                if (now >= run.Start && now < run.End)
                                {
                                    var remaining = run.End - now;
                                    status = $"[green]Valve {run.ValveIndex + 1} is ON[/] ([bold]{(int)remaining.TotalMinutes}:{remaining.Seconds.ToString("D2")}[/] min remaining)";
                                    break;
                                }
                            }
                        }

                        var panel = new Panel(table)
                            .Header("Sprinkler Schedule")
                            .Expand();

                        layout.AddRow(panel);
                        layout.AddRow(new Markup($"[blue]Today is {DateTime.Now:dddd}, StartTime {startTime}, Time {DateTime.Now.ToString("HH:mm:ss")}[/]"));
                        layout.AddRow(new Markup(status));


                        ctx.UpdateTarget(layout);
                        Thread.Sleep(5000);
                    }
                });
            }







            //if (Mode == DisplayMode.Manual)
            //    DL.ML(schedule, todayRuns, startTime, lockObj, Mode, token);

            //else
            //ML.ManualDisplay(schedule, lockObj);

            //var days = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

            //AnsiConsole.Live(new Panel("")).Start(ctx =>
            //{
            //    while (true)
            //    {
            //        var layout = new Grid();
            //        layout.AddColumn();
            //        layout.AddColumn();

            //        var table = new Table().Border(TableBorder.Rounded);
            //        table.AddColumn("[yellow]Day[/]");
            //        for (int i = 0; i < schedule[0].Length; i++)
            //            table.AddColumn($"V{i + 1}");

            //        for (int day = 0; day < 7; day++)
            //        {
            //            var row = new List<IRenderable>
            //            {
            //                new Markup(day == (int)DateTime.Now.DayOfWeek ? $"[bold green]{days[day]}[/]" : days[day])
            //            };

            //            for (int valve = 0; valve < schedule[day].Length; valve++)
            //                row.Add(new Markup(schedule[day][valve] > 0 ? schedule[day][valve].ToString() : "-"));

            //            table.AddRow(row);
            //        }

            //        string status = "[gray]All valves are OFF[/]";
            //        var now = DateTime.Now.TimeOfDay;

            //        lock (lockObj)
            //        {
            //            foreach (var run in todayRuns)
            //            {
            //                if (now >= run.Start && now < run.End)
            //                {
            //                    var remaining = run.End - now;
            //                    status = $"[green]Valve {run.ValveIndex + 1} is ON[/] ([bold]{(int)remaining.TotalMinutes}:{remaining.Seconds.ToString("D2")}[/] min remaining)";
            //                    break;
            //                }
            //            }
            //        }

            //        var panel = new Panel(table)
            //            .Header("Sprinkler Schedule")
            //            .Expand();

            //        layout.AddRow(panel);
            //        layout.AddRow(new Markup($"[blue]Today is {DateTime.Now:dddd}, StartTime {startTime}, Time {DateTime.Now.ToString("HH:mm:ss")}[/]"));
            //        layout.AddRow(new Markup(status));


            //        // This will start a new process and immediatly kill the current one, effectively refreshing the console app
            //        if (File.GetLastWriteTime("config.json") > LastFileTimestamp)
            //        {
            //            //This works, if the json file is changed manually or by a HTTP call to the controller, the program will restart causing the file to reload.
            //            Console.WriteLine($"{Environment.NewLine}");
            //            Process.Start(Environment.ProcessPath!);
            //            Environment.Exit(0);
            //        }

            //        ctx.UpdateTarget(layout);
            //        Thread.Sleep(5000);
            //    }
            //});
        }

        static void RunManualDisplayLoop(int[][] schedule, List<ValveRun> todayRuns, object lockObj, CancellationToken token)
        {
            ML.ManualDisplay(schedule, Mode, lockObj, token);
        }

        static void RunRelayLoop(List<ValveRun> runs, object lockObj, CancellationToken token)
        {
            using var relayPort = new SerialPort("COM3", 9600); // Adjust as needed
            relayPort.Handshake = Handshake.None;  // <- This sets flow control to "None"
            try
            {
                relayPort.Open();

                // Send command
                relayPort.Write("relay readall\r");

                // Read and discard the echoed command
                var v = relayPort.ReadLine();
                // Read response
                string response = relayPort.ReadLine().Trim();

                // Parse it
                var onRelays = GetOnRelays(response);

            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Failed to open COM port: {ex.Message}[/]");
                return;
            }

            while (true)
            {

                /*

                 Command	Description
                    relay on x	Turn ON relay number x (0-based)
                    relay off x	Turn OFF relay number x
                    relay toggle x	Toggle relay number x (on→off, off→on)
                    relay read x	Returns on or off for relay x
                    relay readall	Returns 8-bit hex status of all relays
                 */

                var now = DateTime.Now.TimeOfDay;


                lock (lockObj)
                {
                    foreach (var run in runs)
                    {

                        bool shouldBeOn = now >= run.Start && now < run.End;

                        if (shouldBeOn && !run.IsRunning)
                        {
                            relayPort.WriteLine($"ON {run.ValveIndex}");
                            run.IsRunning = true;
                        }
                        else if (!shouldBeOn && run.IsRunning)
                        {
                            relayPort.WriteLine($"OFF {run.ValveIndex}");
                            run.IsRunning = false;
                        }
                    }
                }

                Thread.Sleep(1000);
            }
        }

        static void RunKeyboardLoop(int[][] schedule, List<ValveRun> todayRuns, object lockObj)
        {
            while (true)
            {
                //Look for Q or q from user to stop program
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    //KMDB add case statement for up/down arrowsand left/right
                    if (key == ConsoleKey.Q)
                    {
                        Console.WriteLine($"{Environment.NewLine}");
                        Console.WriteLine("Program stopped by user");
                        Environment.Exit(0);
                    }
                    if (key == ConsoleKey.M)
                    {
                        if (Mode == DisplayMode.Default)
                        {
                            Mode = DisplayMode.Manual;
                            //ctsDefaultDisplay.Cancel();
                            //ctsDefaultDisplay.Dispose();
                            Console.Clear();
                            Console.WriteLine($"Manual mode");
                            //ctsManualDisplay = new CancellationTokenSource();
                            // run ManualLoop
                            //Task.Run(() => RunManualDisplayLoop(schedule, todayRuns, lockObj, ctsManualDisplay.Token));
                        }
                        else
                        {
                            Mode = DisplayMode.Default;
                            //ctsManualDisplay.Cancel();
                            //ctsManualDisplay.Dispose();
                            //ctsDefaultDisplay = new CancellationTokenSource();
                            //Debug.WriteLine(ctsDefaultDisplay.IsCancellationRequested);
                            Console.Clear();
                            Console.WriteLine($"Default mode");
                            //ctsDefaultDisplay = new CancellationTokenSource();
                            //Task.Run(() => RunDefaultDisplayLoop(schedule, todayRuns, lockObj, Mode, ctsDefaultDisplay.Token));
                        }
                        //Console.WriteLine($"Manual mode");
                    }
                    if (key == ConsoleKey.UpArrow)
                    {
                        Console.WriteLine($"Up Arrow");
                    }
                    if (key == ConsoleKey.DownArrow)
                    {
                        Console.WriteLine($"Down Arrow");
                    }
                    if (key == ConsoleKey.LeftArrow)
                    {
                        Console.WriteLine($"Left Arrow");
                    }
                    if (key == ConsoleKey.RightArrow)
                    {
                        Console.WriteLine($"Right Arrow");
                    }
                }
                Thread.Sleep(1000);
            }
        }
    }

    public enum DisplayMode
    {
        Default,
        Manual
    };

    class SprinklerConfig
    {
        public int StartTimeHours { get; set; } // in minutes, e.g., 600 = 6:00 AM
        public int StartTimeMinutes { get; set; } // in minutes, e.g., 34 = 6:34 AM
        public List<List<int>> Schedule { get; set; } = new();
    }

    class ValveRun
    {
        public int ValveIndex { get; set; }
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
        public bool IsRunning { get; set; } = false;
    }
}

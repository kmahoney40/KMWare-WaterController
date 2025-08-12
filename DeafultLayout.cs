//using Spectre.Console;
//using Spectre.Console.Rendering;
//using System;
//using System.Collections.Generic;
//using System.Diagnostics;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace SprinklerController
//{
//    internal class DeafultLayout
//    {
//        void DL()
//        {
//            var layout = new Grid();
//            layout.AddColumn();
//            layout.AddColumn();

//            var table = new Table().Border(TableBorder.Rounded);
//            table.AddColumn("[yellow]Day[/]");
//            for (int i = 0; i < schedule[0].Length; i++)
//                table.AddColumn($"V{i + 1}");

//            for (int day = 0; day < 7; day++)
//            {
//                var row = new List<IRenderable>
//                        {
//                            new Markup(day == (int)DateTime.Now.DayOfWeek ? $"[bold green]{days[day]}[/]" : days[day])
//                        };

//                for (int valve = 0; valve < schedule[day].Length; valve++)
//                    row.Add(new Markup(schedule[day][valve] > 0 ? schedule[day][valve].ToString() : "-"));

//                table.AddRow(row);
//            }

//            string status = "[gray]All valves are OFF[/]";
//            var now = DateTime.Now.TimeOfDay;

//            lock (lockObj)
//            {
//                foreach (var run in todayRuns)
//                {
//                    if (now >= run.Start && now < run.End)
//                    {
//                        var remaining = run.End - now;
//                        status = $"[green]Valve {run.ValveIndex + 1} is ON[/] ([bold]{(int)remaining.TotalMinutes}:{remaining.Seconds.ToString("D2")}[/] min remaining)";
//                        break;
//                    }
//                }
//            }

//            var panel = new Panel(table)
//                .Header("Sprinkler Schedule")
//                .Expand();

//            layout.AddRow(panel);
//            layout.AddRow(new Markup($"[blue]Today is {DateTime.Now:dddd}, StartTime {startTime}, Time {DateTime.Now.ToString("HH:mm:ss")}[/]"));
//            layout.AddRow(new Markup(status));


//            // This will start a new process and immediatly kill the current one, effectively refreshing the console app
//            if (File.GetLastWriteTime("config.json") > LastFileTimestamp)
//            {
//                //This works, if the json file is changed manually or by a HTTP call to the controller, the program will restart causing the file to reload.
//                Console.WriteLine($"{Environment.NewLine}");
//                Process.Start(Environment.ProcessPath!);
//                Environment.Exit(0);
//            }

//            ctx.UpdateTarget(layout);
//            Thread.Sleep(5000);
//        }
//    }
//}

using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static SprinklerController.Program;

namespace SprinklerController
{
    internal class DefaultLayout
    {
        private string[] days = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        public DefaultLayout() { }
        public void DL(int[][] schedule, List<ValveRun> todayRuns, TimeSpan startTime, object lockObj, DisplayMode Mode, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                AnsiConsole.Live(new Panel("")).Start(ctx =>
                {
                    //while (!token.IsCancellationRequested)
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

            while (token.IsCancellationRequested)
            {
                Console.WriteLine("Manual Mode");
                Thread.Sleep(5000);
            }
        }

        public void ML(int[][] schedule, List<ValveRun> todayRuns, TimeSpan startTime, object lockObj, DisplayMode Mode, CancellationToken token)
        {

        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Rendering;
using static SprinklerController.Program;

namespace SprinklerController
{
    internal class ManualLayout
    {
        private string[] days = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

        public ManualLayout() { }

        public void ManualDisplay(int [][] schedule, DisplayMode mode, Object lockObj, CancellationToken token)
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

                        var table = new Table().Border(TableBorder.Rounded);
                        table.AddColumn("[yellow]Day[/]");
                        for (int i = 0; i < schedule[0].Length; i++)
                            table.AddColumn($"V{i + 1}");

                        for (int day = 0; day < 1; day++)
                        {
                            var row = new List<IRenderable>
                        {
                            new Markup(day == (int)DateTime.Now.DayOfWeek ? $"[bold green]{days[day]}[/]" : days[day])
                        };

                            for (int valve = 0; valve < schedule[day].Length; valve++)
                                row.Add(new Markup(schedule[day][valve] > 0 ? schedule[day][valve].ToString() : "-"));

                            table.AddRow(row);
                        }

                        var panel = new Panel(table)
                            .Header("Manual Schedule")
                            .Expand();

                        layout.AddRow(panel);
                        layout.AddRow(new Markup($"[blue]Today is {DateTime.Now:dddd}, StartTime {DateTime.Now:dddd}, Time {DateTime.Now.ToString("HH:mm:ss")}[/]"));
                        //layout.AddRow(new Markup(status));


                        ctx.UpdateTarget(layout);
                        Thread.Sleep(5000);
                    }
                });
            }
        }
    }
}

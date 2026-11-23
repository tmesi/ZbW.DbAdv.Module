namespace EFCoreDemo
{
    using EFCoreDemo.Demos;

    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            var running = true;
            while (running)
            {
                Console.Clear();
                Console.WriteLine("EF Core Demo – Daten abfragen, laden und ändern");
                Console.WriteLine();
                Console.WriteLine("  1  Datenabfragen (LINQ)");
                Console.WriteLine("  2  Verknüpfte Daten laden");
                Console.WriteLine("  3  Daten ändern, erstellen, löschen");
                Console.WriteLine("  4  Repository und Unit of Work");
                Console.WriteLine();
                Console.WriteLine("  R  Datenbank zurücksetzen");
                Console.WriteLine($"  L  SQL-Logging ein/aus (zurzeit {(CourseContext.LogSql ? "ein" : "aus")})");
                Console.WriteLine("  0  Ende");
                Console.WriteLine();
                Console.Write("Auswahl: ");

                var choice = Console.ReadLine()?.Trim().ToUpperInvariant();
                switch (choice)
                {
                    case "1":
                        new QueryDemos().Run();
                        break;
                    case "2":
                        new LoadingDemos().Run();
                        break;
                    case "3":
                        new EditDemos().Run();
                        break;
                    case "4":
                        new UnitOfWorkDemos().Run();
                        break;
                    case "R":
                        DemoRunner.ResetDatabase();
                        DemoRunner.WaitForEnter("Zurück zum Menü mit Enter …");
                        break;
                    case "L":
                        CourseContext.LogSql = !CourseContext.LogSql;
                        break;
                    case "0":
                        running = false;
                        break;
                    default:
                        DemoRunner.WaitForEnter("Unbekannte Auswahl. Zurück zum Menü mit Enter …");
                        break;
                }
            }
        }
    }
}

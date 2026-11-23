namespace EFCoreDemo
{
    using System.Data.Common;
    using System.Globalization;
    using Microsoft.EntityFrameworkCore;

    // Hilfsmethoden für den Ablauf der Demo: Datenbank zurücksetzen, Schritte ausführen, Ausgaben formatieren
    public static class DemoRunner
    {
        private const string Separator = "══════════════════════════════════════════════════════════════════════";

        // Startet einen Block: leere Seite, Titel, Datenbank zurücksetzen
        public static void StartBlock(string title)
        {
            ClearScreen();
            WriteLine(Separator, ConsoleColor.Cyan);
            WriteLine($" {title}", ConsoleColor.Cyan);
            WriteLine(Separator, ConsoleColor.Cyan);
            Console.WriteLine();

            ResetDatabase();
            WaitForEnter("Zum ersten Schritt mit Enter …");
        }

        // Löscht die Datenbank und erstellt sie mit allen Migrationen (inkl. Seed-Daten) neu.
        // Ersetzt «dotnet ef database drop --force» und «dotnet ef database update».
        public static void ResetDatabase()
        {
            var logSql = CourseContext.LogSql;
            CourseContext.LogSql = false;

            try
            {
                using (var context = new CourseContext())
                {
                    context.Database.EnsureDeleted();
                    context.Database.Migrate();
                }
            }
            finally
            {
                CourseContext.LogSql = logSql;
            }

            Note("Datenbank EFCoreDemo neu erstellt (alle Migrationen, inkl. Seed-Daten).");
        }

        // Ein Schritt auf einer eigenen Seite: Titel und Frage an die Klasse, Enter, Ausführung,
        // Anzahl SQL-Befehle, Enter. Exceptions werden ausgegeben statt das Programm zu beenden
        // (einige Schritte provozieren sie absichtlich).
        public static void Step(string title, string question, Action action)
        {
            ClearScreen();
            WriteLine(Separator, ConsoleColor.Cyan);
            WriteLine($" {title}", ConsoleColor.Cyan);
            WriteLine(Separator, ConsoleColor.Cyan);
            Console.WriteLine();
            WriteLine($" ? {question}", ConsoleColor.Magenta);
            Console.WriteLine();
            WaitForEnter("Starten mit Enter …");

            CourseContext.ResetSqlCount();

            try
            {
                action();
            }
            catch (Exception ex)
            {
                WriteException(ex);
            }

            Console.WriteLine();
            WriteLine($"── SQL-Befehle in diesem Schritt: {CourseContext.SqlCount} ──", ConsoleColor.Cyan);
            WaitForEnter("Weiter mit Enter …");
        }

        // Zwischenhalt innerhalb eines Schritts, danach der Titel des nächsten Teils
        public static void Part(string text)
        {
            Console.WriteLine();
            WaitForEnter("Weiter mit Enter …");
            Note(text);
        }

        // Kommentar für die Klasse, hebt sich von den Daten und vom SQL ab
        public static void Note(string text)
        {
            WriteLine($">> {text}", ConsoleColor.Green);
        }

        // Daten aus der Datenbank, eingerückt
        public static void Output(string text)
        {
            Console.WriteLine($"   {text}");
        }

        public static void WaitForEnter(string text)
        {
            WriteLine($"   {text}", ConsoleColor.DarkGray);
            Console.ReadLine();
        }

        // Ein ausgeführter SQL-Befehl: Nummer und Dauer, Parameter, SQL
        public static void WriteSql(int number, DbCommand command, TimeSpan duration)
        {
            WriteLine($"  ┌─ SQL {number} · {duration.TotalMilliseconds:F0} ms", ConsoleColor.Yellow);

            foreach (DbParameter parameter in command.Parameters)
            {
                WriteLine($"  │  {parameter.ParameterName} = {FormatValue(parameter.Value)}", ConsoleColor.DarkGray);
            }

            foreach (var line in command.CommandText.Split('\n'))
            {
                WriteLine($"  │  {line.TrimEnd('\r')}", ConsoleColor.DarkYellow);
            }

            WriteLine("  └─", ConsoleColor.Yellow);
        }

        // Alle Entities im ChangeTracker als Tabelle: Typ, Schlüssel, Status
        public static void PrintEntries(DbContext context)
        {
            var entries = context.ChangeTracker.Entries().ToList();
            if (entries.Count == 0)
            {
                Output("(ChangeTracker ist leer)");
                return;
            }

            Output($"{"Entity",-10} {"Schlüssel",-24} {"Status",-10}");
            Output($"{new string('-', 10)} {new string('-', 24)} {new string('-', 10)}");

            foreach (var entry in entries)
            {
                var keyValues = new List<string>();
                foreach (var keyProperty in entry.Metadata.FindPrimaryKey()!.Properties)
                {
                    keyValues.Add($"{keyProperty.Name}={entry.Property(keyProperty.Name).CurrentValue}");
                }

                Output($"{entry.Metadata.ClrType.Name,-10} {string.Join(", ", keyValues),-24} {entry.State,-10}");
            }
        }

        private static string FormatValue(object? value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "NULL";
            }

            if (value is string text)
            {
                return $"'{text}'";
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static void WriteException(Exception ex)
        {
            WriteLine($"!! {ex.GetType().Name}: {ex.Message}", ConsoleColor.Red);

            var inner = ex.InnerException;
            while (inner != null)
            {
                WriteLine($"   innere Exception {inner.GetType().Name}: {inner.Message}", ConsoleColor.Red);
                inner = inner.InnerException;
            }
        }

        private static void ClearScreen()
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
                // Ausgabe ist umgeleitet (z. B. in eine Datei): nicht löschen
            }
        }

        private static void WriteLine(string text, ConsoleColor color)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ForegroundColor = previousColor;
        }
    }
}

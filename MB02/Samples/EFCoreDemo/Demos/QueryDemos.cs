namespace EFCoreDemo.Demos
{
    using EFCoreDemo.Models;
    using Microsoft.EntityFrameworkCore;

    // Block 1: Datenabfragen mit LINQ
    public class QueryDemos
    {
        public void Run()
        {
            DemoRunner.StartBlock("Block 1: Datenabfragen (LINQ)");

            DemoRunner.Step(
                "1.1 Query-Syntax",
                "Wann wird das SQL ausgeführt – bei der Definition der Abfrage oder beim foreach?",
                QuerySyntax);
            DemoRunner.Step(
                "1.2 Methodensyntax (Extension Methods)",
                "Unterscheidet sich das SQL von 1.1?",
                MethodSyntax);
            DemoRunner.Step(
                "1.3 Deferred Execution",
                "Wie oft geht EF in die Datenbank?",
                DeferredExecution);
            DemoRunner.Step(
                "1.4 Abfrage schrittweise zusammensetzen",
                "Welche Bedingungen stehen im WHERE?",
                ComposeQuery);
            DemoRunner.Step(
                "1.5 Projektion",
                "Welche Spalten holt das SQL im zweiten Teil? Braucht es für den Autor ein Include?",
                Projection);
            DemoRunner.Step(
                "1.6 Sortieren und Paging",
                "Wie werden Skip und Take in SQL übersetzt?",
                SortingAndPaging);
            DemoRunner.Step(
                "1.7 Einzelne Objekte: First, Single",
                "Warum holt Single mehr Zeilen als First?",
                FirstAndSingle);
            DemoRunner.Step(
                "1.8 Aggregate",
                "Wie viele SQL-Befehle braucht es für fünf Kennzahlen?",
                Aggregates);
            DemoRunner.Step(
                "1.9 Gruppieren",
                "Wo wird gruppiert – in der Datenbank oder im Speicher?",
                Grouping);
            DemoRunner.Step(
                "1.10 Join",
                "Wer fehlt im Ergebnis?",
                Join);
            DemoRunner.Step(
                "1.11 Find und der Cache des Context",
                "Erzeugt das zweite Find(4) SQL? Welchen Titel liefert Single am Schluss?",
                FindAndCache);
        }

        private void QuerySyntax()
        {
            using (var context = new CourseContext())
            {
                var query =
                    from c in context.Courses
                    where c.Title.Contains("C#")
                    orderby c.Title
                    select c;

                DemoRunner.Note("Die Abfrage ist definiert – bisher wurde kein SQL ausgeführt.");

                foreach (var course in query)
                {
                    DemoRunner.Output(course.Title);
                }
            }
        }

        private void MethodSyntax()
        {
            using (var context = new CourseContext())
            {
                // Gleiche Abfrage wie 1.1 – im Log steht dasselbe SQL
                var query = context.Courses
                    .Where(c => c.Title.Contains("C#"))
                    .OrderBy(c => c.Title);

                foreach (var course in query)
                {
                    DemoRunner.Output(course.Title);
                }
            }
        }

        private void DeferredExecution()
        {
            using (var context = new CourseContext())
            {
                IQueryable<Course> query = context.Courses;
                DemoRunner.Note("1. context.Courses – kein SQL");

                query = query.Where(c => c.Level == CourseLevel.Beginner);
                DemoRunner.Note("2. Where – kein SQL");

                query = query.OrderBy(c => c.Title);
                DemoRunner.Note("3. OrderBy – kein SQL");

                DemoRunner.Part("4. ToList() – jetzt wird das SQL ausgeführt:");
                var courses = query.ToList();
                DemoRunner.Output($"{courses.Count} Kurse geladen");

                DemoRunner.Part("5. Die Abfrage nochmals durchlaufen – das SQL wird nochmals ausgeführt:");
                foreach (var course in query)
                {
                    DemoRunner.Output(course.Title);
                }

                DemoRunner.Part("6. Die Liste durchlaufen – kein SQL, die Daten sind im Speicher:");
                foreach (var course in courses)
                {
                    DemoRunner.Output(course.Title);
                }
            }
        }

        private void ComposeQuery()
        {
            // Typisch für Suchmasken: Bedingungen nur anhängen, wenn ein Filter gesetzt ist.
            // Experiment: maxPrice auf null setzen und das SQL vergleichen.
            string? titleFilter = "Javascript";
            decimal? maxPrice = 100m;

            using (var context = new CourseContext())
            {
                IQueryable<Course> query = context.Courses;

                if (titleFilter != null)
                {
                    query = query.Where(c => c.Title.Contains(titleFilter));
                }

                if (maxPrice != null)
                {
                    query = query.Where(c => c.FullPrice <= maxPrice);
                }

                foreach (var course in query)
                {
                    DemoRunner.Output($"{course.Title} ({course.FullPrice})");
                }
            }
        }

        private void Projection()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Note("Ganze Entities: alle Spalten von Courses");
                var courses = context.Courses
                    .Where(c => c.Level == CourseLevel.Beginner)
                    .ToList();
                DemoRunner.Output($"{courses.Count} Kurse geladen");

                DemoRunner.Part("Projektion auf ein anonymes Objekt: nur zwei Spalten, der JOIN kommt über die Navigation");
                var query = context.Courses
                    .Where(c => c.Level == CourseLevel.Beginner)
                    .Select(c => new { c.Title, AuthorName = c.Author.Name });

                foreach (var item in query)
                {
                    DemoRunner.Output($"{item.Title} – {item.AuthorName}");
                }
            }
        }

        private void SortingAndPaging()
        {
            using (var context = new CourseContext())
            {
                // Seite 2 bei 3 Kursen pro Seite
                var pageIndex = 2;
                var pageSize = 3;

                var page = context.Courses
                    .OrderBy(c => c.Level)
                    .ThenBy(c => c.Title)
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                foreach (var course in page)
                {
                    DemoRunner.Output($"{course.Level,-12} {course.Title}");
                }
            }
        }

        private void FirstAndSingle()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Note("First: TOP(1)");
                var first = context.Courses
                    .OrderBy(c => c.FullPrice)
                    .First(c => c.FullPrice > 100);
                DemoRunner.Output($"Günstigster Kurs über 100: {first.Title} ({first.FullPrice})");

                DemoRunner.Part("FirstOrDefault ohne Treffer: null statt Exception");
                var none = context.Courses.FirstOrDefault(c => c.FullPrice > 1000);
                DemoRunner.Output(none == null ? "Kein Kurs über 1000" : none.Title);

                DemoRunner.Part("Single: TOP(2) – EF muss prüfen, ob es wirklich nur einen Treffer gibt");
                var single = context.Courses.Single(c => c.Id == 4);
                DemoRunner.Output(single.Title);

                DemoRunner.Part("Single mit mehreren Treffern:");
                DemoRunner.Output(context.Courses.Single(c => c.Level == CourseLevel.Beginner).Title);
            }
        }

        private void Aggregates()
        {
            using (var context = new CourseContext())
            {
                // Jede Aggregat-Methode führt sofort ein eigenes SQL aus
                var count = context.Courses.Count();
                var beginnerCount = context.Courses.Count(c => c.Level == CourseLevel.Beginner);
                var minPrice = context.Courses.Min(c => c.FullPrice);
                var maxPrice = context.Courses.Max(c => c.FullPrice);
                var averagePrice = context.Courses.Average(c => c.FullPrice);

                DemoRunner.Output($"Anzahl: {count}, davon Beginner: {beginnerCount}");
                DemoRunner.Output($"Preis min {minPrice}, max {maxPrice}, Durchschnitt {averagePrice:F2}");
            }
        }

        private void Grouping()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Note("a) Gruppieren in der Datenbank: GROUP BY, nur Schlüssel und Aggregate");
                var statistics =
                    from c in context.Courses
                    group c by c.Level
                    into g
                    select new { Level = g.Key, Count = g.Count(), AveragePrice = g.Average(c => c.FullPrice) };

                foreach (var item in statistics)
                {
                    DemoRunner.Output($"{item.Level,-12} {item.Count} Kurse, Durchschnitt {item.AveragePrice:F2}");
                }

                DemoRunner.Part("b) Gruppen mit den Kursen darin: SQL sortiert nur (ORDER BY), gruppiert wird im Speicher");
                var groups = context.Courses
                    .GroupBy(c => c.Level)
                    .ToList();

                foreach (var group in groups)
                {
                    DemoRunner.Output($"{group.Key}");
                    foreach (var course in group)
                    {
                        DemoRunner.Output($"   {course.Title}");
                    }
                }
            }
        }

        private void Join()
        {
            using (var context = new CourseContext())
            {
                // Expliziter Join – nötig, wenn es keine Navigation gibt.
                // AuthorId ist eine Shadow Property, deshalb EF.Property.
                var query =
                    from c in context.Courses
                    join a in context.Authors on EF.Property<int>(c, "AuthorId") equals a.Id
                    orderby a.Name, c.Title
                    select new { CourseTitle = c.Title, AuthorName = a.Name };

                foreach (var item in query)
                {
                    DemoRunner.Output($"{item.AuthorName,-16} {item.CourseTitle}");
                }

                DemoRunner.Note("John Smith fehlt: INNER JOIN, er hat keine Kurse.");
            }
        }

        private void FindAndCache()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Note("Find(4): Kurs ist noch nicht im Context – SQL");
                var course1 = context.Courses.Find(4)!;
                DemoRunner.Output(course1.Title);

                DemoRunner.Part("Find(4) nochmals: Kurs ist im Context – kein SQL");
                var course2 = context.Courses.Find(4)!;
                DemoRunner.Output($"Dasselbe Objekt? {ReferenceEquals(course1, course2)}");

                DemoRunner.Part("Titel lokal ändern (nicht speichern) und mit Single nochmals abfragen:");
                course1.Title = "Lokal geändert";
                var course3 = context.Courses.Single(c => c.Id == 4);

                DemoRunner.Output($"Dasselbe Objekt? {ReferenceEquals(course1, course3)}");
                DemoRunner.Output($"Titel: {course3.Title}");
                DemoRunner.Note("Single führt SQL aus, gibt aber das Objekt aus dem Context zurück – mit dem lokalen Titel.");
            }
        }
    }
}

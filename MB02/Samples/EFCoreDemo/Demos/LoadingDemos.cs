namespace EFCoreDemo.Demos
{
    using Microsoft.EntityFrameworkCore;

    // Block 2: Verknüpfte Daten laden
    // Achtung bei Lazy Loading: mit Ctrl+F5 starten, nicht im Debugger. Der Debugger wertet beim
    // Anzeigen von Variablen die Navigationen aus und löst damit das Nachladen selbst aus.
    public class LoadingDemos
    {
        public void Run()
        {
            DemoRunner.StartBlock("Block 2: Verknüpfte Daten laden");

            DemoRunner.Step(
                "2.1 Ohne Laden: die Navigation ist null",
                "Was steht in course.Author, wenn nur der Kurs geladen wird?",
                WithoutLoading);
            DemoRunner.Step(
                "2.2 Eager Loading mit Include",
                "Wie viele SQL-Befehle braucht es für alle Kurse mit ihrem Autor?",
                EagerLoading);
            DemoRunner.Step(
                "2.3 Eager Loading einer Collection",
                "INNER JOIN oder LEFT JOIN – und warum?",
                EagerLoadingCollection);
            DemoRunner.Step(
                "2.4 Eager Loading über mehrere Stufen: ThenInclude",
                "Wie kommt man vom Kurs über CourseTags zu den Tags?",
                EagerLoadingThenInclude);
            DemoRunner.Step(
                "2.5 Explicit Loading",
                "Wie viele SQL-Befehle braucht Explicit Loading pro Variante?",
                ExplicitLoading);
            DemoRunner.Step(
                "2.6 Lazy Loading",
                "Wann wird die Abfrage für die Kurse ausgeführt?",
                LazyLoading);
            DemoRunner.Step(
                "2.7 Das N+1-Problem",
                "Wie viele SQL-Befehle für 9 Kurse mit ihrem Autor?",
                NPlusOne);
            DemoRunner.Step(
                "2.8 N+1 vermeiden mit Include",
                "Und jetzt mit Include?",
                NPlusOneSolved);
        }

        private void WithoutLoading()
        {
            using (var context = new CourseContext())
            {
                var course = context.Courses.Single(c => c.Id == 4);
                DemoRunner.Output($"Kurs: {course.Title}");

                DemoRunner.Note($"course.Author ist {(course.Author == null ? "null" : "geladen")}");
                DemoRunner.Output($"Autor: {course.Author.Name}");
            }
        }

        private void EagerLoading()
        {
            using (var context = new CourseContext())
            {
                var courses = context.Courses
                    .Include(c => c.Author)
                    .ToList();

                foreach (var course in courses)
                {
                    DemoRunner.Output($"{course.Title} – {course.Author.Name}");
                }

                DemoRunner.Part("Dasselbe mit Magic String: gleiches SQL, aber der Compiler prüft den Namen nicht");
                var courses2 = context.Courses
                    .Include("Author")
                    .ToList();
                DemoRunner.Output($"{courses2.Count} Kurse geladen");
            }
        }

        private void EagerLoadingCollection()
        {
            using (var context = new CourseContext())
            {
                var author = context.Authors
                    .Include(a => a.Courses)
                    .Single(a => a.Id == 2);

                DemoRunner.Output($"Autor: {author.Name}");
                foreach (var course in author.Courses)
                {
                    DemoRunner.Output($"   {course.Title}");
                }
            }
        }

        private void EagerLoadingThenInclude()
        {
            using (var context = new CourseContext())
            {
                // Course -> CourseTags -> Tag: ThenInclude geht von der vorherigen Navigation aus weiter
                var course = context.Courses
                    .Include(c => c.Author)
                    .Include(c => c.Category)
                    .Include(c => c.CourseTags)
                        .ThenInclude(ct => ct.Tag)
                    .Single(c => c.Id == 2);

                DemoRunner.Output($"{course.Title} – {course.Author.Name} – {course.Category.Name}");
                foreach (var courseTag in course.CourseTags)
                {
                    DemoRunner.Output($"   Tag: {courseTag.Tag.Name}");
                }
            }
        }

        private void ExplicitLoading()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Note("a) Collection explizit nachladen");
                var author = context.Authors.Single(a => a.Id == 2);
                context.Entry(author).Collection(a => a.Courses).Load();

                DemoRunner.Output($"Autor: {author.Name}");
                foreach (var course in author.Courses)
                {
                    DemoRunner.Output($"   {course.Title}");
                }

                DemoRunner.Part("b) Referenz explizit nachladen");
                var course7 = context.Courses.Single(c => c.Id == 7);
                context.Entry(course7).Reference(c => c.Author).Load();
                DemoRunner.Output($"{course7.Title} – {course7.Author.Name}");

                DemoRunner.Part("c) Variante der Folie: Kurse mit einer eigenen Abfrage laden – der Context hängt sie selbst an den Autor (Fixup)");
                var author4 = context.Authors.Single(a => a.Id == 4);
                context.Courses.Where(c => c.Author.Id == author4.Id).Load();

                DemoRunner.Output($"Autor: {author4.Name}");
                foreach (var course in author4.Courses)
                {
                    DemoRunner.Output($"   {course.Title}");
                }
            }
        }

        private void LazyLoading()
        {
            using (var context = new CourseContext(useLazyLoading: true))
            {
                var author = context.Authors.Single(a => a.Id == 2);
                DemoRunner.Output($"Autor: {author.Name}");
                DemoRunner.Output($"Typ: {author.GetType().Name} (abgeleitet von {author.GetType().BaseType!.Name})");

                DemoRunner.Part("Erster Zugriff auf author.Courses:");
                foreach (var course in author.Courses)
                {
                    DemoRunner.Output($"   {course.Title}");
                }

                DemoRunner.Part("Zweiter Zugriff: kein SQL mehr");
                DemoRunner.Output($"{author.Courses.Count} Kurse");
            }
        }

        private void NPlusOne()
        {
            using (var context = new CourseContext(useLazyLoading: true))
            {
                var courses = context.Courses.ToList();

                foreach (var course in courses)
                {
                    DemoRunner.Output($"{course.Title} – {course.Author.Name}");
                }
            }
        }

        private void NPlusOneSolved()
        {
            using (var context = new CourseContext(useLazyLoading: true))
            {
                var courses = context.Courses
                    .Include(c => c.Author)
                    .ToList();

                foreach (var course in courses)
                {
                    DemoRunner.Output($"{course.Title} – {course.Author.Name}");
                }
            }
        }
    }
}

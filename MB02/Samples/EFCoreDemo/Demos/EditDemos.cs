namespace EFCoreDemo.Demos
{
    using EFCoreDemo.Models;
    using Microsoft.EntityFrameworkCore;

    // Block 3: Daten ändern, erstellen, löschen
    // Die Schritte bauen aufeinander auf: Datenbank nur zu Beginn des Blocks zurücksetzen.
    public class EditDemos
    {
        public void Run()
        {
            DemoRunner.StartBlock("Block 3: Daten ändern, erstellen, löschen");

            DemoRunner.Step(
                "3.1 Hinzufügen",
                "Hinzugefügt wird nur der Kurs. Wird der neue Autor trotzdem gespeichert – und in welcher Reihenfolge?",
                Add);
            DemoRunner.Step(
                "3.2 Ändern",
                "Welche Spalten stehen im UPDATE?",
                Update);
            DemoRunner.Step(
                "3.3 Kurs löschen",
                "Wie viele DELETE stehen im Log – und was passiert mit dem CourseTag des Kurses?",
                DeleteCourse);
            DemoRunner.Step(
                "3.4 Autor löschen",
                "Autor 4 hat zwei Kurse. Was passiert, wenn man nur den Autor löscht?",
                DeleteAuthor);
            DemoRunner.Step(
                "3.5 Autor mit seinen Kursen löschen",
                "In welcher Reihenfolge wird gelöscht?",
                DeleteAuthorWithCourses);
            DemoRunner.Step(
                "3.6 Der ChangeTracker",
                "Welchen Status haben die vier Autoren vor und nach SaveChanges?",
                ChangeTracker);
            DemoRunner.Step(
                "3.7 Tracking und AsNoTracking",
                "Was speichert SaveChanges, wenn man ein Objekt aus einer AsNoTracking-Abfrage ändert?",
                NoTracking);
        }

        private void Add()
        {
            using (var context = new CourseContext())
            {
                var author = new Author();
                author.Name = "Thomas Kehl";
                author.City = "St. Gallen";

                var course = new Course();
                course.Title = "Entity Framework Core";
                course.Description = "Datenzugriff mit EF Core";
                course.Level = CourseLevel.Intermediate;
                course.FullPrice = 99m;
                course.Author = author;
                course.Category = context.Categories.Find(2)!;

                // Nur der Kurs wird hinzugefügt – der neue Autor kommt über die Navigation mit
                context.Courses.Add(course);

                DemoRunner.Note("ChangeTracker vor SaveChanges:");
                DemoRunner.PrintEntries(context);

                DemoRunner.Part("SaveChanges:");
                context.SaveChanges();

                DemoRunner.Note("ChangeTracker nach SaveChanges:");
                DemoRunner.PrintEntries(context);
                DemoRunner.Output($"Neue Ids aus der Datenbank: Autor {author.Id}, Kurs {course.Id}");
            }
        }

        private void Update()
        {
            using (var context = new CourseContext())
            {
                var course = context.Courses.Find(4)!;
                DemoRunner.Output($"Status nach Find: {context.Entry(course).State}");

                course.Title = "Javascript: The Good Parts";
                course.FullPrice = 129m;
                DemoRunner.Output($"Status nach der Änderung: {context.Entry(course).State}");

                var titleEntry = context.Entry(course).Property(c => c.Title);
                DemoRunner.Output($"Title: Original '{titleEntry.OriginalValue}', aktuell '{titleEntry.CurrentValue}'");
                DemoRunner.Output($"Description geändert? {context.Entry(course).Property(c => c.Description).IsModified}");

                DemoRunner.Part("Autor über die Navigation wechseln (setzt den Fremdschlüssel AuthorId):");
                course.Author = context.Authors.Find(1)!;

                DemoRunner.Part("SaveChanges: das UPDATE setzt nur die geänderten Spalten");
                context.SaveChanges();
            }
        }

        private void DeleteCourse()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Output($"CourseTags vorher: {context.CourseTags.Count()}");

                var course = context.Courses.Find(6)!;
                context.Courses.Remove(course);
                DemoRunner.Output($"Status nach Remove: {context.Entry(course).State}");

                DemoRunner.Part("SaveChanges:");
                context.SaveChanges();

                DemoRunner.Output($"CourseTags nachher: {context.CourseTags.Count()}");
                DemoRunner.Note("Im Log steht nur ein DELETE – den CourseTag hat die Datenbank gelöscht (ON DELETE CASCADE).");
            }
        }

        private void DeleteAuthor()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Output($"Kurse vorher: {context.Courses.Count()}");

                // Tom Owsiak hat die Kurse 8 und 9; die Kurse werden nicht geladen
                var author = context.Authors.Find(4)!;
                context.Authors.Remove(author);

                DemoRunner.Part("SaveChanges:");
                context.SaveChanges();

                DemoRunner.Output($"Kurse nachher: {context.Courses.Count()}");
            }
        }

        private void DeleteAuthorWithCourses()
        {
            using (var context = new CourseContext())
            {
                var author = context.Authors
                    .Include(a => a.Courses)
                    .Single(a => a.Id == 2);

                DemoRunner.Output($"{author.Name} hat {author.Courses.Count} Kurs(e)");

                context.Courses.RemoveRange(author.Courses);
                context.Authors.Remove(author);

                DemoRunner.Note("ChangeTracker vor SaveChanges:");
                DemoRunner.PrintEntries(context);

                DemoRunner.Part("SaveChanges:");
                context.SaveChanges();
            }
        }

        private void ChangeTracker()
        {
            using (var context = new CourseContext())
            {
                // Hinzufügen
                var newAuthor = new Author();
                newAuthor.Name = "Neuer Autor";
                context.Authors.Add(newAuthor);

                // Ändern
                var author = context.Authors.Find(3)!;
                author.Name = "Eric Wise (geändert)";

                // Löschen (John Smith hat keine Kurse)
                var another = context.Authors.Find(5)!;
                context.Authors.Remove(another);

                // Nur laden
                context.Authors.Find(1);

                DemoRunner.Part("ChangeTracker vor SaveChanges:");
                DemoRunner.PrintEntries(context);

                DemoRunner.Part("Geänderte Eigenschaften (z. B. für ein Audit-Log):");
                foreach (var entry in context.ChangeTracker.Entries())
                {
                    if (entry.State == EntityState.Modified)
                    {
                        foreach (var property in entry.Properties)
                        {
                            if (property.IsModified)
                            {
                                DemoRunner.Output($"{entry.Metadata.ClrType.Name}.{property.Metadata.Name}: '{property.OriginalValue}' -> '{property.CurrentValue}'");
                            }
                        }
                    }
                }

                DemoRunner.Part("SaveChanges:");
                context.SaveChanges();

                DemoRunner.Note("ChangeTracker nach SaveChanges:");
                DemoRunner.PrintEntries(context);
            }
        }

        private void NoTracking()
        {
            using (var context = new CourseContext())
            {
                DemoRunner.Note("Mit Tracking:");
                var tracked = context.Courses.ToList();
                DemoRunner.Output($"{tracked.Count} Kurse geladen, {context.ChangeTracker.Entries().Count()} Entities im ChangeTracker");

                context.ChangeTracker.Clear();

                DemoRunner.Part("Mit AsNoTracking:");
                var untracked = context.Courses.AsNoTracking().ToList();
                DemoRunner.Output($"{untracked.Count} Kurse geladen, {context.ChangeTracker.Entries().Count()} Entities im ChangeTracker");

                DemoRunner.Part("Titel eines dieser Kurse ändern und SaveChanges aufrufen:");
                untracked[0].Title = "Wird nie gespeichert";
                var changedRows = context.SaveChanges();
                DemoRunner.Output($"SaveChanges hat {changedRows} Zeilen geändert");
                DemoRunner.Note("AsNoTracking: schneller und sparsamer für reine Anzeigen – Änderungen merkt EF aber nicht.");
            }
        }
    }
}

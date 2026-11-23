namespace EFCoreDemo.Demos
{
    // Block 4: Repository- und Unit-of-Work-Pattern (Folien «Verwendung in einer Applikation»)
    public class UnitOfWorkDemos
    {
        public void Run()
        {
            DemoRunner.StartBlock("Block 4: Repository und Unit of Work");

            DemoRunner.Step(
                "4.1 Einen Kurs laden",
                "Welche EF-Methode steckt hinter Get?",
                GetCourse);
            DemoRunner.Step(
                "4.2 Kurse mit Autoren, seitenweise",
                "Wie viele SQL-Befehle? Wo steht das Include?",
                GetCoursesWithAuthors);
            DemoRunner.Step(
                "4.3 Autor mit seinen Kursen löschen",
                "Wann wird gespeichert?",
                RemoveAuthorWithCourses);
        }

        private void GetCourse()
        {
            using (var unitOfWork = new UnitOfWork(new CourseContext()))
            {
                var course = unitOfWork.Courses.Get(1);
                DemoRunner.Output(course == null ? "Kurs 1 nicht gefunden" : course.Title);
            }
        }

        private void GetCoursesWithAuthors()
        {
            using (var unitOfWork = new UnitOfWork(new CourseContext()))
            {
                var courses = unitOfWork.Courses.GetCoursesWithAuthors(1, 4);
                foreach (var course in courses)
                {
                    DemoRunner.Output($"{course.Title} – {course.Author.Name}");
                }
            }
        }

        private void RemoveAuthorWithCourses()
        {
            using (var unitOfWork = new UnitOfWork(new CourseContext()))
            {
                var author = unitOfWork.Authors.GetAuthorWithCourses(1);
                if (author == null)
                {
                    DemoRunner.Output("Autor 1 nicht gefunden");
                    return;
                }

                unitOfWork.Courses.RemoveRange(author.Courses);
                unitOfWork.Authors.Remove(author);

                // Erst hier wird gespeichert – alles in einer Transaktion
                DemoRunner.Part("unitOfWork.Complete():");
                unitOfWork.Complete();
            }
        }
    }
}

namespace EFCoreDemo
{
    using EFCoreDemo.Interfaces;
    using EFCoreDemo.Repositories;

    public class UnitOfWork : IUnitOfWork
    {
        private readonly CourseContext context;

        public UnitOfWork(CourseContext context)
        {
            this.context = context;
            Courses = new CourseRepository(context);
            Authors = new AuthorRepository(context);
        }

        public ICourseRepository Courses { get; private set; }

        public IAuthorRepository Authors { get; private set; }

        public int Complete()
        {
            return context.SaveChanges();
        }

        public void Dispose()
        {
            context.Dispose();
        }
    }
}

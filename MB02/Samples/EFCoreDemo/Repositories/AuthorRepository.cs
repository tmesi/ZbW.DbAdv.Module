namespace EFCoreDemo.Repositories
{
    using EFCoreDemo.Interfaces;
    using EFCoreDemo.Models;
    using Microsoft.EntityFrameworkCore;

    public class AuthorRepository : Repository<Author>, IAuthorRepository
    {
        public AuthorRepository(CourseContext context)
            : base(context)
        {
        }

        private CourseContext CourseContext
        {
            get
            {
                return (CourseContext)Context;
            }
        }

        public Author? GetAuthorWithCourses(int id)
        {
            return CourseContext.Authors
                .Include(a => a.Courses)
                .SingleOrDefault(a => a.Id == id);
        }
    }
}

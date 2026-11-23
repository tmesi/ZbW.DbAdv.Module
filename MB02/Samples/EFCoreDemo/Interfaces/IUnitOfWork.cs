namespace EFCoreDemo.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        ICourseRepository Courses { get; }

        IAuthorRepository Authors { get; }

        // Speichert alle Änderungen aller Repositories in einer Transaktion
        int Complete();
    }
}

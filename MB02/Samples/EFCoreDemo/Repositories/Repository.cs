namespace EFCoreDemo.Repositories
{
    using EFCoreDemo.Interfaces;
    using Microsoft.EntityFrameworkCore;
    using System.Linq.Expressions;

    public class Repository<TEntity> : IRepository<TEntity> where TEntity : class
    {
        protected readonly DbContext Context;

        private readonly DbSet<TEntity> entities;

        public Repository(DbContext context)
        {
            Context = context;

            // Das generische Repository kennt nur DbContext, nicht CourseContext.
            // Es gibt also keine Properties wie Courses oder Authors – Set<TEntity>() liefert das passende DbSet.
            entities = context.Set<TEntity>();
        }

        public TEntity? Get(int id)
        {
            return entities.Find(id);
        }

        public IEnumerable<TEntity> GetAll()
        {
            return entities.ToList();
        }

        public IEnumerable<TEntity> Find(Expression<Func<TEntity, bool>> predicate)
        {
            return entities.Where(predicate).ToList();
        }

        public TEntity? SingleOrDefault(Expression<Func<TEntity, bool>> predicate)
        {
            return entities.SingleOrDefault(predicate);
        }

        public void Add(TEntity entity)
        {
            entities.Add(entity);
        }

        public void AddRange(IEnumerable<TEntity> entitiesToAdd)
        {
            entities.AddRange(entitiesToAdd);
        }

        public void Remove(TEntity entity)
        {
            entities.Remove(entity);
        }

        public void RemoveRange(IEnumerable<TEntity> entitiesToRemove)
        {
            entities.RemoveRange(entitiesToRemove);
        }
    }
}

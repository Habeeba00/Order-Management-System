using Order_Management_System.Data;

namespace Order_Management_System.Repositories
{
    public class GenericRepository<T> : IRepository<T> where T : class
    {
        protected readonly OrderManagementDbContext _context;

        public GenericRepository(OrderManagementDbContext context)
        {
            _context = context;
        }

        public List<T> GetAll() => _context.Set<T>().ToList();

        public T GetByID(int id) => _context.Set<T>().Find(id)!;

        public void Add(T entity) => _context.Set<T>().Add(entity);

        public void Update(T entity) => _context.Set<T>().Update(entity);

        public void Delete(int id)
        {
            var entity = GetByID(id);
            if (entity != null)
            {
                _context.Set<T>().Remove(entity);
            }
        }

        public int Save() => _context.SaveChanges();
    }
}
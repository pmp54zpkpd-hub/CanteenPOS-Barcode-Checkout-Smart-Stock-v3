using System.Threading.Tasks;
using KantinOtomasyon.Domain.Interfaces;
using KantinOtomasyon.Infrastructure.Context;

namespace KantinOtomasyon.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> CompleteAsync()
        {
            // Tüm değişiklikleri tek seferde veritabanına kaydeder
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
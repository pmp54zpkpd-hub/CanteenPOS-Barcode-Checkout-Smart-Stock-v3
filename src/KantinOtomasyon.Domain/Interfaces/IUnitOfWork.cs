using System;
using System.Threading.Tasks;

namespace KantinOtomasyon.Domain.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        Task<int> CompleteAsync();
    }
}
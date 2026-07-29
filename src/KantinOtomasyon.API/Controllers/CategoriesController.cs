using KantinOtomasyon.Domain.Entities;
using KantinOtomasyon.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace KantinOtomasyon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly IRepository<Category> _categoryRepository;
        private readonly IUnitOfWork _unitOfWork;

        // Dependency Injection ile Repository ve UnitOfWork'ü çağırıyoruz
        public CategoriesController(IRepository<Category> categoryRepository, IUnitOfWork unitOfWork)
        {
            _categoryRepository = categoryRepository;
            _unitOfWork = unitOfWork;
        }

        // GET: api/categories (Tüm kategorileri getirir)
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var categories = await _categoryRepository.GetAllAsync();
            return Ok(categories);
        }

        // POST: api/categories (Yeni kategori ekler)
        [HttpPost]
        public async Task<IActionResult> Create(Category category)
        {
            await _categoryRepository.AddAsync(category);
            await _unitOfWork.CompleteAsync(); // Veritabanına kaydet
            
            return Ok(category);
        }
    }
}
using KantinOtomasyon.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using KantinOtomasyon.Domain.Interfaces;
using KantinOtomasyon.Domain.Services;
using KantinOtomasyon.Infrastructure.Repositories;
using KantinOtomasyon.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
}).AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Geliştirmede telefon (LAN IP) erişimine izin ver
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWeb", policy =>
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// SQLite yolunu ContentRoot'a sabitle (cwd farkinda bos DB acilmasin)
var dbPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "KantinDb.db"));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IStockDeductionService, StockDeductionService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowWeb");
// Telefondan HTTP ile erişim için HTTPS yönlendirmeyi kapatıyoruz
// app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.Categories.Any())
    {
        db.Categories.Add(new KantinOtomasyon.Domain.Entities.Category
        {
            Name = "Genel",
            CreatedAt = DateTime.UtcNow
        });
        db.SaveChanges();
    }

    // Eski otomatik hızlı butonları kapat
    var quickOnes = db.Products.Where(p => p.IsQuickSale).ToList();
    if (quickOnes.Count > 0)
    {
        foreach (var p in quickOnes)
            p.IsQuickSale = false;
        db.SaveChanges();
    }
}

app.Run();

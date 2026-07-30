using KantinOtomasyon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KantinOtomasyon.Infrastructure.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<StockBatch> StockBatches { get; set; }
        public DbSet<RoundingRule> RoundingRules { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleItem> SaleItems { get; set; }
        public DbSet<SaleItemBatch> SaleItemBatches { get; set; }
        public DbSet<PriceLog> PriceLogs { get; set; }
        public DbSet<ProductRecipe> ProductRecipes { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<CashDay> CashDays { get; set; }
        public DbSet<AppSettings> AppSettings { get; set; }
        public DbSet<PricePool> PricePools { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.PricePool)
                .WithMany()
                .HasForeignKey(p => p.PricePoolId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<StockBatch>()
                .HasOne(b => b.PricePool)
                .WithMany()
                .HasForeignKey(b => b.PricePoolId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AppSettings>().HasData(
                new AppSettings
                {
                    Id = 1,
                    DefaultMarkup = 1.5m,
                    OpeningCash = 0m,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            modelBuilder.Entity<ProductRecipe>()
                .HasOne(pr => pr.ParentProduct)
                .WithMany(p => p.Recipes)
                .HasForeignKey(pr => pr.ParentProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProductRecipe>()
                .HasOne(pr => pr.IngredientProduct)
                .WithMany()
                .HasForeignKey(pr => pr.IngredientProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Product>()
                .Property(p => p.IsStockTracking)
                .HasDefaultValue(true);

            // Satış maliyeti partisi silinince kaybolmasın
            modelBuilder.Entity<SaleItemBatch>()
                .HasOne(sib => sib.StockBatch)
                .WithMany()
                .HasForeignKey(sib => sib.StockBatchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PriceLog>()
                .HasOne(p => p.Product)
                .WithMany()
                .HasForeignKey(p => p.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CashDay>()
                .HasIndex(c => c.Date)
                .IsUnique();

            modelBuilder.Entity<Expense>()
                .HasIndex(e => e.Date);

            modelBuilder.Entity<RoundingRule>().HasData(
                new RoundingRule
                {
                    Id = 1,
                    MinAmount = 0m,
                    MaxAmount = 50m,
                    Step = 5m,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new RoundingRule
                {
                    Id = 2,
                    MinAmount = 50m,
                    MaxAmount = 500m,
                    Step = 10m,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        }
    }
}

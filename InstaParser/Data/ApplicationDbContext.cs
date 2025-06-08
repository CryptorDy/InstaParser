using InstaParser.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace InstaParser.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<InstagramUserEntity> InstagramUsers { get; set; }
        public DbSet<InstagramPostEntity> InstagramPosts { get; set; }
        public DbSet<RelatedProfileEntity> RelatedProfiles { get; set; }
        public DbSet<ExternalUrlEntity> ExternalUrls { get; set; }
        public DbSet<AccountAnalysisEntity> AccountAnalyses { get; set; }
        public DbSet<ApifyTokenEntity> ApifyTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<InstagramUserEntity>()
                .HasMany(u => u.Posts)
                .WithOne(p => p.InstagramUser)
                .HasForeignKey(p => p.InstagramUserId);

            modelBuilder.Entity<InstagramUserEntity>()
                .HasMany(u => u.RelatedProfiles)
                .WithOne(r => r.InstagramUser)
                .HasForeignKey(r => r.InstagramUserId);
                
            modelBuilder.Entity<InstagramUserEntity>()
                .HasMany(u => u.ExternalUrls)
                .WithOne(e => e.InstagramUser)
                .HasForeignKey(e => e.InstagramUserId);

            modelBuilder.Entity<InstagramUserEntity>()
                .HasOne(u => u.AccountAnalysis)
                .WithOne(a => a.InstagramUser)
                .HasForeignKey<AccountAnalysisEntity>(a => a.InstagramUserId);
        }
    }
} 
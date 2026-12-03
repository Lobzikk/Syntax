using Microsoft.EntityFrameworkCore;
using Server.Data.Entities;

namespace Server.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions options) : base(options) { }
        public DbSet<TagEntity> Tags => Set<TagEntity>();
        public DbSet<FileEntity> Files => Set<FileEntity>();
        public DbSet<FileLinkEntity> FileLinks => Set<FileLinkEntity>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TagEntity>(e =>
            {
                e.HasIndex(t => t.Name).IsUnique();
            });

            modelBuilder.Entity<FileEntity>(e =>
            {
                // same name can't exist twice in the same directory
                e.HasIndex(f => new { f.Path, f.Name }).IsUnique();

                // files <-> tags, many-to-many (EF creates the join table)
                e.HasMany(f => f.Tags).WithMany();
            });

            modelBuilder.Entity<FileLinkEntity>(e =>
            {
                e.HasKey(l => new { l.FileAId, l.FileBId });

                // guarantees each pair is stored once, and no file links to itself
                e.ToTable(t => t.HasCheckConstraint("CK_FileLinks_Ordered", "\"FileAId\" < \"FileBId\""));

                e.HasOne(l => l.FileA)
                    .WithMany(f => f.LinksAsA)
                    .HasForeignKey(l => l.FileAId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(l => l.FileB)
                    .WithMany(f => f.LinksAsB)
                    .HasForeignKey(l => l.FileBId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}

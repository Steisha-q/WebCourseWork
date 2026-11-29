using BookSwap.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookSwap.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Book> Books { get; set; }
        public DbSet<SwapRequest> SwapRequests { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Follow> Follows { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Book>()
                .HasOne(b => b.Owner)
                .WithMany()
                .HasForeignKey(b => b.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SwapRequest>(entity =>
            {
                entity.HasOne(s => s.Sender)
                    .WithMany()
                    .HasForeignKey(s => s.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.Receiver)
                    .WithMany()
                    .HasForeignKey(s => s.ReceiverId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.RequestedBook)
                    .WithMany()
                    .HasForeignKey(s => s.RequestedBookId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.OfferedBook)
                    .WithMany()
                    .HasForeignKey(s => s.OfferedBookId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<UserProfile>(entity =>
            {
                entity.HasIndex(p => p.UserId).IsUnique();

                entity.HasOne(p => p.User)
                    .WithOne()
                    .HasForeignKey<UserProfile>(p => p.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<Favorite>(entity =>
            {
                entity.HasIndex(f => new { f.UserId, f.BookId }).IsUnique();

                entity.HasOne(f => f.User)
                    .WithMany()
                    .HasForeignKey(f => f.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(f => f.Book)
                    .WithMany()
                    .HasForeignKey(f => f.BookId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<Review>(entity =>
            {
                entity.HasIndex(r => new { r.SwapRequestId, r.ReviewerId }).IsUnique();

                entity.HasOne(r => r.SwapRequest)
                    .WithMany()
                    .HasForeignKey(r => r.SwapRequestId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(r => r.Reviewer)
                    .WithMany()
                    .HasForeignKey(r => r.ReviewerId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(r => r.TargetUser)
                    .WithMany()
                    .HasForeignKey(r => r.TargetUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<Follow>(entity =>
            {
                entity.HasIndex(f => new { f.FollowerId, f.FollowingId }).IsUnique();

                entity.HasOne(f => f.Follower)
                    .WithMany()
                    .HasForeignKey(f => f.FollowerId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(f => f.Following)
                    .WithMany()
                    .HasForeignKey(f => f.FollowingId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<Notification>(entity =>
            {
                entity.HasIndex(n => new { n.UserId, n.IsRead });

                entity.HasOne(n => n.User)
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<ChatMessage>(entity =>
            {
                entity.HasIndex(m => new { m.SenderId, m.ReceiverId });
                entity.HasIndex(m => new { m.ReceiverId, m.IsRead });

                entity.HasOne(m => m.Sender)
                    .WithMany()
                    .HasForeignKey(m => m.SenderId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.Receiver)
                    .WithMany()
                    .HasForeignKey(m => m.ReceiverId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}

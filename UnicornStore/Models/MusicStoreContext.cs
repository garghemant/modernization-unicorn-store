using Microsoft.AspNetCore.Identity;

namespace UnicornStore.Models
{
    public class ApplicationUser : IdentityUser { }

    // NOTE: The EntityFrameworkCore packages may need to be restored or version-aligned.
    // Microsoft.AspNetCore.Identity.EntityFrameworkCore (8.0.20) requires Microsoft.EntityFrameworkCore (8.x)
    // but the project references version 9.x which may cause compatibility issues.
    // Temporarily commenting out IdentityDbContext inheritance until packages are properly restored.
    public class UnicornStoreContext // : IdentityDbContext<ApplicationUser>
    {
        /*
        public UnicornStoreContext(DbContextOptions<UnicornStoreContext> options)
            : base(options)
        {
            // TODO: #639
            //ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        }

        public DbSet<Blessing> Blessings { get; set; }
        public DbSet<Unicorn> Unicorns { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Genre> Genres { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        */
    }
}

using Microsoft.EntityFrameworkCore;
using HotelApp.Domain;

namespace HotelApp.Data
{
    public class HotelContext : DbContext
    {
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<Guest> Guests => Set<Guest>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Payment> Payments => Set<Payment>();

        protected override void OnConfiguring(DbContextOptionsBuilder options)
            => options.UseSqlite("Data Source=hotel.db");

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Room>().HasIndex(r => r.Number).IsUnique();

            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Room).WithMany(r => r.Bookings).HasForeignKey(b => b.RoomId);
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Guest).WithMany(g => g.Bookings).HasForeignKey(b => b.GuestId);
            modelBuilder.Entity<Booking>()
                .HasOne(b => b.Employee).WithMany(e => e.Bookings).HasForeignKey(b => b.EmployeeId);

            modelBuilder.Entity<Booking>()
                .HasIndex(b => new { b.RoomId, b.CheckIn, b.CheckOut });
        }
    }
}

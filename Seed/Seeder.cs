using System.Linq;
using HotelApp.Data;
using HotelApp.Domain;

namespace HotelApp.Seed
{
    public static class Seeder
    {
        public static void SeedIfEmpty(HotelContext db)
        {
            // Habitaciones
            if (!db.Rooms.Any())
            {
                for (int i = 1; i <= 18; i++)
                    db.Rooms.Add(new Room { Number = i.ToString("00"), Type = "Estándar" });
                db.Rooms.Add(new Room { Number = "C1", Type = "Cabaña" });
            }

            // Empleados fijos
            var wanted = new[] { "Brenda", "Gerardo", "Kaled", "Sergio", "Otro" };
            foreach (var name in wanted)
            {
                if (!db.Employees.Any(e => e.Name == name))
                    db.Employees.Add(new Employee { Name = name, IsActive = true });
            }

            db.SaveChanges();
        }
    }
}

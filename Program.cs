using System;
using System.Windows.Forms;

namespace HotelApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            using (var db = new Data.HotelContext())
            {
                db.Database.EnsureCreated();
                Seed.Seeder.SeedIfEmpty(db);
            }

            Application.Run(new UI.MainForm());
        }
    }
}

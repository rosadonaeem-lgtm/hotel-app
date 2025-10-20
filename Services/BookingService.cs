using System;
using System.Linq;
using HotelApp.Data;
using HotelApp.Domain;

namespace HotelApp.Services
{
    public static class BookingService
    {
        public static bool IsRoomAvailable(HotelContext db, int roomId, DateTime from, DateTime to, int? ignoreBookingId = null)
        {
            return !db.Bookings.Any(b =>
                b.RoomId == roomId &&
                b.Status != BookingStatus.Cancelled &&
                (ignoreBookingId == null || b.BookingId != ignoreBookingId) &&
                from < b.CheckOut && to > b.CheckIn
            );
        }

        public static Booking CreateBooking(
            HotelContext db,
            int roomId, int guestId, int employeeId,
            DateTime checkIn, DateTime checkOut,
            decimal total, string? notes = null)
        {
            if (checkOut <= checkIn)
                throw new InvalidOperationException("La fecha de salida debe ser mayor que la de entrada.");

            if (!IsRoomAvailable(db, roomId, checkIn, checkOut))
                throw new InvalidOperationException("La habitación no está disponible en ese rango de fechas.");

            var booking = new Booking
            {
                RoomId = roomId,
                GuestId = guestId,
                EmployeeId = employeeId,
                CheckIn = checkIn,
                CheckOut = checkOut,
                Total = total,
                Notes = notes,
                Status = BookingStatus.Reserved,
                PaymentStatus = PaymentStatus.Pending
            };

            db.Bookings.Add(booking);
            db.SaveChanges();
            return booking;
        }

        public static void AddPayment(HotelContext db, int bookingId, decimal amount, PaymentMethod method, string? notes = null)
        {
            if (amount <= 0) throw new InvalidOperationException("El monto debe ser mayor que cero.");
            var booking = db.Bookings.Find(bookingId) ?? throw new Exception("Reserva no encontrada");

            db.Payments.Add(new Payment { BookingId = bookingId, Amount = amount, Method = method, Notes = notes });
            db.SaveChanges();

            // SQLite: sumar en memoria
            var paid = db.Payments
                .Where(p => p.BookingId == bookingId)
                .AsEnumerable()
                .Sum(p => p.Amount);

            booking.PaymentStatus = paid >= booking.Total ? PaymentStatus.Paid :
                                    paid > 0 ? PaymentStatus.Partial : PaymentStatus.Pending;
            db.SaveChanges();
        }

        // ➕ Total pagado de una reserva
        public static decimal GetPaidAmount(HotelContext db, int bookingId)
        {
            return db.Payments
                .Where(p => p.BookingId == bookingId)
                .AsEnumerable() // evitar SUM decimal en SQLite
                .Sum(p => p.Amount);
        }

        // ➕ Eliminar definitivamente reservas antiguas (>= 7 días) con estado CheckedOut o Cancelled
        public static int DeleteOldRecords(HotelContext db, int daysOld = 30)
        {
            var limit = DateTime.UtcNow.AddDays(-daysOld);
            var oldBookings = db.Bookings
                .Where(b => (b.Status == BookingStatus.CheckedOut || b.Status == BookingStatus.Cancelled)
                            && b.CheckOut < limit)
                .ToList();


            // eliminar pagos primero (FK)
            var oldIds = oldBookings.Select(b => b.BookingId).ToList();
            var oldPays = db.Payments.Where(p => oldIds.Contains(p.BookingId)).ToList();
            db.Payments.RemoveRange(oldPays);
            db.Bookings.RemoveRange(oldBookings);

            db.SaveChanges();
            return oldBookings.Count;


        }
        
        // Borra TODAS las reservas con los estados indicados (sin filtrar por fecha)
        public static int DeleteByStatusAll(HotelContext db, params BookingStatus[] statuses)
        {
            if (statuses == null || statuses.Length == 0) return 0;

            var q = db.Bookings.Where(b => statuses.Contains(b.Status)).ToList();
            if (q.Count == 0) return 0;

            var ids = q.Select(b => b.BookingId).ToList();
            var pays = db.Payments.Where(p => ids.Contains(p.BookingId)).ToList();

            db.Payments.RemoveRange(pays);
            db.Bookings.RemoveRange(q);
            db.SaveChanges();

            return q.Count;
        }

    }
}

using System;
using System.Collections.Generic;

namespace HotelApp.Domain
{
    public enum BookingStatus { Reserved, CheckedIn, CheckedOut, Cancelled }
    public enum PaymentStatus { Pending, Paid, Partial }
    public enum PaymentMethod { Cash, Card, Transfer }

    public class Room
    {
        public int RoomId { get; set; }
        public string Number { get; set; } = "";
        public string? Type { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }

    public class Guest
    {
        public int GuestId { get; set; }
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }

    public class Employee
    {
        public int EmployeeId { get; set; }
        public string Name { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }

    public class Booking
    {
        public int BookingId { get; set; }
        public int RoomId { get; set; }
        public int GuestId { get; set; }
        public int EmployeeId { get; set; }

        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Reserved;
        public decimal Total { get; set; }
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Room Room { get; set; } = null!;
        public Guest Guest { get; set; } = null!;
        public Employee Employee { get; set; } = null!;
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public class Payment
    {
        public int PaymentId { get; set; }
        public int BookingId { get; set; }
        public PaymentMethod Method { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaidAt { get; set; } = DateTime.Now;
        public string? Notes { get; set; }

        public Booking Booking { get; set; } = null!;
    }
}

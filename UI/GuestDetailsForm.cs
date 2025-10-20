using System;
using System.Linq;
using System.Windows.Forms;
using HotelApp.Data;
using HotelApp.Domain;

namespace HotelApp.UI
{
    public class GuestDetailsForm : Form
    {
        private readonly int _bookingId;

        // Inicializamos con null! para evitar advertencias de no-nulos
        private Label lblGuest = null!;
        private Button btnChangeRoom = null!;
        private Label lblRoom = null!;
        private Label lblDates = null!;
        private Label lblEmployee = null!;
        private Label lblTotal = null!;
        private Label lblPaid = null!;
        private Label lblBalance = null!;
        private Label lblNotes = null!;
        private DataGridView gridPayments = null!;

        public GuestDetailsForm(int bookingId)
        {
            _bookingId = bookingId;
            Text = $"Detalles de la reserva #{bookingId}";
            Width = 700;
            Height = 520;
            StartPosition = FormStartPosition.CenterParent;

            BuildUI();
            LoadData();
        }

        private void BuildUI()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 180, Padding = new Padding(10) };
            var center = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            Controls.Add(center);
            Controls.Add(top);

            lblGuest = new Label { AutoSize = true, Top = 10, Left = 10 };
            lblRoom = new Label { AutoSize = true, Top = 35, Left = 10 };
            lblDates = new Label { AutoSize = true, Top = 60, Left = 10 };
            lblEmployee = new Label { AutoSize = true, Top = 85, Left = 10 };
            lblTotal = new Label { AutoSize = true, Top = 110, Left = 10 };
            lblPaid = new Label { AutoSize = true, Top = 135, Left = 10 };
            lblBalance = new Label { AutoSize = true, Top = 160, Left = 10 };
            lblNotes = new Label { AutoSize = true, Top = 10, Left = 380, Width = 280 };

            btnChangeRoom = new Button { Text = "Cambiar habitación", Left = 380, Top = 140, Width = 160, Height = 26 };
            btnChangeRoom.Click += (_, __) => ChangeRoom();

            top.Controls.AddRange(new Control[] { lblGuest, lblRoom, lblDates, lblEmployee, lblTotal, lblPaid, lblBalance, lblNotes });
            top.Controls.Add(btnChangeRoom);

            gridPayments = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            gridPayments.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "PaidAt", Width = 150 });
            gridPayments.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Método", DataPropertyName = "Method", Width = 120 });
            gridPayments.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Monto", DataPropertyName = "Amount", Width = 100 });
            gridPayments.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notas", DataPropertyName = "Notes", Width = 250 });

            center.Controls.Add(gridPayments);
        }

        private void LoadData()
        {
            using var db = new HotelApp.Data.HotelContext();

            var b = db.Bookings.FirstOrDefault(x => x.BookingId == _bookingId);
            if (b == null)
            {
                MessageBox.Show("Reserva no encontrada.");
                Close();
                return;
            }

            // Cargar referencias
            db.Entry(b).Reference(x => x.Room).Load();
            db.Entry(b).Reference(x => x.Guest).Load();
            db.Entry(b).Reference(x => x.Employee).Load();

            var pays = db.Payments
                .Where(p => p.BookingId == _bookingId)
                .OrderByDescending(p => p.PaidAt)
                .Select(p => new { p.PaidAt, p.Method, p.Amount, p.Notes })
                .ToList();

            var paid = Services.BookingService.GetPaidAmount(db, _bookingId);
            var balance = b.Total - paid;

            // Poner textos
            lblGuest.Text = $"Huésped: {b.Guest.FullName}";
            lblRoom.Text = $"Habitación: {b.Room.Number}";
            lblDates.Text = $"Estancia: {b.CheckIn:yyyy-MM-dd HH:mm}  →  {b.CheckOut:yyyy-MM-dd HH:mm}";
            lblEmployee.Text = $"Empleado: {b.Employee.Name}";
            lblTotal.Text = $"Total: ${b.Total:N2}";
            lblPaid.Text = $"Pagado: ${paid:N2}";
            lblBalance.Text = $"Saldo: ${balance:N2}";
            lblNotes.Text = $"Notas: {(b.Notes ?? "(sin notas)")}";
            gridPayments.DataSource = pays;
        }
        private void ChangeRoom()
        {
            using var db = new HotelApp.Data.HotelContext();

            var booking = db.Bookings.FirstOrDefault(x => x.BookingId == _bookingId);
            if (booking == null) { MessageBox.Show("Reserva no encontrada."); return; }

            // Cargar referencias por si las necesitas
            db.Entry(booking).Reference(x => x.Room).Load();
            db.Entry(booking).Reference(x => x.Guest).Load();

            using var picker = new RoomSelectorForm(booking.CheckIn, booking.CheckOut, booking.RoomId);
            if (picker.ShowDialog(this) != DialogResult.OK) return;

            // Validación final (por si cambió algo entre que abriste el selector y ahora)
            var newRoomId = picker.SelectedRoomId;
            var overlap = db.Bookings.Any(b =>
                b.RoomId == newRoomId &&
                b.BookingId != booking.BookingId &&
                b.Status != BookingStatus.Cancelled &&
                booking.CheckIn < b.CheckOut &&
                booking.CheckOut > b.CheckIn);

            if (overlap)
            {
                MessageBox.Show("La nueva habitación ya está ocupada en ese rango.");
                return;
            }

            booking.RoomId = newRoomId;
            db.SaveChanges();

            MessageBox.Show("Habitación cambiada correctamente.");
            LoadData(); // refresca la pantalla de detalles
        }

    }
}

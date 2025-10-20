using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HotelApp.Data;
using HotelApp.Domain;
using Microsoft.EntityFrameworkCore;


namespace HotelApp.UI
{
    public class MainForm : Form
    {
        private DataGridView grid;
        private Button btnNewBooking, btnCalendar, btnCheckIn, btnCheckOut, btnCancel, btnRefresh;
        private TextBox txtSearch;
        private CheckBox chkLast7;
        private Button btnCleanOld;

        private ComboBox cmbPayMethod;
        private TextBox txtPayAmount, txtPayNotes;
        private Button btnAddPayment, btnViewDetails;

        private Button btnCleanCancelled = null!;
        private Button btnCleanCheckedOut = null!;
        private Button btnCleanAllDone = null!;

        public MainForm()
        {
            Text = "HPM - Control de Reservas";
            Width = 1200;
            Height = 740;
            StartPosition = FormStartPosition.CenterScreen;
            BuildUI();
            LoadBookings();
        }

        private void BuildUI()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(10) };
            var mid = new Panel { Dock = DockStyle.Top, Height = 65, Padding = new Padding(10) };
            var search = new Panel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(10) };
            var center = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            Controls.Add(center);
            Controls.Add(mid);
            Controls.Add(search);
            Controls.Add(top);

            btnNewBooking = new Button { Text = "Nueva Reserva", Width = 130, Location = new Point(10, 10) };
            btnCalendar = new Button { Text = "Calendario", Width = 110, Location = new Point(150, 10) };
            btnRefresh = new Button { Text = "Actualizar", Width = 100, Location = new Point(270, 10) };
            btnCheckIn = new Button { Text = "Check-in", Width = 90, Location = new Point(380, 10) };
            btnCheckOut = new Button { Text = "Check-out", Width = 90, Location = new Point(480, 10) };
            btnCancel = new Button { Text = "Cancelar", Width = 90, Location = new Point(580, 10) };
            btnViewDetails = new Button { Text = "Ver Detalles", Width = 120, Location = new Point(680, 10) };
            btnCleanAllDone = new Button { Text = "Borrar TODO: Canceladas + Check-out", Width = 270, Location = new Point(1060, 8) };
            btnCleanAllDone.Click += (_, __) => CleanAllDone();

            search.Controls.AddRange(new Control[] { btnCleanAllDone });

            btnNewBooking.Click += (_, __) => { using var f = new NewBookingForm(); if (f.ShowDialog() == DialogResult.OK) LoadBookings(); };
            btnCalendar.Click += (_, __) => { using var f = new CalendarForm(); f.ShowDialog(); };
            btnRefresh.Click += (_, __) => LoadBookings();
            btnCheckIn.Click += (_, __) => ChangeStatus(BookingStatus.CheckedIn);
            btnCheckOut.Click += (_, __) => ChangeStatus(BookingStatus.CheckedOut);
            btnCancel.Click += (_, __) => ChangeStatus(BookingStatus.Cancelled);
            btnViewDetails.Click += (_, __) => ViewSelectedDetails();

            top.Controls.AddRange(new Control[] { btnNewBooking, btnCalendar, btnRefresh, btnCheckIn, btnCheckOut, btnCancel, btnViewDetails });

            // --- Buscador + filtro 7 días + limpiar antiguos
            txtSearch = new TextBox { PlaceholderText = "Buscar por huésped...", Width = 280, Location = new Point(10, 10) };
            var btnSearch = new Button { Text = "Buscar", Width = 80, Location = new Point(300, 8) };
            btnSearch.Click += (_, __) => LoadBookings();
            chkLast7 = new CheckBox { Text = "Mostrar solo último mes", AutoSize = true, Location = new Point(390, 12) };
            chkLast7.CheckedChanged += (_, __) => LoadBookings();
            btnCleanOld = new Button { Text = "Eliminar antiguos (1+ mes)", Width = 190, Location = new Point(620, 8) };
            btnCleanOld.Click += (_, __) => CleanOld();
            search.Controls.AddRange(new Control[] { txtSearch, btnSearch, chkLast7, btnCleanOld });

            // --- Pagos rápidos
            var grpPay = new GroupBox { Text = "Pago rápido a reserva seleccionada", Dock = DockStyle.Fill };
            cmbPayMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Location = new Point(10, 22) };
            cmbPayMethod.Items.AddRange(Enum.GetNames(typeof(PaymentMethod)));
            cmbPayMethod.SelectedIndex = 0;
            txtPayAmount = new TextBox { Width = 100, Location = new Point(140, 22), PlaceholderText = "Monto" };
            txtPayNotes = new TextBox { Width = 600, Location = new Point(250, 22), PlaceholderText = "Notas" };
            btnAddPayment = new Button { Text = "Agregar pago", Width = 120, Location = new Point(860, 20) };
            btnAddPayment.Click += (_, __) => AddPayment();
            grpPay.Controls.AddRange(new Control[] { cmbPayMethod, txtPayAmount, txtPayNotes, btnAddPayment });
            mid.Controls.Add(grpPay);

            // --- Grid
            grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoGenerateColumns = false };
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "BookingId", Width = 50, Name = "colId" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Hab", DataPropertyName = "RoomNumber", Width = 60 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Huésped", DataPropertyName = "GuestName", Width = 180 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Empleado", DataPropertyName = "EmployeeName", Width = 140 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Entrada", DataPropertyName = "CheckIn", Width = 130 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Salida", DataPropertyName = "CheckOut", Width = 130 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Status", Width = 90 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pago", DataPropertyName = "PaymentStatus", Width = 90 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total", DataPropertyName = "Total", Width = 80 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pagado", DataPropertyName = "Paid", Width = 80 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Saldo", DataPropertyName = "Balance", Width = 80 });

            center.Controls.Add(grid);
        }

        private void LoadBookings()
        {
            using var db = new HotelApp.Data.HotelContext();

            var q = db.Bookings.AsQueryable();

            // filtro por nombre (contiene)
            var term = (txtSearch.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(term))
            {
                var termLower = term.ToLower();
                q = q.Where(b => EF.Functions.Like(
                        b.Guest.FullName.ToLower(), $"%{termLower}%"));
            }


            // solo últimos 7 días por CheckOut o CheckIn
            if (chkLast7.Checked)
            {
                var from = DateTime.Today.AddMonths(-1);
                q = q.Where(b => b.CheckOut >= from || b.CheckIn >= from);
            }

            // Traigo a memoria para calcular pagos en SQLite
            var list = q
                .Select(b => new
                {
                    b.BookingId,
                    RoomNumber = b.Room.Number,
                    GuestName = b.Guest.FullName,
                    EmployeeName = b.Employee.Name,
                    b.CheckIn,
                    b.CheckOut,
                    b.Status,
                    b.PaymentStatus,
                    b.Total
                })
                .OrderByDescending(x => x.BookingId)
                .ToList();

            // Calcular Paid/Balance en memoria
            var data = list.Select(x =>
            {
                var paid = Services.BookingService.GetPaidAmount(db, x.BookingId);
                var balance = x.Total - paid;
                return new
                {
                    x.BookingId,
                    x.RoomNumber,
                    x.GuestName,
                    x.EmployeeName,
                    x.CheckIn,
                    x.CheckOut,
                    x.Status,
                    x.PaymentStatus,
                    x.Total,
                    Paid = paid,
                    Balance = balance
                };
            }).ToList();

            grid.DataSource = data;
        }

        private int? SelectedBookingId()
        {
            if (grid.SelectedRows.Count == 0) return null;
            var row = grid.SelectedRows[0];
            return Convert.ToInt32(row.Cells["colId"].Value);
        }

        private void ChangeStatus(BookingStatus newStatus)
        {
            var id = SelectedBookingId();
            if (id == null) { MessageBox.Show("Selecciona una reserva."); return; }

            try
            {
                using var db = new HotelApp.Data.HotelContext();
                var booking = db.Bookings.Find(id.Value);
                if (booking == null) { MessageBox.Show("Reserva no encontrada."); return; }
                booking.Status = newStatus;
                db.SaveChanges();
                LoadBookings();
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void AddPayment()
        {
            var id = SelectedBookingId();
            if (id == null) { MessageBox.Show("Selecciona una reserva."); return; }
            if (!decimal.TryParse(txtPayAmount.Text, out var amount) || amount <= 0) { MessageBox.Show("Monto inválido."); return; }
            var methodName = cmbPayMethod.SelectedItem?.ToString() ?? "Cash";
            if (!Enum.TryParse<PaymentMethod>(methodName, out var method)) method = PaymentMethod.Cash;

            try
            {
                using var db = new HotelApp.Data.HotelContext();
                Services.BookingService.AddPayment(db, id.Value, amount, method, txtPayNotes.Text?.Trim());
                LoadBookings();
                MessageBox.Show("Pago agregado.");
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
        }

        private void ViewSelectedDetails()
        {
            var id = SelectedBookingId();
            if (id == null) { MessageBox.Show("Selecciona una reserva."); return; }
            using var f = new GuestDetailsForm(id.Value);
            f.ShowDialog();
        }

        private void CleanOld()
        {
            var confirm = MessageBox.Show(
                "Esto eliminará definitivamente reservas con estado Check-out o Cancelada con más de 1 mes.\n¿Continuar?",
                "Eliminar antiguos", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            using var db = new HotelApp.Data.HotelContext();
            var count = Services.BookingService.DeleteOldRecords(db, 30);
            MessageBox.Show($"Registros eliminados: {count}");
            LoadBookings();
        }

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            SuspendLayout();
            // 
            // MainForm
            // 
            ClientSize = new Size(284, 261);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "MainForm";
            ResumeLayout(false);

        }

        private void CleanAllDone()
        {
            var confirm = MessageBox.Show(
                "Esto eliminará DEFINITIVAMENTE TODAS las reservas con estado CHECK-OUT o CANCELADA, sin importar su antigüedad.\n¿Continuar?",
                "Borrar TODO (Check-out + Canceladas)", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            using var db = new HotelApp.Data.HotelContext();
            var count = Services.BookingService.DeleteByStatusAll(db, BookingStatus.CheckedOut, BookingStatus.Cancelled);
            MessageBox.Show($"Registros eliminados: {count}");
            LoadBookings();
        }
    }
}
// Encabezado de la clase MainForm
public class MainForm : Form
{
    private DataGridView grid = null!;
    private Button btnNewBooking = null!, btnCalendar = null!, btnCheckIn = null!, btnCheckOut = null!, btnCancel = null!, btnRefresh = null!;
    private TextBox txtSearch = null!;
    private CheckBox chkLast7 = null!;
    private Button btnCleanOld = null!;
    private ComboBox cmbPayMethod = null!;
    private TextBox txtPayAmount = null!, txtPayNotes = null!;
    private Button btnAddPayment = null!, btnViewDetails = null!;
}

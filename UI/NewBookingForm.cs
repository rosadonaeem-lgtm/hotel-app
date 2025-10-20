using System;
using System.Linq;
using System.Windows.Forms;
using HotelApp.Data;
using HotelApp.Domain;

namespace HotelApp.UI
{
    public class NewBookingForm : Form
    {
        private ComboBox cmbRoom, cmbEmployee, cmbPayMethod;
        private DateTimePicker dtIn, dtOut;
        private TextBox txtGuest, txtPhone, txtEmail, txtTotal, txtNotes, txtInitialAmount;
        private Button btnSave, btnCancel;

        public NewBookingForm()
        {
            Text = "Nueva reserva";
            Width = 600;
            Height = 430;
            StartPosition = FormStartPosition.CenterParent;
            BuildUI();
            LoadData();
        }

        private void BuildUI()
        {
            var y = 15;
            Controls.Add(new Label { Text = "Habitación:", Left = 20, Top = y + 4, AutoSize = true });
            cmbRoom = new ComboBox { Left = 120, Top = y, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };

            Controls.Add(new Label { Text = "Entrada:", Left = 270, Top = y + 4, AutoSize = true });
            dtIn = new DateTimePicker { Left = 330, Top = y, Width = 220, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm" };
            y += 35;
            dtIn.Value = DateTime.Today.AddHours(13);

            Controls.Add(new Label { Text = "Salida:", Left = 270, Top = y + 4, AutoSize = true });
            dtOut = new DateTimePicker { Left = 330, Top = y, Width = 220, Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Value = DateTime.Now.AddDays(1) };
            dtOut.Value = DateTime.Today.AddDays(1).AddHours(12);

            Controls.Add(new Label { Text = "Empleado:", Left = 20, Top = y + 4, AutoSize = true });
            cmbEmployee = new ComboBox { Left = 120, Top = y, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            y += 35;

            Controls.Add(new Label { Text = "Huésped:", Left = 20, Top = y + 4, AutoSize = true });
            txtGuest = new TextBox { Left = 120, Top = y, Width = 200 };
            Controls.Add(new Label { Text = "Tel:", Left = 330, Top = y + 4, AutoSize = true });
            txtPhone = new TextBox { Left = 360, Top = y, Width = 190 };
            y += 30;

            Controls.Add(new Label { Text = "Email:", Left = 20, Top = y + 4, AutoSize = true });
            txtEmail = new TextBox { Left = 120, Top = y, Width = 430 };
            y += 30;

            Controls.Add(new Label { Text = "Total ($):", Left = 20, Top = y + 4, AutoSize = true });
            txtTotal = new TextBox { Left = 120, Top = y, Width = 120 };

            Controls.Add(new Label { Text = "Pago inicial:", Left = 260, Top = y + 4, AutoSize = true });
            txtInitialAmount = new TextBox { Left = 340, Top = y, Width = 90 };

            Controls.Add(new Label { Text = "Método:", Left = 440, Top = y + 4, AutoSize = true });
            cmbPayMethod = new ComboBox { Left = 490, Top = y, Width = 60, DropDownStyle = ComboBoxStyle.DropDownList };
            y += 35;

            Controls.Add(new Label { Text = "Notas:", Left = 20, Top = y + 4, AutoSize = true });
            txtNotes = new TextBox { Left = 120, Top = y, Width = 430 };
            y += 50;

            btnSave = new Button { Text = "Guardar", Left = 350, Top = y, Width = 90 };
            btnCancel = new Button { Text = "Cancelar", Left = 460, Top = y, Width = 90 };

            btnSave.Click += (_, __) => Save();
            btnCancel.Click += (_, __) => DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[] { cmbRoom, dtIn, dtOut, cmbEmployee, txtGuest, txtPhone, txtEmail, txtTotal, txtInitialAmount, cmbPayMethod, txtNotes, btnSave, btnCancel });
        }

        private void LoadData()
        {
            using var db = new HotelApp.Data.HotelContext();

            // Habitaciones
            cmbRoom.DataSource = db.Rooms.Where(r => r.IsActive).OrderBy(r => r.Number).ToList();
            cmbRoom.DisplayMember = "Number"; cmbRoom.ValueMember = "RoomId";

            // Empleados EXACTOS (en ese orden)
            var desiredOrder = new[] { "Brenda", "Gerardo", "Kaled", "Sergio", "Otro" };

            var fixedEmployees = db.Employees
                .Where(e => e.IsActive && desiredOrder.Contains(e.Name))
                .AsEnumerable() // <-- forzamos a LINQ-to-Objects (memoria)
                .OrderBy(e => Array.IndexOf(desiredOrder, e.Name))
                .ToList();

            cmbEmployee.DataSource = fixedEmployees;
            cmbEmployee.DisplayMember = "Name";
            cmbEmployee.ValueMember = "EmployeeId";

            // Métodos de pago
            cmbPayMethod.Items.Clear();
            cmbPayMethod.Items.AddRange(Enum.GetNames(typeof(PaymentMethod)));
            cmbPayMethod.SelectedIndex = 0;
        }


        private void Save()
        {
            try
            {
                if (cmbRoom.SelectedValue == null) { MessageBox.Show("Selecciona una habitación."); return; }
                if (cmbEmployee.SelectedValue == null) { MessageBox.Show("Selecciona un empleado."); return; }
                if (string.IsNullOrWhiteSpace(txtGuest.Text)) { MessageBox.Show("Ingresa el nombre del huésped."); return; }
                if (!decimal.TryParse(txtTotal.Text, out var total) || total < 0) { MessageBox.Show("Total inválido."); return; }

                using var db = new HotelApp.Data.HotelContext();

                // huésped: busca por nombre o crea
                var name = txtGuest.Text.Trim();
                var guest = db.Guests.FirstOrDefault(g => g.FullName == name);
                if (guest == null)
                {
                    guest = new Guest { FullName = name, Phone = txtPhone.Text?.Trim(), Email = txtEmail.Text?.Trim() };
                    db.Guests.Add(guest); db.SaveChanges();
                }

                var roomId = (int)cmbRoom.SelectedValue;
                var employeeId = (int)cmbEmployee.SelectedValue;
                var checkIn = dtIn.Value;
                var checkOut = dtOut.Value;

                var booking = Services.BookingService.CreateBooking(db, roomId, guest.GuestId, employeeId, checkIn, checkOut, total, txtNotes.Text?.Trim());

                // Pago inicial (opcional)
                if (decimal.TryParse(txtInitialAmount.Text, out var initial) && initial > 0)
                {
                    var methodName = cmbPayMethod.SelectedItem?.ToString() ?? "Cash";
                    if (!Enum.TryParse<PaymentMethod>(methodName, out var method)) method = PaymentMethod.Cash;
                    Services.BookingService.AddPayment(db, booking.BookingId, initial, method, "Pago inicial");
                }

                MessageBox.Show($"Reserva creada (ID {booking.BookingId}).");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message);
            }
        }
    }
}

using System;
using System.Linq;
using System.Windows.Forms;
using HotelApp.Data;
using HotelApp.Domain;

namespace HotelApp.UI
{
    public class RoomSelectorForm : Form
    {
        private readonly DateTime _checkIn;
        private readonly DateTime _checkOut;
        private readonly int _currentRoomId;

        private ComboBox cmbRooms = null!;
        private Button btnOk = null!;
        private Button btnCancel = null!;

        public int SelectedRoomId { get; private set; }

        public RoomSelectorForm(DateTime checkIn, DateTime checkOut, int currentRoomId)
        {
            _checkIn = checkIn;
            _checkOut = checkOut;
            _currentRoomId = currentRoomId;

            Text = "Cambiar habitación";
            Width = 360;
            Height = 150;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            BuildUI();
            LoadRooms();
        }

        private void BuildUI()
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            Controls.Add(panel);

            var lbl = new Label { Text = "Habitación disponible:", AutoSize = true, Left = 10, Top = 12 };
            cmbRooms = new ComboBox { Left = 150, Top = 8, Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };

            btnOk = new Button { Text = "Aceptar", Left = 150, Top = 45, Width = 80 };
            btnCancel = new Button { Text = "Cancelar", Left = 250, Top = 45, Width = 80 };

            btnOk.Click += (_, __) =>
            {
                if (cmbRooms.SelectedValue == null)
                {
                    MessageBox.Show("Selecciona una habitación.");
                    return;
                }
                SelectedRoomId = (int)cmbRooms.SelectedValue;
                DialogResult = DialogResult.OK;
            };
            btnCancel.Click += (_, __) => DialogResult = DialogResult.Cancel;

            panel.Controls.AddRange(new Control[] { lbl, cmbRooms, btnOk, btnCancel });
        }

        private void LoadRooms()
        {
            using var db = new HotelApp.Data.HotelContext();

            var availableRooms = db.Rooms
                .Where(r => r.IsActive
                            && r.RoomId != _currentRoomId
                            && !db.Bookings.Any(b =>
                                   b.RoomId == r.RoomId
                                   && b.Status != BookingStatus.Cancelled
                                   && _checkIn < b.CheckOut
                                   && _checkOut > b.CheckIn))
                .OrderBy(r => r.Number)
                .Select(r => new { r.RoomId, Display = r.Number + (string.IsNullOrEmpty(r.Type) ? "" : $" ({r.Type})") })
                .ToList();

            cmbRooms.DataSource = availableRooms;
            cmbRooms.DisplayMember = "Display";
            cmbRooms.ValueMember = "RoomId";
        }
    }
}

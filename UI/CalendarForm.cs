using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HotelApp.Data;
using HotelApp.Domain;

namespace HotelApp.UI
{
    public class CalendarForm : Form
    {
        private DataGridView grid;
        private DateTimePicker dtStart;
        private Button btnLoad;

        public CalendarForm()
        {
            Text = "Calendario de Ocupación (30 días)";
            Width = 1200;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            var top = new Panel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(10) };
            dtStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120, Location = new Point(10, 10), Value = DateTime.Today };
            btnLoad = new Button { Text = "Cargar", Width = 90, Location = new Point(140, 8) };
            btnLoad.Click += (_, __) => LoadCalendar();

            top.Controls.AddRange(new Control[] { dtStart, btnLoad });

            grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false };
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

            Controls.Add(grid);
            Controls.Add(top);

            LoadCalendar();
        }

        private void LoadCalendar()
        {
            grid.Columns.Clear();
            grid.Rows.Clear();

            var start = dtStart.Value.Date;
            var days = 30;

            // Primera columna: Habitación
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Hab", Name = "colRoom", Frozen = true });

            // Columnas por día
            var dates = new List<DateTime>();
            for (int i = 0; i < days; i++)
            {
                var d = start.AddDays(i);
                dates.Add(d);
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = d.ToString("dd/MM"),
                    Name = "d" + i.ToString("00"),
                    Width = 42
                });
            }

            using var db = new HotelApp.Data.HotelContext();
            var rooms = db.Rooms.Where(r => r.IsActive).OrderBy(r => r.Number).ToList();

            // Trae reservas relevantes
            var end = start.AddDays(days);
            var bookings = db.Bookings
                .Where(b => b.Status != BookingStatus.Cancelled && b.CheckOut > start && b.CheckIn < end)
                .Select(b => new { b.RoomId, b.CheckIn, b.CheckOut })
                .ToList();

            foreach (var room in rooms)
            {
                var rowIdx = grid.Rows.Add(room.Number);
                for (int i = 0; i < days; i++)
                {
                    var day = dates[i];
                    // Ocupado si algún booking cubre este día
                    bool occupied = bookings.Any(b =>
                        b.RoomId == room.RoomId &&
                        day >= b.CheckIn.Date &&
                        day < b.CheckOut.Date);

                    var cell = grid.Rows[rowIdx].Cells[i + 1];
                    cell.Value = occupied ? "O" : "";
                    cell.Style.BackColor = occupied ? Color.LightSalmon : Color.LightGreen;
                }
            }
        }
    }
}

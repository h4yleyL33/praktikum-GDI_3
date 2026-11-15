using System;
using System.Drawing;
using System.Windows.Forms;

namespace praktikum3
{
    // Praktikum 3 - Windowing & Clipping (Cohen-Sutherland).
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(BuatForm());
        }

        internal static Form BuatForm()
        {
            Form form = new Form
            {
                Text = "Praktikum 3 - Windowing & Clipping",
                ClientSize = new Size(900, 620),
                StartPosition = FormStartPosition.CenterScreen,
                Font = new Font("Segoe UI", 10)
            };

            // Window (dunia nyata) dan viewport (alat).
            double xwmin = 0, ywmin = 0, xwmax = 100, ywmax = 100;
            double xvmin = 50, yvmin = 50, xvmax = 350, yvmax = 350;

            // Ujung segmen pada koordinat window.
            Titik p0 = new Titik(10, 50);
            Titik p1 = new Titik(90, 80);

            PictureBox kanvas = new PictureBox
            {
                Location = new Point(12, 12), Size = new Size(760, 560),
                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            };

            Label status = new Label
            {
                Location = new Point(784, 12), Size = new Size(104, 200),
                ForeColor = Color.DarkBlue
            };
            Button terapkan = new Button { Text = "Terapkan window", Location = new Point(784, 220), Size = new Size(104, 30) };
            Button contoh = new Button { Text = "Contoh awal", Location = new Point(784, 256), Size = new Size(104, 30) };
            Label petunjuk = new Label
            {
                Location = new Point(784, 300), Size = new Size(104, 120),
                ForeColor = Color.DimGray,
                Text = "Klik kiri: ujung-1. Klik kanan: ujung-2."
            };

            form.Controls.Add(kanvas);
            form.Controls.Add(status);
            form.Controls.Add(terapkan);
            form.Controls.Add(contoh);
            form.Controls.Add(petunjuk);

            Action gambar = () =>
            {
                if (kanvas.Width <= 0) return;
                Bitmap gambarBaru = BuatGambar(kanvas.Width, kanvas.Height,
                    xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax, p0, p1,
                    out string teks);
                Image lama = kanvas.Image;
                kanvas.Image = gambarBaru;
                if (lama != null) lama.Dispose();
                status.Text = teks;
            };

            terapkan.Click += (s, e) =>
            {
                // Window tetap; tombol hanya menggambar ulang (contoh interaksi).
                gambar();
            };
            contoh.Click += (s, e) =>
            {
                p0 = new Titik(10, 50);
                p1 = new Titik(90, 80);
                gambar();
            };
            kanvas.Paint += (s, e) => { };
            kanvas.MouseClick += (s, e) =>
            {
                double xw = xwmin + (e.X - xvmin) * (xwmax - xwmin) / (xvmax - xvmin);
                double yw = ywmin + (e.Y - yvmin) * (ywmax - ywmin) / (yvmax - yvmin);
                if (e.Button == MouseButtons.Left) p0 = new Titik(xw, yw);
                else if (e.Button == MouseButtons.Right) p1 = new Titik(xw, yw);
                gambar();
            };
            form.Shown += (s, e) => gambar();
            form.FormClosed += (s, e) => { if (kanvas.Image != null) kanvas.Image.Dispose(); };
            return form;
        }

        internal static Bitmap BuatGambar(int lebar, int tinggi,
            double xwmin, double ywmin, double xwmax, double ywmax,
            double xvmin, double yvmin, double xvmax, double yvmax,
            Titik p0, Titik p1, out string keterangan)
        {
            Bitmap gambar = new Bitmap(lebar, tinggi);
            using (Graphics g = Graphics.FromImage(gambar))
            {
                g.Clear(Color.White);
                using (Pen kisi = new Pen(Color.FromArgb(235, 235, 235)))
                {
                    for (int x = 0; x < lebar; x += 40) g.DrawLine(kisi, x, 0, x, tinggi);
                    for (int y = 0; y < tinggi; y += 40) g.DrawLine(kisi, 0, y, lebar, y);
                }

                // Viewport sebagai persegi biru (dipetakan 1:1 ke layar).
                using (Brush isi = new SolidBrush(Color.FromArgb(40, 0, 120, 255)))
                    g.FillRectangle(isi, (float)xvmin, (float)yvmin,
                        (float)(xvmax - xvmin), (float)(yvmax - yvmin));
                using (Pen tepi = new Pen(Color.RoyalBlue, 2))
                    g.DrawRectangle(tepi, (float)xvmin, (float)yvmin,
                        (float)(xvmax - xvmin), (float)(yvmax - yvmin));

                // Segmen asli dipetakan ke viewport (windowing), lalu dipotong (clipping).
                Potongan hasil = Clipping.Potong(p0, p1, xwmin, ywmin, xwmax, ywmax);

                Titik a = Windowing.Petakan(p0, xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax);
                Titik b = Windowing.Petakan(p1, xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax);
                using (Pen asli = new Pen(Color.IndianRed, 1))
                {
                    asli.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                    g.DrawLine(asli, (float)a.X, (float)a.Y, (float)b.X, (float)b.Y);
                }

                if (hasil.Hasil != Hasil.Ditolak)
                {
                    Titik ca = Windowing.Petakan(hasil.A, xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax);
                    Titik cb = Windowing.Petakan(hasil.B, xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax);
                    using (Pen potong = new Pen(Color.RoyalBlue, 3))
                        g.DrawLine(potong, (float)ca.X, (float)ca.Y, (float)cb.X, (float)cb.Y);
                }

                string status = hasil.Hasil == Hasil.Diterima ? "Diterima utuh"
                              : hasil.Hasil == Hasil.Terpotong ? "Terpotong"
                              : "Ditolak";
                keterangan = "Hasil: " + status + "\n\n" +
                             "Window (" + xwmin + "," + ywmin + ")-(" + xwmax + "," + ywmax + ")\n\n" +
                             "Viewport (" + xvmin + "," + yvmin + ")-(" + xvmax + "," + yvmax + ")";
            }
            return gambar;
        }
    }
}
using System;
using System.Collections.Generic;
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

        private const int Ukuran = 400;

        internal static Form BuatForm()
        {
            Form form = new Form
            {
                Text = "Praktikum 3 - Windowing & Clipping",
                ClientSize = new Size(900, 640),
                StartPosition = FormStartPosition.CenterScreen,
                Font = new Font("Segoe UI", 9)
            };

            // Window = koordinat dunia (0..100), viewport = layar kanvas viewport.
            double xwmin = 10, ywmin = 10, xwmax = 90, ywmax = 90;
            double xvmin = 20, yvmin = 20, xvmax = 380, yvmax = 380;

            // Dua ujung segmen yang digambar di kanvas window.
            Titik p0 = new Titik(20, 70);
            Titik p1 = new Titik(80, 30);
            bool sudahMulai = false;

            Label(form, "Window", 14, 10, true);
            PictureBox kanvasWindow = Kanvas(form, 14, 34);
            Label(form, "Viewport", 470, 10, true);
            PictureBox kanvasViewport = Kanvas(form, 470, 34);

            Button gambarWindow = new Button { Text = "Gambar Garis", Location = new Point(14, 446), Size = new Size(130, 30) };
            Button clip = new Button { Text = "Clip", Location = new Point(152, 446), Size = new Size(70, 30) };
            Button clearWindow = new Button { Text = "Clear Window", Location = new Point(230, 446), Size = new Size(120, 30) };
            Button gambarViewport = new Button { Text = "Gambar Viewport", Location = new Point(470, 446), Size = new Size(130, 30) };
            Button clearViewport = new Button { Text = "Clear Viewport", Location = new Point(608, 446), Size = new Size(120, 30) };
            Label status = Label(form, "Klik kiri: titik awal, klik kanan: titik akhir.", 14, 486);

            form.Controls.Add(gambarWindow);
            form.Controls.Add(clip);
            form.Controls.Add(clearWindow);
            form.Controls.Add(gambarViewport);
            form.Controls.Add(clearViewport);

            // Segmen hasil clipping (null bila belum di-clip).
            Potongan? hasil = null;

            void GambarWindow()
            {
                Bitmap bmp = new Bitmap(kanvasWindow.Width, kanvasWindow.Height);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    Kisi(g, kanvasWindow.Width, kanvasWindow.Height);
                    Titik a = Petakan(p0, xwmin, ywmin, xwmax, ywmax, 0, 0, Ukuran, Ukuran);
                    Titik b = Petakan(p1, xwmin, ywmin, xwmax, ywmax, 0, 0, Ukuran, Ukuran);
                    using (Pen pena = new Pen(Color.Blue, 2))
                        g.DrawLine(pena, (float)a.X, (float)a.Y, (float)b.X, (float)b.Y);
                    using (Font f = new Font("Segoe UI", 9))
                    using (Brush t = new SolidBrush(Color.DarkBlue))
                    {
                        g.DrawString("(" + p0.X + ", " + p0.Y + ")", f, t, (float)a.X + 4, (float)a.Y + 4);
                        g.DrawString("(" + p1.X + ", " + p1.Y + ")", f, t, (float)b.X + 4, (float)b.Y + 4);
                    }
                }
                Pasang(kanvasWindow, bmp);
            }

            void GambarViewport()
            {
                Bitmap bmp = new Bitmap(kanvasViewport.Width, kanvasViewport.Height);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    Kisi(g, kanvasViewport.Width, kanvasViewport.Height);
                    // Bingkai window pada viewport.
                    using (Pen tepi = new Pen(Color.Gray, 1))
                        g.DrawRectangle(tepi, (float)xvmin, (float)yvmin,
                            (float)(xvmax - xvmin), (float)(yvmax - yvmin));
                    if (hasil == null || hasil.Value.Hasil == Hasil.Ditolak) { Pasang(kanvasViewport, bmp); return; }

                    Titik a = Petakan(hasil.Value.A, xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax);
                    Titik b = Petakan(hasil.Value.B, xwmin, ywmin, xwmax, ywmax, xvmin, yvmin, xvmax, yvmax);
                    using (Pen pena = new Pen(Color.Red, 2))
                        g.DrawLine(pena, (float)a.X, (float)a.Y, (float)b.X, (float)b.Y);
                }
                Pasang(kanvasViewport, bmp);
            }

            gambarWindow.Click += (s, e) => { GambarWindow(); status.Text = "Garis digambar pada window. Klik Clip untuk memotong."; };
            clearWindow.Click += (s, e) =>
            {
                Bitmap bmp = new Bitmap(kanvasWindow.Width, kanvasWindow.Height);
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.White); Kisi(g, kanvasWindow.Width, kanvasWindow.Height); }
                Pasang(kanvasWindow, bmp);
                status.Text = "Window dibersihkan.";
            };
            clip.Click += (s, e) =>
            {
                hasil = Clipping.Potong(p0, p1, xwmin, ywmin, xwmax, ywmax);
                GambarViewport();
                status.Text = "Hasil clip: " + hasil.Value.Hasil + ". Klik Gambar Viewport untuk melihat.";
            };
            gambarViewport.Click += (s, e) => { GambarViewport(); status.Text = "Viewport digambar dari hasil clipping."; };
            clearViewport.Click += (s, e) =>
            {
                Bitmap bmp = new Bitmap(kanvasViewport.Width, kanvasViewport.Height);
                using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.White); Kisi(g, kanvasViewport.Width, kanvasViewport.Height); }
                Pasang(kanvasViewport, bmp);
                status.Text = "Viewport dibersihkan.";
            };

            kanvasWindow.MouseDown += (s, e) =>
            {
                Titik w = Balik(e.Location, xwmin, ywmin, xwmax, ywmax, 0, 0, Ukuran, Ukuran);
                if (e.Button == MouseButtons.Left) { p0 = w; sudahMulai = true; }
                else if (e.Button == MouseButtons.Right) p1 = w;
                GambarWindow();
                status.Text = sudahMulai
                    ? "Ujung awal (" + p0.X.ToString("0.0") + ", " + p0.Y.ToString("0.0") + ")."
                    : "";
            };

            form.Shown += (s, e) => { GambarWindow(); GambarViewport(); };
            return form;
        }

        private static PictureBox Kanvas(Form form, int x, int y)
        {
            PictureBox p = new PictureBox
            {
                Location = new Point(x, y), Size = new Size(Ukuran, Ukuran),
                BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle
            };
            form.Controls.Add(p);
            return p;
        }

        private static Label Label(Form form, string teks, int x, int y, bool tebal = false)
        {
            Label l = new Label
            {
                Text = teks, Location = new Point(x, y), AutoSize = true,
                Font = tebal ? new Font("Segoe UI", 10, FontStyle.Bold) : form.Font
            };
            form.Controls.Add(l);
            return l;
        }

        private static void Kisi(Graphics g, int lebar, int tinggi)
        {
            using (Pen kisi = new Pen(Color.FromArgb(235, 235, 235)))
            {
                for (int x = 0; x < lebar; x += 20) g.DrawLine(kisi, x, 0, x, tinggi);
                for (int y = 0; y < tinggi; y += 20) g.DrawLine(kisi, 0, y, lebar, y);
            }
        }

        private static void Pasang(PictureBox p, Bitmap bmp)
        {
            Image lama = p.Image;
            p.Image = bmp;
            if (lama != null) lama.Dispose();
        }

        // Pemetaan window -> viewport (modul 3.2).
        private static Titik Petakan(Titik p, double xwmin, double ywmin, double xwmax, double ywmax,
            double xvmin, double yvmin, double xvmax, double yvmax)
        {
            double xv = xvmin + (p.X - xwmin) * (xvmax - xvmin) / (xwmax - xwmin);
            double yv = yvmax - (p.Y - ywmin) * (yvmax - yvmin) / (ywmax - ywmin);
            return new Titik(xv, yv);
        }

        // Kebalikan Petakan: layar -> koordinat window.
        private static Titik Balik(Point layar, double xwmin, double ywmin, double xwmax, double ywmax,
            double xvmin, double yvmin, double xvmax, double yvmax)
        {
            double xw = xwmin + (layar.X - xvmin) * (xwmax - xwmin) / (xvmax - xvmin);
            double yw = ywmin + (yvmax - layar.Y) * (ywmax - ywmin) / (yvmax - yvmin);
            return new Titik(xw, yw);
        }
    }
}
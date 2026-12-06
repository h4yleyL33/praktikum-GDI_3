using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace Prak3
{
    internal static class Program
    {
        private const float BatasLogis = 400f;
        private const int MarginKiri = 40;
        private const int MarginAtas = 24;
        private const int UkuranArea = 360;
        private const int LebarBitmap = 428;
        private const int TinggiBitmap = 398;

        private static readonly Color[] PaletGaris =
        {
            Color.FromArgb(15, 118, 110),
            Color.FromArgb(29, 78, 216),
            Color.FromArgb(180, 83, 9),
            Color.FromArgb(124, 58, 237),
            Color.FromArgb(190, 18, 60)
        };

        [STAThread]
        internal static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (Form form = BuatForm())
                Application.Run(form);
            return 0;
        }

        internal static Form BuatForm()
        {
            var form = new Form
            {
                Text = "Windowing dan Clipping — Praktikum 3",
                ClientSize = new Size(920, 688),
                Font = new Font("Segoe UI", 9F),
                BackColor = Color.FromArgb(245, 247, 250),
                ForeColor = Color.FromArgb(30, 41, 59),
                FormBorderStyle = FormBorderStyle.FixedSingle,
                MaximizeBox = false,
                AutoScaleMode = AutoScaleMode.None,
                StartPosition = FormStartPosition.CenterScreen
            };

            Label judul = LabelBaru(form, "WINDOWING DAN CLIPPING", 20, 10, 880, 28, true, 15F);
            judul.ForeColor = Color.FromArgb(15, 23, 42);
            LabelBaru(form, "Praktikum 3  ·  Cohen–Sutherland Multi-Line & Auto-Clipping Real-Time (Seret langsung pada Window & Viewport)",
                20, 38, 880, 20, false, 8.5F, Color.FromArgb(100, 116, 139));

            PictureBox panelWindow = BuatKanvas(form, "Window", "PanelWindow", 20);
            PictureBox panelViewport = BuatKanvas(form, "Viewport", "PanelViewport", 470);
            panelWindow.Cursor = Cursors.Cross;
            panelViewport.Cursor = Cursors.Cross;

            Label koordWindow = LabelBaru(form, "Koordinat Window : x = 0.00 ; y = 0.00", 20, 486, 430, 20, true, 8.5F, Color.FromArgb(51, 65, 85));
            koordWindow.Name = "KoordinatWindow";
            Label koordViewport = LabelBaru(form, "Koordinat Viewport : x = 0.00 ; y = 0.00", 470, 486, 430, 20, true, 8.5F, Color.FromArgb(51, 65, 85));
            koordViewport.Name = "KoordinatViewport";

            var kendaliWindow = new GroupBox
            {
                Text = "Kendali Window",
                Location = new Point(20, 512),
                Size = new Size(430, 162),
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            var kendaliViewport = new GroupBox
            {
                Text = "Kendali Viewport",
                Location = new Point(470, 512),
                Size = new Size(430, 162),
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            form.Controls.Add(kendaliWindow);
            form.Controls.Add(kendaliViewport);

            // State domain lokal form.
            var daftarGaris = new List<Garis>
            {
                new Garis(new PointF(20, 350), new PointF(380, 40)),
                new Garis(new PointF(25, 190), new PointF(375, 190)),
                new Garis(new PointF(130, 120), new PointF(270, 260))
            };
            Garis? garisPratinjau = null;
            RectangleF window = RectangleF.FromLTRB(80, 70, 320, 310);
            RectangleF viewport = RectangleF.FromLTRB(60, 60, 340, 340);
            bool windowTampil = true;
            bool viewportTampil = true;
            bool modeWindow = false;

            bool sedangSeret = false;
            bool seretViewport = false;
            PictureBox panelSeret = null;
            PointF awalSeret = PointF.Empty;
            RectangleF windowSebelumSeret = window;
            RectangleF viewportSebelumSeret = viewport;
            bool windowTampilSebelum = true;
            bool viewportTampilSebelum = true;

            Button btnGaris = null;
            Button btnWindow = null;
            Label infoWindow = null;
            Label infoViewport = null;
            CheckBox chkPersegi = null;

            Action perbaruiMode = delegate
            {
                btnGaris.UseVisualStyleBackColor = false;
                btnWindow.UseVisualStyleBackColor = false;
                btnGaris.BackColor = modeWindow ? Color.FromArgb(241, 245, 249) : Color.FromArgb(219, 234, 254);
                btnGaris.ForeColor = modeWindow ? Color.FromArgb(51, 65, 85) : Color.FromArgb(30, 64, 175);
                btnWindow.BackColor = modeWindow ? Color.FromArgb(219, 234, 254) : Color.FromArgb(241, 245, 249);
                btnWindow.ForeColor = modeWindow ? Color.FromArgb(30, 64, 175) : Color.FromArgb(51, 65, 85);
            };

            Action gambarUlang = delegate
            {
                var semuaGaris = new List<Garis>(daftarGaris);
                if (garisPratinjau.HasValue)
                    semuaGaris.Add(garisPratinjau.Value);

                bool windowValid = windowTampil && window.Width > 0 && window.Height > 0;
                bool viewportValid = viewportTampil && viewport.Width > 0 && viewport.Height > 0;

                List<HasilClipGaris> hasilClip = windowValid
                    ? Clipping.PotongSemua(window, viewportValid ? viewport : RectangleF.Empty, semuaGaris)
                    : new List<HasilClipGaris>();

                int diterima = 0;
                for (int i = 0; i < hasilClip.Count; i++)
                    if (hasilClip[i].Diterima) diterima++;

                Image lamaW = panelWindow.Image;
                panelWindow.Image = RenderWindow(window, windowValid, semuaGaris, hasilClip);
                if (lamaW != null) lamaW.Dispose();

                Image lamaV = panelViewport.Image;
                panelViewport.Image = RenderViewport(viewport, viewportValid, windowValid, hasilClip);
                if (lamaV != null) lamaV.Dispose();

                string teksWindow = windowValid
                    ? string.Format(CultureInfo.InvariantCulture, "Window: ({0:0}, {1:0})–({2:0}, {3:0})  ·  {4} garis",
                        window.Left, window.Top, window.Right, window.Bottom, semuaGaris.Count)
                    : string.Format("Window belum digambar  ·  {0} garis", semuaGaris.Count);
                infoWindow.Text = "Auto-Clip: Aktif (Real-Time)\n" + teksWindow;

                if (!viewportValid)
                {
                    infoViewport.Text = "Viewport belum digambar.\nSeret langsung di kanvas Viewport untuk menggambar.";
                }
                else if (!windowValid)
                {
                    infoViewport.Text = string.Format(CultureInfo.InvariantCulture,
                        "Viewport: ({0:0}, {1:0})–({2:0}, {3:0})\nGambar Window untuk memulai auto-clipping.",
                        viewport.Left, viewport.Top, viewport.Right, viewport.Bottom);
                }
                else
                {
                    string bentuk = Math.Abs(viewport.Width - viewport.Height) < 1f ? "Persegi" : "Persegi Panjang";
                    infoViewport.Text = string.Format(CultureInfo.InvariantCulture,
                        "Tampil di Viewport: {0} / {1} garis ({2} di luar window)\nViewport ({3}): ({4:0}, {5:0})–({6:0}, {7:0})",
                        diterima, semuaGaris.Count, semuaGaris.Count - diterima,
                        bentuk, viewport.Left, viewport.Top, viewport.Right, viewport.Bottom);
                }
            };

            btnGaris = BuatTombol(kendaliWindow, "TombolGaris", "Gambar Garis", 14, 24, 196, 32, delegate
            {
                modeWindow = false;
                perbaruiMode();
            });
            btnWindow = BuatTombol(kendaliWindow, "TombolWindow", "Gambar Window", 220, 24, 196, 32, delegate
            {
                modeWindow = true;
                perbaruiMode();
            });
            BuatTombol(kendaliWindow, "TombolUndo", "Undo Garis", 14, 62, 196, 30, delegate
            {
                if (daftarGaris.Count > 0)
                {
                    daftarGaris.RemoveAt(daftarGaris.Count - 1);
                    gambarUlang();
                }
            });
            BuatTombol(kendaliWindow, "TombolClearWindow", "Clear Window", 220, 62, 196, 30, delegate
            {
                daftarGaris.Clear();
                garisPratinjau = null;
                windowTampil = false;
                gambarUlang();
            });
            infoWindow = LabelBaru(kendaliWindow, "", 14, 102, 402, 48, false, 8.2F, Color.FromArgb(15, 118, 110));

            BuatTombol(kendaliViewport, "TombolViewport", "Gambar Viewport", 14, 24, 196, 32, delegate
            {
                if (!viewportTampil || viewport.Width <= 0 || viewport.Height <= 0)
                {
                    viewport = RectangleF.FromLTRB(60, 60, 340, 340);
                    viewportTampil = true;
                    gambarUlang();
                }
                panelViewport.Focus();
            });
            BuatTombol(kendaliViewport, "TombolClearViewport", "Clear Viewport", 220, 24, 196, 32, delegate
            {
                viewportTampil = false;
                gambarUlang();
            });

            chkPersegi = new CheckBox
            {
                Name = "CekPersegi",
                Text = "Kunci Persegi (1:1) saat seret Viewport",
                Location = new Point(16, 66),
                Size = new Size(396, 22),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            kendaliViewport.Controls.Add(chkPersegi);

            infoViewport = LabelBaru(kendaliViewport, "", 14, 96, 402, 54, false, 8.2F, Color.FromArgb(30, 64, 175));
            infoViewport.Name = "RingkasanClip";

            Action<Point> perbaruiSeret = delegate (Point lokasi)
            {
                PointF p = DariLayar(lokasi);
                if (seretViewport)
                {
                    viewport = Clipping.NormalisasiKotak(awalSeret, p, BatasLogis, chkPersegi.Checked);
                    viewportTampil = true;
                }
                else if (modeWindow)
                {
                    window = Clipping.NormalisasiKotak(awalSeret, p, BatasLogis, false);
                    windowTampil = true;
                }
                else
                {
                    garisPratinjau = new Garis(awalSeret, p);
                }
                gambarUlang();
            };

            MouseEventHandler mulaiSeret = delegate (object pengirim, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                panelSeret = (PictureBox)pengirim;
                seretViewport = panelSeret == panelViewport;
                windowSebelumSeret = window;
                viewportSebelumSeret = viewport;
                windowTampilSebelum = windowTampil;
                viewportTampilSebelum = viewportTampil;
                awalSeret = DariLayar(e.Location);
                sedangSeret = true;
                panelSeret.Capture = true;
                perbaruiSeret(e.Location);
            };

            MouseEventHandler lanjutSeret = delegate (object pengirim, MouseEventArgs e)
            {
                PointF p = DariLayar(e.Location);
                if (pengirim == panelWindow)
                    koordWindow.Text = string.Format(CultureInfo.InvariantCulture, "Koordinat Window : x = {0:0.00} ; y = {1:0.00}", p.X, p.Y);
                else
                    koordViewport.Text = string.Format(CultureInfo.InvariantCulture, "Koordinat Viewport : x = {0:0.00} ; y = {1:0.00}", p.X, p.Y);

                if (sedangSeret && pengirim == panelSeret)
                    perbaruiSeret(e.Location);
            };

            MouseEventHandler selesaiSeret = delegate (object pengirim, MouseEventArgs e)
            {
                if (!sedangSeret || e.Button != MouseButtons.Left || pengirim != panelSeret) return;
                perbaruiSeret(e.Location);
                sedangSeret = false;
                panelSeret.Capture = false;

                if (seretViewport)
                {
                    if (viewport.Width < 1f || viewport.Height < 1f)
                    {
                        viewport = viewportSebelumSeret;
                        viewportTampil = viewportTampilSebelum;
                    }
                }
                else if (modeWindow)
                {
                    if (window.Width < 1f || window.Height < 1f)
                    {
                        window = windowSebelumSeret;
                        windowTampil = windowTampilSebelum;
                    }
                }
                else if (garisPratinjau.HasValue)
                {
                    daftarGaris.Add(garisPratinjau.Value);
                    garisPratinjau = null;
                }
                gambarUlang();
            };

            EventHandler batalCapture = delegate
            {
                if (sedangSeret && panelSeret != null && !panelSeret.Capture)
                {
                    sedangSeret = false;
                    garisPratinjau = null;
                    window = windowSebelumSeret;
                    viewport = viewportSebelumSeret;
                    windowTampil = windowTampilSebelum;
                    viewportTampil = viewportTampilSebelum;
                    gambarUlang();
                }
            };

            panelWindow.MouseDown += mulaiSeret;
            panelWindow.MouseMove += lanjutSeret;
            panelWindow.MouseUp += selesaiSeret;
            panelWindow.MouseCaptureChanged += batalCapture;

            panelViewport.MouseDown += mulaiSeret;
            panelViewport.MouseMove += lanjutSeret;
            panelViewport.MouseUp += selesaiSeret;
            panelViewport.MouseCaptureChanged += batalCapture;

            perbaruiMode();
            gambarUlang();

            form.FormClosed += delegate
            {
                if (panelWindow.Image != null) panelWindow.Image.Dispose();
                if (panelViewport.Image != null) panelViewport.Image.Dispose();
            };
            return form;
        }

        private static Label LabelBaru(Control induk, string teks, int x, int y, int lebar, int tinggi,
            bool tebal = false, float ukuran = 9F, Color? warna = null)
        {
            var label = new Label
            {
                Text = teks,
                Location = new Point(x, y),
                Size = new Size(lebar, tinggi),
                AutoSize = false,
                Font = new Font("Segoe UI", ukuran, tebal ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = warna ?? Color.FromArgb(30, 41, 59),
                UseMnemonic = false
            };
            induk.Controls.Add(label);
            return label;
        }

        private static PictureBox BuatKanvas(Form form, string judul, string nama, int x)
        {
            LabelBaru(form, judul, x, 60, 430, 20, true, 10F, Color.FromArgb(15, 23, 42));
            var panel = new PictureBox
            {
                Name = nama,
                AccessibleName = judul,
                Location = new Point(x, 82),
                Size = new Size(LebarBitmap + 2, TinggiBitmap + 2),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            form.Controls.Add(panel);
            return panel;
        }

        private static Button BuatTombol(Control induk, string nama, string teks, int x, int y, int w, int h, EventHandler aksi)
        {
            var tombol = new Button
            {
                Name = nama,
                Text = teks,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                UseVisualStyleBackColor = true
            };
            tombol.Click += aksi;
            induk.Controls.Add(tombol);
            return tombol;
        }

        private static PointF DariLayar(Point posisi)
        {
            float x = (float)Math.Round((posisi.X - MarginKiri) * BatasLogis / UkuranArea);
            float y = (float)Math.Round((posisi.Y - MarginAtas) * BatasLogis / UkuranArea);
            return new PointF(Math.Max(0f, Math.Min(BatasLogis, x)), Math.Max(0f, Math.Min(BatasLogis, y)));
        }

        private static PointF KeLayar(PointF titik)
        {
            return new PointF(
                MarginKiri + titik.X * UkuranArea / BatasLogis,
                MarginAtas + titik.Y * UkuranArea / BatasLogis);
        }

        private static void GambarSumbuDanGrid(Graphics g)
        {
            g.Clear(Color.FromArgb(248, 250, 252));
            g.FillRectangle(Brushes.White, MarginKiri, MarginAtas, UkuranArea, UkuranArea);

            using (var penaGrid = new Pen(Color.FromArgb(232, 238, 245), 1F))
            using (var penaTick = new Pen(Color.FromArgb(148, 163, 184), 1F))
            using (var fontSumbu = new Font("Segoe UI", 7.2F))
            using (var kuasTeks = new SolidBrush(Color.FromArgb(71, 85, 105)))
            using (var tengah = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far })
            using (var kanan = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                penaGrid.DashStyle = DashStyle.Dot;
                for (int nilai = 0; nilai <= 400; nilai += 100)
                {
                    float px = MarginKiri + nilai * UkuranArea / BatasLogis;
                    float py = MarginAtas + nilai * UkuranArea / BatasLogis;
                    if (nilai > 0 && nilai < 400)
                    {
                        g.DrawLine(penaGrid, px, MarginAtas, px, MarginAtas + UkuranArea);
                        g.DrawLine(penaGrid, MarginKiri, py, MarginKiri + UkuranArea, py);
                    }
                    g.DrawLine(penaTick, px, MarginAtas - 4, px, MarginAtas);
                    g.DrawString(nilai.ToString(), fontSumbu, kuasTeks, new PointF(px, MarginAtas - 4), tengah);
                    g.DrawLine(penaTick, MarginKiri - 4, py, MarginKiri, py);
                    g.DrawString(nilai.ToString(), fontSumbu, kuasTeks, new PointF(MarginKiri - 5, py), kanan);
                }
                g.DrawRectangle(penaTick, MarginKiri, MarginAtas, UkuranArea, UkuranArea);
            }
        }

        private static void GambarKotak(Graphics g, RectangleF batas)
        {
            PointF a = KeLayar(new PointF(batas.Left, batas.Top));
            PointF b = KeLayar(new PointF(batas.Right, batas.Bottom));
            using (var isi = new SolidBrush(Color.FromArgb(239, 246, 255)))
                g.FillRectangle(isi, a.X, a.Y, b.X - a.X, b.Y - a.Y);
            using (var pena = new Pen(Color.FromArgb(30, 58, 138), 1.8F))
                g.DrawRectangle(pena, a.X, a.Y, b.X - a.X, b.Y - a.Y);

            Color warnaSudut = Color.FromArgb(185, 28, 28);
            LabelSudut(g, new PointF(batas.Left, batas.Top), warnaSudut, false, true);
            LabelSudut(g, new PointF(batas.Right, batas.Top), warnaSudut, true, true);
            LabelSudut(g, new PointF(batas.Left, batas.Bottom), warnaSudut, false, false);
            LabelSudut(g, new PointF(batas.Right, batas.Bottom), warnaSudut, true, false);
        }

        private static void LabelSudut(Graphics g, PointF titik, Color warna, bool kanan, bool atas)
        {
            PointF p = KeLayar(titik);
            using (var kuas = new SolidBrush(warna))
            using (var font = new Font("Segoe UI", 7.2F))
            {
                g.FillEllipse(kuas, p.X - 2.5F, p.Y - 2.5F, 5F, 5F);
                string teks = string.Format(CultureInfo.InvariantCulture, "({0:0},{1:0})", titik.X, titik.Y);
                SizeF sz = g.MeasureString(teks, font);
                float x = kanan ? p.X + 4 : p.X - sz.Width - 2;
                float y = atas ? p.Y - sz.Height - 1 : p.Y + 3;
                x = Math.Max(MarginKiri + 2, Math.Min(x, LebarBitmap - sz.Width - 2));
                y = Math.Max(MarginAtas + 1, Math.Min(y, TinggiBitmap - sz.Height - 1));
                g.DrawString(teks, font, kuas, x, y);
            }
        }

        private static void GambarGaris(Graphics g, PointF a, PointF b, Color warna, float tebal, bool putus)
        {
            using (var pena = new Pen(warna, tebal))
            {
                if (putus) pena.DashStyle = DashStyle.Dash;
                g.DrawLine(pena, KeLayar(a), KeLayar(b));
            }
        }

        private static void GambarTitik(Graphics g, PointF titik, Color warna, bool tulisLabel)
        {
            PointF p = KeLayar(titik);
            using (var kuas = new SolidBrush(warna))
            {
                g.FillEllipse(kuas, p.X - 3F, p.Y - 3F, 6F, 6F);
                if (!tulisLabel) return;
                using (var font = new Font("Segoe UI", 7.2F))
                {
                    string teks = string.Format(CultureInfo.InvariantCulture, "({0:0.#},{1:0.#})", titik.X, titik.Y);
                    SizeF sz = g.MeasureString(teks, font);
                    float x = Math.Max(MarginKiri + 2, Math.Min(p.X + 5, LebarBitmap - sz.Width - 2));
                    float y = Math.Max(MarginAtas + 1, Math.Min(p.Y - sz.Height - 2, TinggiBitmap - sz.Height - 1));
                    using (var latar = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                        g.FillRectangle(latar, x - 1, y, sz.Width + 2, sz.Height);
                    g.DrawString(teks, font, kuas, x, y);
                }
            }
        }

        private static Bitmap RenderWindow(RectangleF window, bool windowValid, List<Garis> semuaGaris, List<HasilClipGaris> hasilClip)
        {
            var bmp = new Bitmap(LebarBitmap, TinggiBitmap);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                GambarSumbuDanGrid(g);
                if (windowValid)
                    GambarKotak(g, window);

                bool tampilLabel = semuaGaris.Count <= 3;
                for (int i = 0; i < semuaGaris.Count; i++)
                {
                    Color warna = PaletGaris[i % PaletGaris.Length];
                    Garis garis = semuaGaris[i];
                    GambarGaris(g, garis.Awal, garis.Akhir, Color.FromArgb(148, 163, 184), 1.6F, windowValid);
                    GambarTitik(g, garis.Awal, Color.FromArgb(100, 116, 139), false);
                    GambarTitik(g, garis.Akhir, Color.FromArgb(100, 116, 139), false);

                    if (windowValid && i < hasilClip.Count && hasilClip[i].Diterima)
                    {
                        Garis pot = hasilClip[i].Potongan;
                        GambarGaris(g, pot.Awal, pot.Akhir, warna, 2.3F, false);
                        GambarTitik(g, pot.Awal, warna, tampilLabel);
                        GambarTitik(g, pot.Akhir, warna, tampilLabel);
                    }
                }
            }
            return bmp;
        }

        private static Bitmap RenderViewport(RectangleF viewport, bool viewportValid, bool windowValid, List<HasilClipGaris> hasilClip)
        {
            var bmp = new Bitmap(LebarBitmap, TinggiBitmap);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                GambarSumbuDanGrid(g);
                if (!viewportValid)
                    return bmp;

                GambarKotak(g, viewport);
                if (!windowValid)
                    return bmp;

                bool tampilLabel = hasilClip.Count <= 3;
                for (int i = 0; i < hasilClip.Count; i++)
                {
                    if (!hasilClip[i].Diterima) continue;
                    Color warna = PaletGaris[i % PaletGaris.Length];
                    Garis v = hasilClip[i].DiViewport;
                    GambarGaris(g, v.Awal, v.Akhir, warna, 2.3F, false);
                    GambarTitik(g, v.Awal, warna, tampilLabel);
                    GambarTitik(g, v.Akhir, warna, tampilLabel);
                }
            }
            return bmp;
        }
    }
}

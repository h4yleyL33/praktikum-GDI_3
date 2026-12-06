using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Prak3
{
    internal static class UjiClipping
    {
        private static int jumlah;

        private static void Pastikan(bool benar, string pesan)
        {
            if (!benar)
                throw new Exception(pesan);
        }

        private static bool Dekat(PointF a, PointF b)
        {
            return Math.Abs(a.X - b.X) < 0.001 && Math.Abs(a.Y - b.Y) < 0.001;
        }

        private static IEnumerable<Control> SemuaKontrol(Control induk)
        {
            foreach (Control c in induk.Controls)
            {
                yield return c;
                foreach (Control anak in SemuaKontrol(c))
                    yield return anak;
            }
        }

        private static void Kasus(PointF a, PointF b, RectangleF batas)
        {
            PointF asliA = a, asliB = b;
            double masuk = 0, keluar = 1;
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double[] p = { -dx, dx, -dy, dy };
            double[] q = { a.X - batas.Left, batas.Right - a.X, a.Y - batas.Top, batas.Bottom - a.Y };
            bool acuan = true;

            // Liang–Barsky digunakan sebagai pembanding independen.
            for (int i = 0; i < 4; i++)
            {
                if (p[i] == 0)
                {
                    if (q[i] < 0)
                        acuan = false;
                }
                else if (p[i] < 0)
                {
                    masuk = Math.Max(masuk, q[i] / p[i]);
                }
                else
                {
                    keluar = Math.Min(keluar, q[i] / p[i]);
                }
            }
            acuan = acuan && masuk <= keluar;
            bool diterima = Clipping.CohenSutherland(batas, ref a, ref b);
            Pastikan(diterima == acuan, "Keputusan clipping berbeda dari acuan.");
            if (diterima)
            {
                PointF hasilA = new PointF((float)(asliA.X + masuk * dx), (float)(asliA.Y + masuk * dy));
                PointF hasilB = new PointF((float)(asliA.X + keluar * dx), (float)(asliA.Y + keluar * dy));
                Pastikan(Dekat(a, hasilA) && Dekat(b, hasilB), "Titik potong tidak sesuai.");
            }
            else
            {
                Pastikan(Dekat(a, asliA) && Dekat(b, asliB), "Garis yang ditolak berubah.");
            }
            jumlah++;
        }

        private static void UjiGeometri()
        {
            var batas = RectangleF.FromLTRB(100, 80, 400, 320);
            float[,] contoh =
            {
                {150, 120, 350, 280}, {0, 400, 500, 0}, {20, 30, 450, 30},
                {20, 200, 480, 200}, {250, 10, 250, 390}, {100, 0, 100, 400},
                {0, 80, 500, 80}, {400, 0, 400, 400}, {0, 320, 500, 320},
                {100, 80, 100, 80}, {20, 20, 20, 20}, {250, 200, 250, 200},
                {0, 180, 100, 80}, {450, 350, 420, 330}, {80, 90, 90, 70},
                {50, 200, 250, 50}, {250, 50, 450, 200}, {110, 90, 390, 310}
            };
            for (int i = 0; i < contoh.GetLength(0); i++)
            {
                PointF a = new PointF(contoh[i, 0], contoh[i, 1]);
                PointF b = new PointF(contoh[i, 2], contoh[i, 3]);
                Kasus(a, b, batas);
                Kasus(b, a, batas);
            }
            var acak = new Random(2026);
            for (int i = 0; i < 1000; i++)
            {
                float x = acak.Next(-200, 201), y = acak.Next(-200, 201);
                var window = new RectangleF(x, y, acak.Next(1, 501), acak.Next(1, 501));
                PointF a = new PointF(acak.Next(-500, 801), acak.Next(-500, 801));
                PointF b = new PointF(acak.Next(-500, 801), acak.Next(-500, 801));
                Kasus(a, b, window);
            }

            var viewport = RectangleF.FromLTRB(80, 60, 420, 300);
            PointF[] sumber = { new PointF(100, 80), new PointF(400, 80), new PointF(100, 320),
                new PointF(400, 320), new PointF(250, 200) };
            PointF[] tujuan = { new PointF(80, 60), new PointF(420, 60), new PointF(80, 300),
                new PointF(420, 300), new PointF(250, 180) };
            for (int i = 0; i < sumber.Length; i++)
            {
                Pastikan(Dekat(Clipping.KeViewport(sumber[i], batas, viewport), tujuan[i]), "Pemetaan viewport salah.");
                jumlah++;
            }

            // Uji multi-line batch clipping (PotongSemua).
            var daftar = new List<Garis>
            {
                new Garis(new PointF(150, 120), new PointF(350, 280)), // seluruhnya di dalam
                new Garis(new PointF(0, 200), new PointF(500, 200)),   // memotong kiri-kanan
                new Garis(new PointF(10, 10), new PointF(90, 50))      // seluruhnya di luar
            };
            List<HasilClipGaris> hasil = Clipping.PotongSemua(batas, viewport, daftar);
            Pastikan(hasil.Count == 3, "Jumlah hasil multi-line harus sama dengan jumlah input.");
            Pastikan(hasil[0].Diterima && hasil[1].Diterima && !hasil[2].Diterima, "Status diterima/ditolak multi-line salah.");
            Pastikan(Dekat(hasil[1].Potongan.Awal, new PointF(100, 200)) && Dekat(hasil[1].Potongan.Akhir, new PointF(400, 200)),
                "Titik potong multi-line salah.");
            Pastikan(Dekat(hasil[1].DiViewport.Awal, new PointF(80, 180)) && Dekat(hasil[1].DiViewport.Akhir, new PointF(420, 180)),
                "Pemetaan viewport multi-line salah.");
            jumlah += 4;

            // Uji normalisasi kotak (persegi 1:1 dan persegi panjang ter-clamp).
            RectangleF rect = Clipping.NormalisasiKotak(new PointF(350, 300), new PointF(50, 100), 400, false);
            Pastikan(rect.Left == 50 && rect.Top == 100 && rect.Right == 350 && rect.Bottom == 300, "Normalisasi persegi panjang arah terbalik.");
            RectangleF persegi = Clipping.NormalisasiKotak(new PointF(100, 100), new PointF(300, 200), 400, true);
            Pastikan(Math.Abs(persegi.Width - persegi.Height) < 0.001f && persegi.Right <= 400 && persegi.Bottom <= 400,
                "Normalisasi persegi 1:1 harus sama sisi dan di dalam batas.");
            RectangleF terjepit = Clipping.NormalisasiKotak(new PointF(-50, -30), new PointF(500, 600), 400, false);
            Pastikan(terjepit.Left == 0 && terjepit.Top == 0 && terjepit.Right == 400 && terjepit.Bottom == 400,
                "Normalisasi kotak harus clamp ke batas kanvas.");
            jumlah += 3;

            RectangleF[] salah = { new RectangleF(0, 0, 0, 10), new RectangleF(0, 0, 10, 0),
                new RectangleF(0, 0, -1, 10), new RectangleF(float.NaN, 0, 10, 10) };
            foreach (RectangleF window in salah)
            {
                PointF a = PointF.Empty, b = new PointF(10, 10);
                bool ditolak = false;
                try { Clipping.CohenSutherland(window, ref a, ref b); }
                catch (ArgumentException) { ditolak = true; }
                Pastikan(ditolak, "Batas tidak valid harus ditolak.");
                jumlah++;
            }
            bool viewportDitolak = false;
            try { Clipping.KeViewport(PointF.Empty, batas, RectangleF.Empty); }
            catch (ArgumentException) { viewportDitolak = true; }
            Pastikan(viewportDitolak, "Viewport kosong harus ditolak.");
            jumlah++;
        }

        private static void PanggilMouse(Control c, string metode, int x, int y, MouseButtons tombol = MouseButtons.Left)
        {
            typeof(Control).GetMethod(metode, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(c, new object[] { new MouseEventArgs(tombol, 1, x, y, 0) });
        }

        private static void Seret(Control c, int x1, int y1, int x2, int y2)
        {
            PanggilMouse(c, "OnMouseDown", x1, y1);
            PanggilMouse(c, "OnMouseMove", (x1 + x2) / 2, (y1 + y2) / 2);
            PanggilMouse(c, "OnMouseMove", x2, y2);
            PanggilMouse(c, "OnMouseUp", x2, y2);
        }

        private static void SimpanForm(Form form, string path)
        {
            Application.DoEvents();
            using (var gambar = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(gambar, new Rectangle(Point.Empty, form.Size));
                gambar.Save(path, ImageFormat.Png);
            }
        }

        private static void UjiGuiDanDokumentasi(string folder)
        {
            Directory.CreateDirectory(folder);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (Form form = Program.BuatForm())
            {
                form.Show();
                Application.DoEvents();

                foreach (Control c in SemuaKontrol(form))
                {
                    if (c is GroupBox) continue;
                    Pastikan(c.Left >= 0 && c.Top >= 0
                        && c.Right <= c.Parent.ClientSize.Width + 1
                        && c.Bottom <= c.Parent.ClientSize.Height + 1,
                        "Kontrol keluar batas induk: " + c.Name + " (" + c.Text + ")");
                }

                PictureBox panelWindow = SemuaKontrol(form).OfType<PictureBox>().Single(p => p.Name == "PanelWindow");
                PictureBox panelViewport = SemuaKontrol(form).OfType<PictureBox>().Single(p => p.Name == "PanelViewport");
                Label ringkasan = SemuaKontrol(form).OfType<Label>().Single(l => l.Name == "RingkasanClip");
                Label koordWindow = SemuaKontrol(form).OfType<Label>().Single(l => l.Name == "KoordinatWindow");
                Label koordViewport = SemuaKontrol(form).OfType<Label>().Single(l => l.Name == "KoordinatViewport");
                Button btnGaris = SemuaKontrol(form).OfType<Button>().Single(b => b.Name == "TombolGaris");
                Button btnWindow = SemuaKontrol(form).OfType<Button>().Single(b => b.Name == "TombolWindow");
                Button btnUndo = SemuaKontrol(form).OfType<Button>().Single(b => b.Name == "TombolUndo");
                Button btnClearWindow = SemuaKontrol(form).OfType<Button>().Single(b => b.Name == "TombolClearWindow");
                Button btnClearViewport = SemuaKontrol(form).OfType<Button>().Single(b => b.Name == "TombolClearViewport");
                CheckBox chkPersegi = SemuaKontrol(form).OfType<CheckBox>().Single(c => c.Name == "CekPersegi");

                // Pastikan auto-clip langsung aktif saat form dibuka (tanpa tombol Clip manual).
                Pastikan(!SemuaKontrol(form).OfType<Button>().Any(b => b.Text.Equals("Clip", StringComparison.OrdinalIgnoreCase)),
                    "Tidak boleh ada tombol Clip manual — clipping harus otomatis real-time.");
                Pastikan(ringkasan.Text.Contains("Tampil di Viewport:"), "Auto-clip awal wajib aktif.");
                SimpanForm(form, Path.Combine(folder, "01-tampilan-awal-auto-clip.png"));

                // Bersihkan lalu gambar beberapa garis (multi-line) langsung di frame Window.
                btnClearWindow.PerformClick();
                btnWindow.PerformClick();
                Seret(panelWindow, 112, 87, 328, 303); // Window kotak di tengah

                btnGaris.PerformClick();
                Seret(panelWindow, 55, 330, 380, 60);  // Garis 1: diagonal memotong window
                Seret(panelWindow, 60, 195, 385, 195); // Garis 2: horizontal memotong window
                Seret(panelWindow, 150, 130, 290, 260);// Garis 3: sepenuhnya di dalam window
                Seret(panelWindow, 55, 45, 370, 45);   // Garis 4: sepenuhnya di luar window (harus ditolak otomatis)

                PanggilMouse(panelWindow, "OnMouseMove", 220, 195, MouseButtons.None);
                Pastikan(koordWindow.Text.Contains("Koordinat Window"), "Label koordinat Window harus diperbarui.");
                Pastikan(ringkasan.Text.Contains("3 / 4 garis"), "Multi-line auto-clip harus menerima 3 dari 4 garis: " + ringkasan.Text);
                SimpanForm(form, Path.Combine(folder, "02-multi-line-auto-clip.png"));

                // Gambar ulang Viewport berbentuk persegi panjang langsung di frame Viewport -> langsung re-map otomatis!
                Seret(panelViewport, 76, 105, 364, 285);
                PanggilMouse(panelViewport, "OnMouseMove", 200, 180, MouseButtons.None);
                Pastikan(koordViewport.Text.Contains("Koordinat Viewport"), "Label koordinat Viewport harus diperbarui.");
                Pastikan(ringkasan.Text.Contains("3 / 4 garis"), "Viewport baru wajib langsung memetakan ulang 3 garis.");
                SimpanForm(form, Path.Combine(folder, "03-viewport-persegi-panjang.png"));

                // Aktifkan kunci persegi (1:1) lalu gambar Viewport persegi langsung di frame Viewport.
                chkPersegi.Checked = true;
                Seret(panelViewport, 94, 78, 355, 220);
                SimpanForm(form, Path.Combine(folder, "04-viewport-persegi-1-1.png"));

                // Ubah ukuran Window langsung -> hasil clipping & Viewport otomatis berubah real-time!
                btnWindow.PerformClick();
                Seret(panelWindow, 148, 123, 292, 267);
                SimpanForm(form, Path.Combine(folder, "05-ubah-window-auto-reclip.png"));

                // Uji Undo dan Clear Viewport tidak crash.
                btnUndo.PerformClick();
                Pastikan(ringkasan.Text.Contains("/ 3 garis"), "Undo garis harus mengurangi jumlah garis menjadi 3.");
                btnClearViewport.PerformClick();
                Pastikan(ringkasan.Text.Contains("Viewport belum digambar"), "Clear viewport harus menampilkan status bersih.");

                jumlah += 14;
                form.Close();
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            string folder = args.Length == 1
                ? args[0]
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Dokumentasi");
            Directory.CreateDirectory(folder);
            using (var laporan = new StreamWriter(Path.Combine(folder, "hasil-uji.txt")))
            {
                Console.SetOut(laporan);
                try
                {
                    UjiGeometri();
                    UjiGuiDanDokumentasi(folder);
                    Console.WriteLine("LULUS: " + jumlah + " kasus clipping Cohen-Sutherland, multi-line, normalisasi kotak, dan 5 screenshot GUI.");
                    return 0;
                }
                catch (Exception e)
                {
                    Console.WriteLine("GAGAL: " + e);
                    return 1;
                }
            }
        }
    }
}

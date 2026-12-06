using System;
using System.Collections.Generic;
using System.Drawing;

namespace Prak3
{
    internal struct Garis
    {
        public PointF Awal;
        public PointF Akhir;

        public Garis(PointF awal, PointF akhir)
        {
            Awal = awal;
            Akhir = akhir;
        }
    }

    internal struct HasilClipGaris
    {
        public Garis Asli;
        public bool Diterima;
        public Garis Potongan;
        public Garis DiViewport;
    }

    internal static class Clipping
    {
        private const int Kiri = 1;
        private const int Kanan = 2;
        private const int Atas = 4;
        private const int Bawah = 8;

        private static int Kode(double x, double y, RectangleF batas)
        {
            int kode = 0;
            if (x < batas.Left) kode |= Kiri;
            if (x > batas.Right) kode |= Kanan;
            if (y < batas.Top) kode |= Atas;
            if (y > batas.Bottom) kode |= Bawah;
            return kode;
        }

        private static bool Terhingga(float nilai)
        {
            return !float.IsNaN(nilai) && !float.IsInfinity(nilai);
        }

        private static float Clamp(float nilai, float min, float max)
        {
            return Math.Max(min, Math.Min(max, nilai));
        }

        private static void PeriksaBatas(RectangleF batas)
        {
            if (batas.Width <= 0 || batas.Height <= 0 || !Terhingga(batas.Left)
                || !Terhingga(batas.Top) || !Terhingga(batas.Right) || !Terhingga(batas.Bottom))
                throw new ArgumentException("Batas area harus terhingga dan memiliki luas positif.");
        }

        private static void PeriksaTitik(PointF titik)
        {
            if (!Terhingga(titik.X) || !Terhingga(titik.Y))
                throw new ArgumentException("Koordinat titik harus terhingga.");
        }

        internal static RectangleF NormalisasiKotak(PointF awal, PointF akhir, float batasKanvas, bool paksaPersegi)
        {
            if (batasKanvas <= 0 || !Terhingga(batasKanvas))
                throw new ArgumentOutOfRangeException("batasKanvas", "Batas kanvas harus positif.");

            float x1 = Clamp(awal.X, 0f, batasKanvas);
            float y1 = Clamp(awal.Y, 0f, batasKanvas);
            float x2 = Clamp(akhir.X, 0f, batasKanvas);
            float y2 = Clamp(akhir.Y, 0f, batasKanvas);

            if (paksaPersegi)
            {
                float dx = x2 - x1;
                float dy = y2 - y1;
                float arahX = dx >= 0 ? 1f : -1f;
                float arahY = dy >= 0 ? 1f : -1f;
                float ruangX = arahX > 0 ? batasKanvas - x1 : x1;
                float ruangY = arahY > 0 ? batasKanvas - y1 : y1;
                float sisi = Math.Min(Math.Max(Math.Abs(dx), Math.Abs(dy)), Math.Min(ruangX, ruangY));
                x2 = x1 + arahX * sisi;
                y2 = y1 + arahY * sisi;
            }

            return RectangleF.FromLTRB(
                Math.Min(x1, x2),
                Math.Min(y1, y2),
                Math.Max(x1, x2),
                Math.Max(y1, y2));
        }

        internal static bool CohenSutherland(RectangleF window, ref PointF awal, ref PointF akhir)
        {
            PeriksaBatas(window);
            PeriksaTitik(awal);
            PeriksaTitik(akhir);
            double x1 = awal.X, y1 = awal.Y, x2 = akhir.X, y2 = akhir.Y;

            while (true)
            {
                int kode1 = Kode(x1, y1, window);
                int kode2 = Kode(x2, y2, window);
                if ((kode1 | kode2) == 0)
                {
                    awal = new PointF((float)x1, (float)y1);
                    akhir = new PointF((float)x2, (float)y2);
                    return true;
                }
                if ((kode1 & kode2) != 0)
                    return false;

                int luar = kode1 != 0 ? kode1 : kode2;
                double x, y;
                if ((luar & Atas) != 0)
                {
                    y = window.Top;
                    x = x1 + (x2 - x1) * (y - y1) / (y2 - y1);
                }
                else if ((luar & Bawah) != 0)
                {
                    y = window.Bottom;
                    x = x1 + (x2 - x1) * (y - y1) / (y2 - y1);
                }
                else if ((luar & Kanan) != 0)
                {
                    x = window.Right;
                    y = y1 + (y2 - y1) * (x - x1) / (x2 - x1);
                }
                else
                {
                    x = window.Left;
                    y = y1 + (y2 - y1) * (x - x1) / (x2 - x1);
                }

                if (luar == kode1)
                {
                    x1 = x;
                    y1 = y;
                }
                else
                {
                    x2 = x;
                    y2 = y;
                }
            }
        }

        internal static PointF KeViewport(PointF titik, RectangleF window, RectangleF viewport)
        {
            PeriksaTitik(titik);
            PeriksaBatas(window);
            PeriksaBatas(viewport);
            double x = viewport.Left + (titik.X - window.Left) * (double)viewport.Width / window.Width;
            double y = viewport.Top + (titik.Y - window.Top) * (double)viewport.Height / window.Height;
            return new PointF((float)x, (float)y);
        }

        internal static List<HasilClipGaris> PotongSemua(RectangleF window, RectangleF viewport, IReadOnlyList<Garis> daftarGaris)
        {
            PeriksaBatas(window);
            bool viewportValid = viewport.Width > 0 && viewport.Height > 0
                && Terhingga(viewport.Left) && Terhingga(viewport.Top)
                && Terhingga(viewport.Right) && Terhingga(viewport.Bottom);

            var hasil = new List<HasilClipGaris>(daftarGaris.Count);
            for (int i = 0; i < daftarGaris.Count; i++)
            {
                Garis g = daftarGaris[i];
                PointF a = g.Awal;
                PointF b = g.Akhir;
                bool diterima = CohenSutherland(window, ref a, ref b);
                Garis potongan = diterima ? new Garis(a, b) : default(Garis);
                Garis diViewport = diterima && viewportValid
                    ? new Garis(KeViewport(a, window, viewport), KeViewport(b, window, viewport))
                    : default(Garis);

                hasil.Add(new HasilClipGaris
                {
                    Asli = g,
                    Diterima = diterima,
                    Potongan = potongan,
                    DiViewport = diViewport
                });
            }
            return hasil;
        }
    }
}

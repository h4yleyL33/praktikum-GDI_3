using System;

namespace praktikum3
{
    // Algoritma Cohen-Sutherland (modul 3.3). Mengembalikan hasil potong segmen.
    internal enum Hasil { Diterima, Ditolak, Terpotong }

    internal struct Potongan
    {
        public Hasil Hasil;
        public Titik A;
        public Titik B;

        public Potongan(Hasil hasil, Titik a, Titik b)
        {
            Hasil = hasil; A = a; B = b;
        }
    }

    internal struct Titik
    {
        public double X;
        public double Y;

        public Titik(double x, double y) { X = x; Y = y; }
    }

    internal static class Clipping
    {
        // Empat bit region: kiri=1, kanan=2, bawah=4, atas=8.
        private const int Kiri = 1;
        private const int Kanan = 2;
        private const int Bawah = 4;
        private const int Atas = 8;

        internal static int Kode(double x, double y, double xmin, double ymin, double xmax, double ymax)
        {
            int kode = 0;
            if (x < xmin) kode |= Kiri; else if (x > xmax) kode |= Kanan;
            if (y < ymin) kode |= Bawah; else if (y > ymax) kode |= Atas;
            return kode;
        }

        // Potong segmen p0-p1 terhadap window (xmin,ymin)-(xmax,ymax).
        internal static Potongan Potong(Titik p0, Titik p1,
            double xmin, double ymin, double xmax, double ymax)
        {
            double x0 = p0.X, y0 = p0.Y, x1 = p1.X, y1 = p1.Y;
            int kode0 = Kode(x0, y0, xmin, ymin, xmax, ymax);
            int kode1 = Kode(x1, y1, xmin, ymin, xmax, ymax);

            while (true)
            {
                if ((kode0 | kode1) == 0)
                {
                    bool berubah = x0 != p0.X || y0 != p0.Y || x1 != p1.X || y1 != p1.Y;
                    return new Potongan(berubah ? Hasil.Terpotong : Hasil.Diterima,
                        new Titik(x0, y0), new Titik(x1, y1));
                }
                if ((kode0 & kode1) != 0)
                    return new Potongan(Hasil.Ditolak, p0, p1);

                int kode = kode0 != 0 ? kode0 : kode1;
                double x, y;
                if ((kode & Atas) != 0)
                {
                    x = x0 + (x1 - x0) * (ymax - y0) / (y1 - y0);
                    y = ymax;
                }
                else if ((kode & Bawah) != 0)
                {
                    x = x0 + (x1 - x0) * (ymin - y0) / (y1 - y0);
                    y = ymin;
                }
                else if ((kode & Kanan) != 0)
                {
                    y = y0 + (y1 - y0) * (xmax - x0) / (x1 - x0);
                    x = xmax;
                }
                else
                {
                    y = y0 + (y1 - y0) * (xmin - x0) / (x1 - x0);
                    x = xmin;
                }

                if (kode == kode0) { x0 = x; y0 = y; kode0 = Kode(x0, y0, xmin, ymin, xmax, ymax); }
                else { x1 = x; y1 = y; kode1 = Kode(x1, y1, xmin, ymin, xmax, ymax); }
            }
        }
    }
}
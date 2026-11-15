using System;

namespace praktikum3
{
    // Pemetaan window (dunia nyata) ke viewport (alat), modul 3.2.
    internal static class Windowing
    {
        internal static Titik Petakan(Titik p,
            double xwmin, double ywmin, double xwmax, double ywmax,
            double xvmin, double yvmin, double xvmax, double yvmax)
        {
            double xv = xvmin + (p.X - xwmin) * (xvmax - xvmin) / (xwmax - xwmin);
            double yv = yvmin + (p.Y - ywmin) * (yvmax - yvmin) / (ywmax - ywmin);
            return new Titik(xv, yv);
        }
    }
}
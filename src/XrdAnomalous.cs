using System;

namespace Xplore
{
    // Cromer-Liberman anomalous scattering factors f' and f'', with the
    // Kissel & Pratt corrections, ported from Gemmi (src/fprime.cpp, MPL-2.0).
    // This Source Code Form is subject to the terms of the Mozilla Public
    // License, v. 2.0. If a copy of the MPL was not distributed with this
    // file, You can obtain one at https://mozilla.org/MPL/2.0/.
    internal static class AnomalousFactors
    {
        private const double FinePi = 3.47116243;
        private const double FscInv = 137.036;
        private const double Au = 28002200.0;
        private const double Kev2Ry = 0.02721;
        private const double FourPi = 12.566370614359172;

        private static readonly double[] LnXnrdat =
        {
            4.382026634673881, 3.2846635654062037, 2.186051276738094,
            1.0986122886681098, 0.0
        };

        private struct Gaus
        {
            public double Xsb;
            public double Bena;
            public double Energa;
            public double Xsedga;
        }

        private struct Point
        {
            public double X;
            public double Y;
        }

        public static double EnergyFromWavelength(double wavelengthAngstrom)
        {
            if (wavelengthAngstrom <= 0.0) return 0.0;
            return 12398.41984332 / wavelengthAngstrom;
        }

        public static void Get(int z, double energyEv, out double fp, out double fpp)
        {
            fp = 0.0;
            fpp = 0.0;
            if (z < 3 || z > 92) return;
            if (double.IsNaN(energyEv) || double.IsInfinity(energyEv) || energyEv <= 0.0)
            {
                throw new ArgumentOutOfRangeException("energyEv", L.T("Energy must be finite and greater than 0."));
            }

            int start = AnomalousData.OrbitalStart[z - 3];
            int end = AnomalousData.OrbitalStart[z - 2];
            int norb = end - start;
            double f1, f2;
            Cromer(z, energyEv, norb, start, out f1, out f2);
            fp = f1 + AnomalousData.KpCorMinusRelCor[z - 1];
            fpp = f2;
            if (double.IsNaN(fp) || double.IsInfinity(fp) ||
                double.IsNaN(fpp) || double.IsInfinity(fpp))
            {
                throw new InvalidOperationException(L.F(
                    "Anomalous scattering factors are not finite at {0} eV.", energyEv));
            }
        }

        private static void Cromer(int z, double energyEv, int norb, int orbStart, out double f1, out double f2)
        {
            double energyKev = 0.001 * energyEv;
            if (double.IsNaN(energyKev) || double.IsInfinity(energyKev) || energyKev <= 0.0)
            {
                throw new ArgumentOutOfRangeException("energyEv",
                    L.T("Energy cannot be represented as a positive finite keV value."));
            }
            double lne = Math.Log(energyKev);
            Gaus g = new Gaus();
            g.Energa = energyKev / Kev2Ry;
            f1 = 0.0;
            f2 = 0.0;
            Point[] lndata = new Point[16];

            for (int i = 0; i < norb; ++i)
            {
                int oi = orbStart + i;
                int nparm = AnomalousData.Nparm[oi];
                int xnrgBase = oi * 6;
                int xscBase = oi * 11;
                g.Xsb = 0.0;
                g.Bena = AnomalousData.Binden[oi] / Kev2Ry;
                if (nparm < 1) continue;
                if (nparm > 11) nparm = 11;

                for (int j = 0; j < 5 && j < nparm; ++j) lndata[j].X = LnXnrdat[j];
                for (int j = 5; j < nparm; ++j) lndata[j].X = Math.Log(AnomalousData.Xnrg[xnrgBase + (j - 5)]);
                for (int j = 0; j < nparm; ++j)
                {
                    double v = AnomalousData.Xsc[xscBase + j];
                    lndata[j].Y = v > 1e-9 ? Math.Log(v) : 0.0;
                }
                SortPoints(lndata, nparm);

                double f1orb = 0.0;
                double f1corr = 0.0;
                double f2orb = 0.0;
                if (g.Bena <= g.Energa)
                {
                    int i0 = 0;
                    while (i0 < nparm && Math.Abs(lndata[i0].Y) < 1e-9) ++i0;
                    int inxs = nparm - i0;
                    double akn = inxs >= 3 ? Aknint(lne, inxs, lndata, i0) : 0.0;
                    g.Xsb = Math.Exp(akn) / Au;
                    f2orb = g.Energa * FscInv * g.Xsb / FourPi;
                    double var = g.Energa - g.Bena;
                    if (Math.Abs(var) <= 1e-9) var = 1.0;
                    f1corr = -FinePi * g.Xsb * g.Energa * Math.Log((g.Energa + g.Bena) / var);
                }

                double[] xsInt = new double[5];
                for (int j = 5; j < 10; ++j) xsInt[j - 5] = AnomalousData.Xsc[xscBase + j] / Au;

                if (g.Bena > g.Energa && nparm == 11)
                {
                    g.Xsedga = AnomalousData.Xsc[xscBase + 10] / Au;
                    f1orb = Gauss(3, xsInt, g);
                    double ratio = (-g.Bena + g.Energa) / (-g.Bena - g.Energa);
                    if (ratio > 0.0)
                    {
                        f1corr = g.Xsedga * FinePi * g.Bena * g.Bena * Math.Log(ratio) / g.Energa;
                    }
                }
                else if (nparm == 11)
                {
                    f1orb = Gauss(0, xsInt, g);
                }
                else if (nparm == 10 && z >= 79 && i == 0)
                {
                    f1orb = Gauss(1, xsInt, g);
                }
                else
                {
                    f1orb = Gauss(2, xsInt, g);
                }

                f1 += 2.0 * FinePi * f1orb + f1corr;
                f2 += f2orb;
            }
        }

        private static double Gauss(int kind, double[] xs, Gaus g)
        {
            return 0.11846344252810 * Sigma(kind, 0.04691007703067, xs[0], g) +
                   0.23931433524968 * Sigma(kind, 0.23076534494716, xs[1], g) +
                   0.28444444444444 * Sigma(kind, 0.5, xs[2], g) +
                   0.23931433524968 * Sigma(kind, 0.76923465505284, xs[3], g) +
                   0.11846344252810 * Sigma(kind, 0.95308992296933, xs[4], g);
        }

        private static double Sigma(int kind, double x, double xsInt, Gaus g)
        {
            switch (kind)
            {
                case 0:
                {
                    double s = xsInt * g.Bena / (x * x);
                    double dProd = g.Energa * x * g.Energa * x - g.Bena * g.Bena;
                    if (Math.Abs(dProd) < 1e-30) return s;
                    return g.Bena * (s * g.Bena - g.Xsb * g.Energa * g.Energa) / dProd;
                }
                case 1:
                    return g.Bena * g.Bena * g.Bena * 0.5 * xsInt /
                           (x * Math.Sqrt(x) * (g.Energa * g.Energa * x - g.Bena * g.Bena));
                case 2:
                {
                    if (Math.Abs(x) < 1e-18 || g.Energa < 1e-18) return 0.0;
                    if (Math.Abs(xsInt - g.Xsb) < 1e-18) return -2.0 * xsInt * g.Bena / (x * x * x);
                    double denom = x * x * x * g.Energa * g.Energa - g.Bena * g.Bena / x;
                    if (Math.Abs(denom) < 1e-5)
                    {
                        double e = g.Energa * 1.001;
                        denom = x * x * x * e * e - g.Bena * g.Bena / x;
                    }
                    double bx = g.Bena / x;
                    return 2.0 * (xsInt * (bx * bx * bx) / x - g.Bena * g.Xsb * g.Energa * g.Energa) / denom;
                }
                default:
                {
                    double x2 = x * x;
                    return g.Bena * g.Bena * g.Bena * (xsInt - g.Xsedga * x2) /
                           (x2 * (x2 * g.Energa * g.Energa - g.Bena * g.Bena));
                }
            }
        }

        private static double Aknint(double x, int n, Point[] data, int offset)
        {
            if (n < 3) return 0.0;
            int k = 1;
            while (k < n - 2 && (data[offset + 1].X > data[offset].X
                    ? data[offset + k].X < x
                    : data[offset + k].X > x))
            {
                ++k;
            }
            double[] a = new double[3];
            double[] b = new double[3];
            for (int i = 0; i < 3; ++i)
            {
                a[i] = data[offset + k + i - 1].Y;
                b[i] = data[offset + k + i - 1].X - x;
            }
            for (int j = 0; j < 2; ++j)
            {
                a[j + 1] = (a[0] * b[j + 1] - a[j + 1] * b[0]) / (b[j + 1] - b[0]);
            }
            return (a[1] * b[2] - a[2] * b[1]) / (b[2] - b[1]);
        }

        private static void SortPoints(Point[] data, int count)
        {
            for (int i = 1; i < count; ++i)
            {
                Point current = data[i];
                int j = i - 1;
                while (j >= 0 && data[j].X > current.X)
                {
                    data[j + 1] = data[j];
                    --j;
                }
                data[j + 1] = current;
            }
        }
    }
}

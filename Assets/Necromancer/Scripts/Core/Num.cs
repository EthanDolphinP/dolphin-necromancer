using System;

namespace Necro
{
    /// <summary>Formats big doubles: 950, 1.2K, 3.4M ... then scientific. Endless scaling overflows int/float fast.</summary>
    public static class Num
    {
        static readonly string[] Suffix = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        public static string F(double v)
        {
            if (double.IsNaN(v)) return "NaN";
            if (double.IsInfinity(v)) return v > 0 ? "inf" : "-inf";
            bool neg = v < 0;
            v = Math.Abs(v);
            string s;
            if (v < 1000)
            {
                s = (v < 10 && Math.Abs(v - Math.Round(v)) > 0.05) ? v.ToString("0.#") : Math.Round(v).ToString("0");
            }
            else
            {
                int e = (int)Math.Floor(Math.Log10(v) / 3.0);
                s = e < Suffix.Length ? (v / Math.Pow(1000, e)).ToString("0.##") + Suffix[e] : v.ToString("0.00e0");
            }
            return neg ? "-" + s : s;
        }

        public static string Pct(double v) => v.ToString("0.#") + "%";
    }
}

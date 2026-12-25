using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SoundLab
{
    static class Program
    {
        static string F(double v, string f = "0.0") { return v.ToString(f, CultureInfo.InvariantCulture); }

        /// <summary>The numbers that tell a real engine from a synthetic one.</summary>
        public static string Describe(string name, float[] d, int sr, double rpm, bool loop)
        {
            double cycle = 0;
            if (rpm > 0) { cycle = 120.0 / rpm * sr; cycle = Dsp.FindCycle(d, cycle, 0.06); rpm = 120.0 * sr / cycle; }
            double[] c, t = Dsp.Thirds(d, sr, loop, out c);
            string s = name + ": " + F(d.Length / (double)sr, "0.00") + " s @" + sr + ", peak " + F(Dsp.Db(Dsp.Peak(d))) + " dB, rms " + F(Dsp.Db(Dsp.Rms(d))) + ", crest " + F(Dsp.Db(Dsp.Peak(d) / Dsp.Rms(d))) + ", loudness " + F(Dsp.Loudness(d, sr)) + (rpm > 0 ? ", " + F(rpm, "0") + " rpm" : "") + "\n   thirds";
            for (int i = 0; i < c.Length; i++) s += " " + (c[i] < 1000 ? F(c[i], "0") : F(c[i] / 1000, "0.#") + "k") + ":" + F(t[i], "0");
            if (cycle > 0)
            {
                double[] rc, r = Dsp.Repeats(d, sr, cycle, loop, out rc);
                s += "\n   repeats";
                for (int i = 0; i < rc.Length; i++) s += " " + (rc[i] < 1000 ? F(rc[i], "0") : F(rc[i] / 1000, "0.#") + "k") + ":" + F(r[i], "0");
            }
            return s;
        }

        static double RpmOf(string file)
        {
            string digits = "";
            foreach (string part in Path.GetFileNameWithoutExtension(file).Split('_', '(', ' ')) { int v; if (int.TryParse(part, out v) && v >= 500 && v <= 9000) digits = part; }
            return digits == "" ? 0 : double.Parse(digits, CultureInfo.InvariantCulture);
        }

        static int Main(string[] a)
        {
            if (a.Length == 0) { Console.WriteLine("SoundLab ref <outdir> <seconds> file.wav[@rpm] ..."); return 1; }
            var clock = System.Diagnostics.Stopwatch.StartNew();
            switch (a[0])
            {
                case "ref":
                {
                    double sec = double.Parse(a[2], CultureInfo.InvariantCulture);
                    var outs = new string[a.Length];
                    System.Threading.Tasks.Parallel.For(3, a.Length, i =>
                    {
                        string file = a[i]; double rpm = -1;
                        int at = file.LastIndexOf('@');
                        if (at > 3) { rpm = double.Parse(file.Substring(at + 1), CultureInfo.InvariantCulture); file = file.Substring(0, at); }
                        if (rpm < 0) rpm = RpmOf(file);
                        int sr; float[] d = Wav.Read(file, out sr);
                        string name = Path.GetFileName(Path.GetDirectoryName(file)) + "_" + Path.GetFileNameWithoutExtension(file);
                        outs[i] = Describe(name, d, sr, rpm, false);
                        Picture.Spectrogram(Path.Combine(a[1], name + ".png"), d, sr, 480, 300, sec);
                    });
                    foreach (string s in outs) if (s != null) Console.WriteLine(s);
                    break;
                }
                default:
                    return Lab.Run(a);
            }
            Console.WriteLine("(" + F(clock.Elapsed.TotalSeconds) + " s)");
            return 0;
        }
    }

    static partial class Lab
    {
        static partial void Extra(string[] a, ref int code);
        public static int Run(string[] a) { int code = 1; Extra(a, ref code); if (code == 1) Console.WriteLine("unknown command " + a[0]); return code; }
    }
}

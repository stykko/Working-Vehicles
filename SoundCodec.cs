using System;
using System.Collections.Generic;
using System.IO;

namespace WorkingVehicles
{
    /// <summary>One sound of the bank, still packed.</summary>
    internal sealed class PackedSound
    {
        public string name;
        public int rate, samples;
        public bool loop;
        public float gain;            // how loud it is meant to be (the samples themselves are stored near full scale)
        public float rpm;             // engine loops: the engine speed it was made at...
        public int cycles;            // ...and how many whole engine cycles (two turns) it holds
        public int shift;
        public byte[] data;
    }

    /// <summary>
    /// The mod's sounds (sounds.bin, made by tools\SoundLab: nothing recorded, no game files). Packed without the noise nobody hears:
    /// each sample is guessed from the ones before it and only the small difference is written (Rice codes). Plain C#: no Unity in here,
    /// so it can run in a background thread and the lab uses this same file.
    /// </summary>
    internal static class SoundCodec
    {
        public const int Magic = 0x31535657;      // "WVS1"
        public const int Block = 512, Escape = 20, RawBits = 20;

        public static List<PackedSound> ReadBank(Stream s)
        {
            var l = new List<PackedSound>();
            using (var r = new BinaryReader(s))
            {
                if (r.ReadInt32() != Magic) throw new InvalidDataException("not a sound bank");
                int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    var p = new PackedSound { name = r.ReadString(), rate = r.ReadInt32(), samples = r.ReadInt32(), loop = r.ReadBoolean(), gain = r.ReadSingle(), rpm = r.ReadSingle(), cycles = r.ReadInt32(), shift = r.ReadByte() };
                    p.data = r.ReadBytes(r.ReadInt32());
                    l.Add(p);
                }
            }
            return l;
        }

        public static float[] Unpack(PackedSound p)
        {
            var o = new float[p.samples];
            byte[] d = p.data;
            float scale = (1 << p.shift) / 32768f;
            int pos = 0, a = 0, b = 0, c = 0;     // the last three samples
            for (int at = 0; at < p.samples; at += Block)
            {
                int order = Bits(d, ref pos, 2), k = Bits(d, ref pos, 4), end = Math.Min(p.samples, at + Block);
                for (int i = at; i < end; i++)
                {
                    int q = 0;
                    while (q < Escape && (d[pos >> 3] >> (7 - (pos & 7)) & 1) == 0) { q++; pos++; }
                    int z;
                    if (q == Escape) z = Bits(d, ref pos, RawBits);
                    else { pos++; z = (q << k) | (k > 0 ? Bits(d, ref pos, k) : 0); }
                    int e = (z >> 1) ^ -(z & 1);
                    int v = e + (order == 0 ? 0 : order == 1 ? a : order == 2 ? 2 * a - b : 3 * a - 3 * b + c);
                    c = b; b = a; a = v;
                    o[i] = v * scale;
                }
            }
            return o;
        }

        static int Bits(byte[] d, ref int pos, int n)
        {
            int v = 0;
            while (n > 0)
            {
                int room = 8 - (pos & 7), take = Math.Min(room, n);
                v = (v << take) | (d[pos >> 3] >> (room - take) & ((1 << take) - 1));
                pos += take; n -= take;
            }
            return v;
        }
    }
}

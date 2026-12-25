using System;
using System.Collections.Generic;
using static System.Math;

/// <summary>What the tools have to know of the car they work on: its pieces, where its wheels and hinges are, who paints it.</summary>
sealed class Car
{
    public static Car Now;
    public string File; public Dictionary<string, Pc> Low; public Dictionary<string, Mesh3> Loose; public Action Build; public Action<Dictionary<string, Pc>, string> Art; public V3 SteerAt;
    public double AxF, AxR, HubY, XF, XR, HalfW = 0.95, HalfL = 2.75, MidZ = 0; public double[] FrontHalf, RearHalf; public V3[] Eyes; public bool Doors = true; public int Cabin = 3;      // Cabin: which dark patch the second side of the cabin's sheets has
    /// <summary>Pieces modelled round a point of their own, and where each of them stands (null: only the four wheels of a car). The phases of a track lie in one place: only the first is drawn.</summary>
    public Dictionary<string, V3[]> At; public int AtlasW = 2048, AtlasH = 1024; public double Shift = 0.36;
    public double[] Seats = { -0.95, -0.35, 0.10 };      // where to look for slits inside, along the car
    /// <summary>How a piece stands when it is open; null = it does not move.</summary>
    public Func<string, Func<V3, V3>> Open;

    /// <summary>A turn around an axis through a point.</summary>
    public static Func<V3, V3> Turn(V3 at, V3 axis, double deg) { V3 k = axis.Unit; double a = deg * PI / 180, c = Cos(a), s = Sin(a); return v => { V3 p = v - at; return at + p * c + V3.Cross(k, p) * s + k * (V3.Dot(k, p) * (1 - c)); }; }

    public static Car Get(string name)
    {
        if (name == "cad")
        {
            Cad.Fine = false; return new Car
            {
                File = "cadwell_lore", Low = Cad.Low, Loose = Cad.Loose, Build = Cad.BuildLow, Art = CadArt.Run, SteerAt = Cad.SteerAt, AxF = Cad.AxF, AxR = Cad.AxR, HubY = Cad.HubY + 0.008, XF = 0.826, XR = 0.824, FrontHalf = new[] { 0.821, 0.634 }, RearHalf = new[] { 0.702, 0.600 },
                Eyes = new[] { new V3(-0.395, 1.175, -0.135), new V3(0.395, 1.175, -0.135), new V3(-0.30, 1.10, 0.0), new V3(0.30, 1.10, 0.0), new V3(0, 1.15, -0.05), new V3(-0.395, 0.95, -0.72), new V3(0.395, 1.05, -0.72) },
                Open = n =>
                {
                    if (n == "doorR" || n == "doorL" || n.StartsWith("glass_door")) { double s = n.EndsWith("R") ? 1 : -1, an = -62 * PI / 180 * s, ca = Cos(an), sa = Sin(an), hx = 0.862 * s, hz = 0.585; return v => { double x = v.x - hx, z = v.z - hz; return new V3(hx + x * ca - z * sa, v.y, hz + x * sa + z * ca); }; }
                    double deg = n == "hood" ? -52 : n == "trunk" ? 58 : n == "glove" ? -40 : n == "fuel" ? 100 : 0; if (deg == 0) return null; double a = deg * PI / 180, c = Cos(a), q = Sin(a), oz = n == "hood" ? 0.68 : n == "trunk" ? -1.70 : n == "glove" ? (0.900 - 0.36) / 1.15 : (-3.033 - 0.36) / 1.15, oy = n == "hood" ? 0.90 : n == "trunk" ? 0.93 : n == "glove" ? 0.714 / 1.15 : 0.453 / 1.15;
                    return v => new V3(v.x, oy + (v.y - oy) * c - (v.z - oz) * q, oz + (v.y - oy) * q + (v.z - oz) * c);
                }
            };
        }
        if (name == "olds")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "olds_lore", Low = Olds.Low, Loose = Olds.Loose, Build = Olds.BuildLow, Art = OldsArt.Run, SteerAt = Olds.SteerAt, AxF = Olds.AxF, AxR = Olds.AxR, HubY = Olds.HubY, XF = Olds.HubX, XR = Olds.HubX, HalfW = 0.94, HalfL = 2.66, MidZ = -0.32, FrontHalf = new[] { 0.796, 0.713 }, RearHalf = new[] { 0.786, 0.685 }, Doors = false, Cabin = 1, Seats = new[] { -1.0, -0.15, 0.20 },
                Eyes = new[] { new V3(-0.385, 1.235, -0.115), new V3(0.385, 1.235, -0.115), new V3(-0.30, 1.15, 0.0), new V3(0.30, 1.15, 0.0), new V3(0, 1.20, -0.05), new V3(-0.385, 1.18, -1.02), new V3(0.385, 1.18, -1.02), new V3(0, 1.10, -0.95) },
                Open = n => n == "hood" ? Turn(new V3(0, 0.945, 0.895), ax, -48) : n == "trunk" ? Turn(new V3(0, 0.955, -1.735), ax, 55) : n == "glove" ? Turn(new V3(0, 0.822, 0.476), ax, -60) : n == "fuel" ? Turn(new V3(-0.900, 0.87, -1.832), new V3(0.36, 1, 0), 105) : null
            };
        }
        if (name == "men")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "men_lore", Low = Men.Low, Loose = Men.Loose, Build = Men.BuildLow, Art = MenArt.Run, SteerAt = Men.SteerAt, AxF = Men.AxF, AxR = Men.AxR, HubY = Men.HubY, XF = Men.HubX, XR = Men.HubX, HalfW = 0.92, HalfL = 2.66, MidZ = -0.11, FrontHalf = new[] { 0.796, 0.713 }, RearHalf = new[] { 0.786, 0.685 }, Doors = false, Cabin = 1, Seats = new[] { -1.0, -0.15, 0.20 },
                Eyes = new[] { new V3(-0.385, 1.195, -0.115), new V3(0.385, 1.195, -0.115), new V3(-0.30, 1.12, 0.0), new V3(0.30, 1.12, 0.0), new V3(0, 1.16, -0.05), new V3(-0.385, 1.14, -1.00), new V3(0.385, 1.14, -1.00), new V3(0, 1.08, -0.95) },
                Open = n => n == "hood" ? Turn(new V3(0, 0.945, 0.880), ax, -48) : n == "trunk" ? Turn(new V3(0, 0.955, -1.790), ax, 55) : n == "glove" ? Turn(new V3(0, 0.780, 0.470), ax, -60) : n == "fuel" ? Turn(new V3(0.866, 0.89, -1.522), new V3(-0.36, 1, 0), -105) : null
            };
        }
        if (name == "gal")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "gal_lore", Low = Gal.Low, Loose = Gal.Loose, Build = Gal.BuildLow, Art = GalArt.Run, SteerAt = Gal.SteerAt, AxF = Gal.AxF, AxR = Gal.AxR, HubY = Gal.HubY, XF = Gal.HubX, XR = Gal.HubX, HalfW = 0.99, HalfL = 2.66, MidZ = -0.32, FrontHalf = new[] { 0.812, 0.747 }, RearHalf = new[] { 0.701, 0.651 }, Doors = false, Cabin = 4, Seats = new[] { -1.0, -0.15, 0.20 },
                Eyes = new[] { new V3(-0.385, 1.245, -0.115), new V3(0.385, 1.245, -0.115), new V3(-0.30, 1.17, 0.0), new V3(0.30, 1.17, 0.0), new V3(0, 1.22, -0.05), new V3(-0.385, 1.20, -0.98), new V3(0.385, 1.20, -0.98), new V3(0, 1.12, -0.92) },
                Open = n => n == "hood" ? Turn(new V3(0, 0.985, 0.845), ax, -48) : n == "trunk" ? Turn(new V3(0, 1.030, -1.745), ax, 55) : n == "glove" ? Turn(new V3(0, 0.866, 0.462), ax, -60) : n == "fuel" ? Turn(new V3(0, Gal.FlapY0, -2.834), ax, -78) : null
            };
        }
        if (name == "drt")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "drt_lore", Low = Drt.Low, Loose = Drt.Loose, Build = Drt.BuildLow, Art = DrtArt.Run, SteerAt = Drt.SteerAt, AxF = Drt.AxF, AxR = Drt.AxR, HubY = Drt.HubY, XF = Drt.HubX, XR = Drt.HubX, HalfW = 0.90, HalfL = 2.50, MidZ = -0.20, FrontHalf = new[] { 0.795, 0.735 }, RearHalf = new[] { 0.630, 0.595 }, Doors = false, Cabin = 1, Seats = new[] { -1.0, -0.15, 0.20 },
                Eyes = new[] { new V3(-0.350, 1.185, -0.130), new V3(0.350, 1.185, -0.130), new V3(-0.28, 1.12, 0.0), new V3(0.28, 1.12, 0.0), new V3(0, 1.16, -0.05), new V3(-0.340, 1.13, -0.92), new V3(0.340, 1.13, -0.92), new V3(0, 1.06, -0.86) },
                Open = n => n == "hood" ? Turn(new V3(0, 0.945, 0.790), ax, -48) : n == "trunk" ? Turn(new V3(0, 0.950, -1.600), ax, 55) : n == "glove" ? Turn(new V3(0, 0.875, 0.410), ax, -60) : n == "fuel" ? Turn(Drt.FuelAt + new V3(-0.006, 0, 0.047), new V3(0, 1, 0), 100) : null
            };
        }
        if (name == "gone")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "gone_lore", Low = G1.Low, Loose = G1.Loose, Build = G1.BuildLow, Art = G1Art.Run, SteerAt = G1.SteerAt, AxF = G1.AxF, AxR = G1.AxR, HubY = G1.HubY, XF = G1.HubX, XR = G1.HubX, HalfW = 0.97, HalfL = 2.42, MidZ = -0.11, FrontHalf = new[] { 0.548, 0.500 }, RearHalf = new[] { 0.345, 0.335 }, Doors = false, Cabin = 1, Seats = new[] { -0.05, 0.20 }, Shift = 0.20,
                Eyes = new[] { new V3(-0.36, 1.50, -0.02), new V3(0.36, 1.50, -0.02), new V3(-0.30, 1.42, 0.08), new V3(0.30, 1.42, 0.08), new V3(0, 1.45, 0.02), new V3(-0.36, 1.20, 0.10), new V3(0.36, 1.20, 0.10) },
                Open = n => n == "hood" ? Turn(G1.HoodHinge, ax, -48) : n == "trunk" ? Turn(G1.GateHinge, ax, -90) : n == "glove" ? Turn(G1.GloveHinge, ax, -60) : n == "fuel" ? Turn(G1.FuelAt, new V3(0, 1, 0), 70) : null
            };
        }
        if (name == "gus")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "gustav_lore", Low = Gus.Low, Loose = Gus.Loose, Build = Gus.BuildLow, Art = GusArt.Run, SteerAt = Gus.SteerAt, AxF = Gus.AxF, AxR = Gus.AxR, HubY = Gus.HubY, XF = Gus.HubF, XR = Gus.HubR, HalfW = 1.00, HalfL = 2.50, MidZ = -0.20, FrontHalf = new[] { 0.633, 0.581 }, RearHalf = new[] { 0.393, 0.389 }, Doors = false, Cabin = 1, Seats = new[] { -0.05, 0.20 }, Shift = 0.20,
                Eyes = new[] { new V3(-0.36, 1.50, -0.02), new V3(0.36, 1.50, -0.02), new V3(-0.30, 1.42, 0.08), new V3(0.30, 1.42, 0.08), new V3(0, 1.45, 0.02), new V3(-0.36, 1.20, 0.10), new V3(0.36, 1.20, 0.10) },
                Open = n => n == "hood" ? Turn(Gus.HoodHinge, ax, -48) : n == "trunk" ? Turn(Gus.GateHinge, ax, -90) : n == "glove" ? Turn(Gus.GloveHinge, ax, -60) : n == "fuel" ? Turn(Gus.FuelAt, new V3(0, 1, 0), 70) : null
            };
        }
        if (name == "wag")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "wag_lore", Low = Wag.Low, Loose = Wag.Loose, Build = Wag.BuildLow, Art = WagArt.Run, SteerAt = Wag.SteerAt, AxF = Wag.AxF, AxR = Wag.AxR, HubY = Wag.HubY, XF = Wag.HubX, XR = Wag.HubX, HalfW = 0.92, HalfL = 2.50, MidZ = -0.21, FrontHalf = new[] { 0.796, 0.713 }, RearHalf = new[] { 0.786, 0.685 }, Doors = false, Cabin = 1, Seats = new[] { -1.0, -0.20, 0.12 },
                Eyes = new[] { new V3(-0.385, 1.195, -0.170), new V3(0.385, 1.195, -0.170), new V3(-0.30, 1.12, -0.06), new V3(0.30, 1.12, -0.06), new V3(0, 1.16, -0.10), new V3(-0.360, 1.14, -0.90), new V3(0.360, 1.14, -0.90), new V3(0, 1.08, -0.85), new V3(0, 1.05, -1.75) },
                Open = n => n == "hood" ? Turn(Wag.HoodHinge, ax, -48) : n == "trunk" || n == "glass_rear" ? Turn(Wag.HatchHinge, ax, 62) : n == "glove" ? Turn(Wag.GloveHinge, ax, -60) : n == "fuel" ? Turn(Wag.FuelHinge, new V3(0, 1, 0), -100) : null
            };
        }
        if (name == "bird")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "bird_lore", Low = Bird.Low, Loose = Bird.Loose, Build = Bird.BuildLow, Art = BirdArt.Run, SteerAt = Bird.SteerAt, AxF = Bird.AxF, AxR = Bird.AxR, HubY = Bird.HubY, XF = Bird.HubX, XR = Bird.HubX, HalfW = 0.95, HalfL = 2.55, MidZ = 0.02, FrontHalf = new[] { 0.832, 0.592 }, RearHalf = new[] { 0.806, 0.646 }, Doors = false, Cabin = 1, Seats = new[] { -0.90, -0.20, 0.10 },
                Eyes = new[] { new V3(-0.360, 1.095, -0.150), new V3(0.360, 1.095, -0.150), new V3(-0.28, 1.03, -0.03), new V3(0.28, 1.03, -0.03), new V3(0, 1.07, -0.08), new V3(-0.300, 1.05, -0.78), new V3(0.300, 1.05, -0.78), new V3(0, 0.99, -0.70), new V3(0, 1.05, -1.00) },
                Open = n => n == "hood" ? Turn(Bird.HoodHinge, ax, -48) : n == "trunk" ? Turn(Bird.TrunkHinge, ax, 55) : n == "glove" ? Turn(Bird.GloveHinge, ax, -60) : n == "fuel" ? Turn(Bird.FuelHinge, new V3(0, 1, 0), -100) : null
            };
        }
        if (name == "mus")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "mus_lore", Low = Mus.Low, Loose = Mus.Loose, Build = Mus.BuildLow, Art = MusArt.Run, SteerAt = Mus.SteerAt, AxF = Mus.AxF, AxR = Mus.AxR, HubY = Mus.HubY, XF = Mus.HubX, XR = Mus.HubX, HalfW = 0.90, HalfL = 2.36, MidZ = -0.08, FrontHalf = new[] { 0.729, 0.553 }, RearHalf = new[] { 0.676, 0.572 }, Doors = false, Cabin = 1, Seats = new[] { -0.90, -0.20, 0.10 },
                Eyes = new[] { new V3(-0.355, 1.085, -0.160), new V3(0.355, 1.085, -0.160), new V3(-0.28, 1.02, -0.03), new V3(0.28, 1.02, -0.03), new V3(0, 1.06, -0.08), new V3(-0.300, 1.04, -0.78), new V3(0.300, 1.04, -0.78), new V3(0, 0.98, -0.70), new V3(0, 0.95, -1.40) },
                Open = n => n == "hood" ? Turn(Mus.HoodHinge, ax, -48) : n == "trunk" || n == "glass_rear" ? Turn(Mus.HatchHinge, ax, 55) : n == "glove" ? Turn(Mus.GloveHinge, ax, -60) : n == "fuel" ? Turn(Mus.FuelHinge, new V3(0, 1, 0), -100) : null
            };
        }
        if (name == "sub")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "sub_lore", Low = Sub.Low, Loose = Sub.Loose, Build = Sub.BuildLow, Art = SubArt.Run, SteerAt = Sub.SteerAt, AxF = Sub.AxF, AxR = Sub.AxR, HubY = Sub.HubY, XF = Sub.HubX, XR = Sub.HubX, HalfW = 0.98, HalfL = 2.80, MidZ = -0.29, FrontHalf = new[] { 0.810, 0.710 }, RearHalf = new[] { 0.745, 0.620 }, Doors = false, Cabin = 1, Shift = 0.18, Seats = new[] { -1.0, 0.10, 0.50 },
                Eyes = new[] { new V3(-0.410, 1.480, 0.150), new V3(0.410, 1.480, 0.150), new V3(-0.33, 1.40, 0.28), new V3(0.33, 1.40, 0.28), new V3(0, 1.45, 0.22), new V3(-0.410, 1.430, -0.82), new V3(0.410, 1.430, -0.82), new V3(0, 1.36, -0.70), new V3(0, 1.40, -1.90) },
                Open = n => n == "hood" ? Turn(Sub.HoodHinge, ax, -48) : n == "trunk" ? Turn(Sub.GateHinge, ax, -90) : n == "glove" ? Turn(Sub.GloveHinge, ax, -60) : n == "fuel" ? Turn(Sub.FuelAt + new V3(-0.006, 0, 0.078), new V3(0, 1, 0), 100) : null
            };
        }
        if (name == "brz")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "brazer_lore", Low = Brz.Low, Loose = Brz.Loose, Build = Brz.BuildLow, Art = BrzArt.Run, SteerAt = Brz.SteerAt, AxF = Brz.AxF, AxR = Brz.AxR, HubY = Brz.HubY, XF = Brz.HubX, XR = Brz.HubX, HalfW = 0.97, HalfL = 2.35, MidZ = -0.15, FrontHalf = new[] { 0.790, 0.730 }, RearHalf = new[] { 0.680, 0.600 }, Doors = false, Cabin = 1, Shift = 0.18, Seats = new[] { -1.2, -0.25, 0.15 },
                Eyes = new[] { new V3(-0.410, 1.530, -0.230), new V3(0.410, 1.530, -0.230), new V3(-0.33, 1.45, -0.10), new V3(0.33, 1.45, -0.10), new V3(0, 1.50, -0.15), new V3(-0.340, 1.500, -1.18), new V3(0.340, 1.500, -1.18), new V3(0, 1.42, -1.05), new V3(0, 1.45, -1.80) },
                Open = n => n == "hood" ? Turn(Brz.HoodHinge, ax, -48) : n == "trunk" ? Turn(Brz.GateHinge, ax, -90) : n == "glove" ? Turn(Brz.GloveHinge, ax, -60) : n == "fuel" ? Turn(Brz.FuelAt, new V3(0, 1, 0), -70) : null
            };
        }
        if (name == "sled")
        {
            V3 ax = new V3(1, 0, 0); return new Car
            {
                File = "sled_lore", Low = Sled.Low, Loose = Sled.Loose, Build = Sled.BuildLow, Art = SledArt.Run, SteerAt = Sled.SteerAt, AtlasW = 1024, AtlasH = 1024, Shift = 0, HalfW = 0.42, HalfL = 1.42, MidZ = 0, Doors = false, Cabin = 1, Seats = new double[0],
                At = new Dictionary<string, V3[]> { { "wheel", new[] { Sled.WheelAt, new V3(-Sled.WheelAt.x, Sled.WheelAt.y, Sled.WheelAt.z) } }, { "skiR", new[] { Sled.SkiAt } }, { "skiL", new[] { new V3(-Sled.SkiAt.x, Sled.SkiAt.y, Sled.SkiAt.z) } } },
                Eyes = new[] { new V3(0, 1.25, -0.70) },
                Open = n => n == "hood" ? Turn(Sled.HoodHinge, ax, 72) : n == "trunk" ? Turn(Sled.LidHinge, ax, 80) : null
            };
        }
        if (name == "haul")
        {
            V3 ay = new V3(0, 1, 0); return new Car
            {
                File = "haul_lore", Low = Haul.Low, Loose = Haul.Loose, Build = Haul.BuildLow, Art = HaulArt.Run, SteerAt = new V3(0, 0, 0), AtlasW = 1024, AtlasH = 1024, Shift = 0, HalfW = 1.03, HalfL = 1.95, MidZ = 0.36, Doors = false, Cabin = 1, Seats = new double[0],
                At = new Dictionary<string, V3[]> { { "wheel", new[] { Haul.WheelAt, new V3(-Haul.WheelAt.x, Haul.WheelAt.y, Haul.WheelAt.z) } }, { "hitch", new[] { Haul.Ball } } }, Eyes = new[] { new V3(0, 1.4, -1.9) },
                Open = n => n == "trunk" || n == "skintrunk" ? Turn(Haul.HingeR, ay, -118) : n == "leaf" || n == "skinleaf" ? Turn(new V3(-Haul.HingeR.x, 0, Haul.HingeR.z), ay, 118) : null
            };
        }
        throw new Exception("no car " + name);
    }
}

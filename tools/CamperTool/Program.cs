using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WorkingVehicles;

namespace CamperTool
{
    /// <summary>
    /// Writes the motorhome textures into the mod's folder (embedded in the DLL) and renders previews of the geometry in CamperGeo.cs.
    /// Usage: dotnet run -c Release -- [preview folder] [mod folder]
    /// </summary>
    internal static class Program
    {
        static int Main(string[] args)
        {
            if (args.Length >= 3 && args[0] == "--abr")
            {
                var log = new List<string>();
                var tips = Abr.Load(args[1], log);
                foreach (string l in log) Console.WriteLine(l);
                for (int i = 0; i < tips.Count; i++)
                {
                    var t = tips[i];
                    var im = new Img(t.W, t.H);
                    for (int y = 0; y < t.H; y++) for (int x = 0; x < t.W; x++) { float v = 1f - t.A[y * t.W + x]; im.Set(x, y, v, v, v); }
                    Png.Save(im, Path.Combine(args[2], "brush" + i + ".png"), false);
                }
                return 0;
            }
            string here = AppContext.BaseDirectory;
            string preview = args.Length > 0 ? args[0] : Path.Combine(here, "preview");
            string mod = args.Length > 1 ? args[1] : Path.GetFullPath(Path.Combine(here, "..", "..", "..", "..", "..", "WorkingVehicles"));
            Directory.CreateDirectory(preview);
            if (!File.Exists(Path.Combine(mod, "WorkingVehicles.csproj"))) { Console.Error.WriteLine("Mod folder not found: " + mod); return 1; }

            // the author's TLD brush, for the hand-painted dabs
            string abr = Path.GetFullPath(Path.Combine(mod, "tools", "CamperTool", "assets", "TLD_Brush.abr"));
            if (File.Exists(abr))
            {
                var blog = new List<string>();
                var tips = Abr.Load(abr, blog);
                if (tips.Count > 0) { TexGen.Tip = tips[0]; Console.WriteLine("Brush: " + tips[0].W + " x " + tips[0].H); }
            }
            else Console.WriteLine("Brush not found (" + abr + "): round dabs");

            if (args.Length > 2 && args[2] == "bus") { Bus(preview, mod); return 0; }      // only the bus's room: the other pictures are not written again
            Console.WriteLine("Painting textures...");
            Img ext = TexGen.Exterior(), intr = TexGen.Interior(), lights = TexGen.Lights();
            Png.Save(ext, Path.Combine(mod, "camper_ext.png"), false);
            Png.Save(intr, Path.Combine(mod, "camper_int.png"), false);
            Png.Save(lights, Path.Combine(mod, "camper_win.png"), false);
            Img nailsImg = TexGen.Nails();
            Png.Save(nailsImg, Path.Combine(mod, "camper_nails.png"), false);
            var tN = new Tex(nailsImg);
            var tE = new Tex(ext); var tI = new Tex(intr); var tL = new Tex(lights);

            var fit = new CamperFit();
            var cols = new List<BoxSpec>();
            var shell = new Model { m = CamperGeo.Exterior(fit, cols), tex = new[] { tE } };
            var snow = new Model { m = CamperGeo.RoofSnow(fit), tex = new[] { tE } };
            var truck = Truck(fit);
            Console.WriteLine("Exterior: " + shell.m.v.Count + " verts, " + shell.m.sub[0].Count / 3 + " tris");

            // exterior, 3/4 rear and 3/4 front, with snow and without
            Shot(preview, "ext_rear.png", 960, 640, new Vector3(-4.6f, 3.0f, -6.6f), new Vector3(0f, 1.5f, -0.6f), 40f, false, truck, shell);
            Shot(preview, "ext_front.png", 960, 640, new Vector3(4.8f, 2.6f, 5.8f), new Vector3(0f, 1.6f, -0.3f), 40f, false, truck, shell, snow);
            Shot(preview, "ext_side.png", 960, 640, new Vector3(-8.5f, 1.8f, -0.2f), new Vector3(0f, 1.5f, -0.2f), 36f, false, truck, shell);

            // interior (empty, for the player to furnish): from the door looking forward, from the front looking back
            var spots = new List<BoxSpec>();
            var alc = CamperGeo.Alcove.For(2.05f, 0.95f, 1.45f);       // what the mod uses until it has measured the game's beds
            Console.WriteLine("Bunk: " + alc);
            var room = new Model { m = CamperGeo.Interior(spots, alc), tex = new[] { tI, tL, tL }, unlit = new[] { false, true, true } };
            // a stand-in double bed in the bunk (only in the preview), across the room
            var bedM = new MeshData(1);
            float bz = CamperGeo.RL * 0.5f + alc.depth * 0.5f, by = alc.floorY;
            bedM.BoxMM(-1.025f, by, bz - 0.725f, 1.025f, by + 0.50f, bz + 0.725f, new R { u0 = 0, v0 = 0, u1 = 1, v1 = 1 }, 0);
            bedM.BoxMM(-1.025f, by, bz + 0.60f, 1.025f, by + 0.95f, bz + 0.725f, new R { u0 = 0, v0 = 0, u1 = 1, v1 = 1 }, 0);
            var bed = new Model { m = bedM, color = new[] { 0.55f, 0.36f, 0.30f } };
            Console.WriteLine("Interior: " + room.m.v.Count + " verts, " + (room.m.sub[0].Count + room.m.sub[1].Count + room.m.sub[2].Count) / 3 + " tris, " + spots.Count + " spots");
            Vector3 lamp = new Vector3(0f, 1.9f, 0.2f);
            Shot(preview, "int_fwd.png", 960, 640, new Vector3(0.15f, 1.62f, -1.9f), new Vector3(0f, 1.15f, 1.8f), 75f, true, lamp, room);
            Shot(preview, "int_back.png", 960, 640, new Vector3(-0.2f, 1.65f, 1.9f), new Vector3(0.1f, 1.0f, -2.2f), 75f, true, lamp, room);
            Shot(preview, "int_bunk.png", 960, 640, new Vector3(0.5f, 1.55f, -0.4f), new Vector3(-0.1f, 1.35f, 3.2f), 70f, true, new Vector3(0f, 1.9f, 1.8f), room);
            Shot(preview, "int_bunk_bed.png", 960, 640, new Vector3(0.5f, 1.55f, -0.4f), new Vector3(-0.1f, 1.35f, 3.2f), 70f, true, new Vector3(0f, 1.9f, 1.8f), room, bed);

            // the kit (item on the ground) and the inventory icon
            var kit = new Model { m = CamperGeo.Kit(), tex = new[] { tE } };
            Shot(preview, "kit.png", 640, 480, new Vector3(1.0f, 0.85f, -1.1f), new Vector3(0f, 0.2f, 0f), 40f, false, kit);
            Icon(Path.Combine(mod, "camper_icon.png"), shell, tE);
            File.Copy(Path.Combine(mod, "camper_icon.png"), Path.Combine(preview, "icon.png"), true);

            // box of nails: on the ground and its icon
            var box = new Model { m = CamperGeo.NailBox(), tex = new[] { tN } };
            Shot(preview, "nails.png", 640, 480, new Vector3(0.28f, 0.26f, -0.30f), new Vector3(0f, 0.03f, 0f), 40f, false, box);
            var ri = new Raster(256, 256, 0f, 0f, 0f, 0f);
            ri.ambient = 0.55f;
            ri.Camera(new Vector3(0.24f, 0.30f, -0.26f), new Vector3(0f, 0.03f, 0f), 34f);
            ri.Draw(box);
            Png.Save(ri.ToImg(), Path.Combine(mod, "nails_icon.png"), true);
            File.Copy(Path.Combine(mod, "nails_icon.png"), Path.Combine(preview, "nails_icon.png"), true);
            Console.WriteLine("Done: " + preview);
            return 0;
        }

        /// <summary>Paints camper_bus.png and draws the bus's room (without the bus's own ceiling, which only the game has).</summary>
        static void Bus(string preview, string mod)
        {
            Img bus = TexGen.Bus(TexGen.Interior());
            Png.Save(bus, Path.Combine(mod, "camper_bus.png"), false);
            var tB = new Tex(bus); var tL = new Tex(TexGen.Lights());
            var spots = new List<BoxSpec>();
            var md = CamperGeo.BusInterior(spots, new CamperGeo.Alcove(), CamperGeo.BusRH, false);
            Console.WriteLine("Bus room: " + md.v.Count + " verts, " + (md.sub[0].Count + md.sub[1].Count) / 3 + " tris, " + spots.Count + " spots");
            var room = new Model { m = md, tex = new[] { tB, tL, tL }, unlit = new[] { false, true, true } };
            Vector3 lamp = new Vector3(0f, 1.5f, 0f);
            Shot(preview, "bus_back.png", 960, 640, new Vector3(0.3f, 1.65f, 4.1f), new Vector3(-0.1f, 1.2f, -3.0f), 72f, true, lamp, room);
            Shot(preview, "bus_side.png", 960, 640, new Vector3(1.2f, 1.6f, 1.6f), new Vector3(-1.7f, 1.2f, -0.6f), 72f, true, lamp, room);
            Shot(preview, "bus_front.png", 960, 640, new Vector3(-0.4f, 1.65f, -3.4f), new Vector3(0.1f, 1.2f, 4.0f), 72f, true, lamp, room);
            Shot(preview, "bus_window.png", 960, 640, new Vector3(0.2f, 1.6f, 0.1f), new Vector3(1.7f, 1.35f, 0.0f), 62f, true, new Vector3(0f, 1.6f, 0.6f), room);
        }

        static void Shot(string dir, string name, int w, int h, Vector3 eye, Vector3 at, float fov, bool inside, params Model[] ms) { Shot(dir, name, w, h, eye, at, fov, inside, Vector3.zero, ms); }

        static void Shot(string dir, string name, int w, int h, Vector3 eye, Vector3 at, float fov, bool inside, Vector3 lamp, params Model[] ms)
        {
            var r = inside ? new Raster(w, h, 0.05f, 0.04f, 0.04f, 1f) : new Raster(w, h, 0.72f, 0.78f, 0.84f, 1f);
            if (inside) { r.pointLight = true; r.lampPos = lamp; r.ambient = 0.30f; r.lampPower = 1.9f; }
            r.Camera(eye, at, fov);
            if (!inside) r.Draw(Ground());
            foreach (var m in ms) r.Draw(m);
            Png.Save(r.ToImg(), Path.Combine(dir, name), false);
        }

        /// <summary>256 x 256, transparent background: the shell, 3/4 rear view.</summary>
        static void Icon(string path, Model shell, Tex tE)
        {
            var r = new Raster(256, 256, 0f, 0f, 0f, 0f);
            r.ambient = 0.55f;
            r.Camera(new Vector3(-4.2f, 3.6f, -5.6f), new Vector3(0f, 1.95f, -0.85f), 34f);
            r.Draw(shell);
            Png.Save(r.ToImg(), path, true);
        }

        static Model Ground()
        {
            var m = new MeshData(1);
            m.Face(new Vector3(-30f, 0f, -30f), new Vector3(60f, 0f, 0f), new Vector3(0f, 0f, 60f), new R { u0 = 0, v0 = 0, u1 = 1, v1 = 1 }, 0);
            return new Model { m = m, color = new[] { 0.88f, 0.90f, 0.93f } };
        }

        /// <summary>Rough pickup (bed, cab, hood, wheels) matching the default CamperFit.</summary>
        static Model Truck(CamperFit f)
        {
            var m = new MeshData(1);
            R w = new R { u0 = 0, v0 = 0, u1 = 1, v1 = 1 };
            float hw = f.hw;
            m.BoxMM(-hw, 0.55f, f.zRear, hw, f.yBed, 0f, w, 0);                       // chassis / bed floor
            m.BoxMM(-hw, f.yBed, f.zRear, -hw + 0.06f, f.yRail, 0f, w, 0);             // bed sides
            m.BoxMM(hw - 0.06f, f.yBed, f.zRear, hw, f.yRail, 0f, w, 0);
            m.BoxMM(-hw, f.yBed, f.zRear, hw, f.yRail, f.zRear + 0.06f, w, 0);         // tailgate
            m.BoxMM(-hw, 0.55f, 0f, hw, 1.25f, 1.6f, w, 0);                          // cab lower
            m.BoxMM(-hw + 0.08f, 1.25f, 0.05f, hw - 0.08f, f.yRoof, 1.15f, w, 0);     // cab top
            m.BoxMM(-hw, 0.55f, 1.6f, hw, 1.2f, 3.0f, w, 0);                         // hood
            for (int sx = -1; sx <= 1; sx += 2)
                foreach (float z in new[] { -1.75f, 1.95f })
                    m.BoxMM(sx * hw - 0.14f, 0f, z - 0.38f, sx * hw + 0.14f, 0.76f, z + 0.38f, w, 0);
            return new Model { m = m, color = new[] { 0.55f, 0.12f, 0.10f } };
        }
    }
}

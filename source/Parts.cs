// Every part of the engine, each built from scratch and saved as its own SolidWorks file.
//
// One-off parts are drawn where they sit in the engine. Repeated parts have their own origin:
//   rod parts: centre of the crank pin; piston parts: centre of the piston pin; valve parts: along Z from the valve's face or its tip;
//   bolts: Z points out of the head, z = 0 is where the head seats.
using System;
using System.Collections.Generic;

public class Part
{
    public string Name, Title, Material, About; public double[] Color; public Action Build; public int Qty;
}

public static class Shop
{
    public static List<Part> All = new List<Part>();
    static double[] Iron = { 0.27, 0.29, 0.32 }, Alloy = { 0.80, 0.82, 0.84 }, Steel = { 0.70, 0.73, 0.76 }, Forged = { 0.50, 0.53, 0.56 }, Bronze = { 0.78, 0.58, 0.30 }, Rust = { 0.52, 0.40, 0.33 },
        Red = { 0.78, 0.10, 0.12 }, Gold = { 0.93, 0.72, 0.16 }, Orange = { 0.92, 0.42, 0.12 }, Blue = { 0.13, 0.42, 0.68 }, Teal = { 0.12, 0.54, 0.55 }, Dark = { 0.13, 0.14, 0.16 }, White = { 0.93, 0.93, 0.90 };
    const string CastIron = "Gray Cast Iron", Al = "6061 Alloy", St = "Alloy Steel", Mild = "Plain Carbon Steel", Bz = "Tin Bearing Bronze", Rub = "Silicon Rubber";

    public static Part Block, MainShell, Thrust, Crank, MainCap, MainBolt, Piston, Ring1, Ring2, RingOil, Pin, Clip, Rod, Bush, RodShell, RodCap, RodBolt, FrontCover, RearSeal, PanTop, PanLow, PanBolt,
        HeadGasket, Head, HeadBolt, InGuide, ExGuide, InValve, ExValve, Spring, Retainer, Keeper, Lifter, InShim, ExShim, InCam, ExCam, CamCap, CamCapBolt, Plug, Coil, InCover, ExCover, OilCap,
        CamPulley, CamPulleyBolt, CrankGear, Tensioner, TensionerBolt, Belt, CrankPulley, CrankBolt, Flywheel, FlywheelBolt, InManifold, ExManifold, TurbineHouse, TurboCentre, CompressorHouse, TurboWheel;

    // Sizes that more than one part shares
    public const double Web = 9.9, Rear = -297, BlockFront = 297, HeadFront = 308, FrontCamZ = 295.5, CapHalf = 8.8;
    public const double Rail = -50, PanFloor = -110, BeltZ = 320, RodHalf = 13, BoltX = 34.5, MainBoltX = 46, HeadBoltX = 44, CapBoltX = 21, HeadBoltSeat = 300;
    public const double SpringSeat = 55.54, SpringHeight = 34.5, TurboX = -152, TurboY = 150;
    public static readonly double[] TurboZ = { 60, -130 };
    public static double HeadBoltZ(int k) { return k == 0 ? 278 : k == 6 ? -278 : Geo.MainZ(k); }
    public static double CamBearingZ(int k) { return k == 0 ? FrontCamZ : Geo.CylZ(k); }

    static Part Def(string name, string title, string mat, double[] col, string about, Action build)
    { Part p = new Part(); p.Name = (All.Count + 1).ToString("00") + "_" + name; All.Add(p); p.Title = title; p.Material = mat; p.Color = col; p.About = about; p.Build = build; return p; }

    // ---------- drawing helpers ----------
    static void Each(Action<double> draw) { for (int n = 1; n <= 6; n++) draw(Geo.CylZ(n)); }
    static void Hex(double x, double y, double flats)
    { double[] h = new double[12]; for (int k = 0; k < 6; k++) { h[2 * k] = x + flats / Math.Sqrt(3) * Math.Cos(k * Math.PI / 3); h[2 * k + 1] = y + flats / Math.Sqrt(3) * Math.Sin(k * Math.PI / 3); } Kit.Poly(h); }
    static void Holes(double cx, double cy, double r, double hole, int n, double start) { for (int k = 0; k < n; k++) Kit.Circ(cx + r * Math.Cos(start + 2 * Math.PI * k / n), cy + r * Math.Sin(start + 2 * Math.PI * k / n), hole); }
    static double[] Turned(double[] p, double a) { double[] q = new double[p.Length]; double c = Math.Cos(a), s = Math.Sin(a); for (int i = 0; i < p.Length; i += 2) { q[i] = c * p[i] - s * p[i + 1]; q[i + 1] = s * p[i] + c * p[i + 1]; } return q; }
    // Half ring above the line y = 0
    static void HalfRing(double r0, double r1) { Kit.Arc(-r1, 0, 0, r1, r1, 0); Kit.Line(r1, 0, r0, 0); Kit.Arc(r0, 0, 0, r0, -r0, 0); Kit.Line(-r0, 0, -r1, 0); }
    // Hex-headed bolt. Thread not modelled.
    static void Bolt(double r, double len, double flats, double head) { Kit.TurnZ("Shank", false, 0, 0, 0, r, -len + 1, r, -len, r - 1, -len, 0); Kit.Boss("Hex head", Pl.Front, 0, head, delegate { Hex(0, 0, flats); }); }

    static void Webs()
    {
        for (int n = 1; n <= 6; n++)
        {
            double a = (Geo.ThrowAt(n) - 90) * Geo.Deg, z = Geo.CylZ(n);
            double[] p = Turned(new double[] { 61.8, -32.9, 38, 0, 32, 43, 0, 75, -32, 43, -38, 0, -61.8, -32.9, 0, -70 }, a);
            Action web = delegate { Kit.Line(p[0], p[1], p[2], p[3]); Kit.Line(p[2], p[3], p[4], p[5]); Kit.Arc(p[4], p[5], p[6], p[7], p[8], p[9]); Kit.Line(p[8], p[9], p[10], p[11]); Kit.Line(p[10], p[11], p[12], p[13]); Kit.Arc(p[12], p[13], p[14], p[15], p[0], p[1]); };
            double[] c = Geo.PinAt(n, 0);
            Kit.Boss("Front web " + n, Pl.Front, z + 13.15, z + 35, web);
            Kit.Boss("Crank pin " + n, Pl.Front, z - 13.15, z + 13.15, delegate { Kit.Circ(c[0], c[1], Geo.PinR); });
            Kit.Boss("Rear web " + n, Pl.Front, z - 35, z - 13.15, web);
            Kit.Boss("Main journal " + (n + 1), Pl.Front, n == 6 ? -298 : z - 59, z - 35, delegate { Kit.Circ(0, 0, Geo.MainR); });
        }
    }

    static void ValveBody(double r, double len)
    {
        double e = 2.985; Kit.TurnZ("Head and stem", false, 0, 0, 0, r, 1, r, 2.6, r - 1.6, 7, 6.2, 15, 3.4, 22, e, len - 6.5, e, len - 6.5, 2.4, len - 5, 2.4, len - 5, e, len - 0.4, e, len, e - 0.4, len, 0);
    }
    static void Retained() { Kit.TurnZ("Turned plate", false, -10.5, 4.06, -10.5, 8.8, -8.5, 8.8, -8.5, 12, -6.2, 12, -2.5, 8, -2.5, 5.2); }

    static void CamShaft(bool intake)
    {
        double r = 14.475; List<double> p = new List<double> { -252, 0, -252, 12.5 };
        for (int k = 6; k >= 0; k--) { double z = CamBearingZ(k), h = k == 0 ? 7.8 : CapHalf; p.AddRange(new double[] { z - h, 12.5, z - h, r, z + h, r }); if (k > 0) p.AddRange(new double[] { z + h, 12.5 }); }
        p.AddRange(new double[] { FrontCamZ + 7.8, 14, BeltZ, 14, BeltZ, 12, BeltZ + 23.5, 12, BeltZ + 23.5, 0 }); Kit.TurnZ("Shaft and bearing journals", false, p.ToArray());
        for (int n = 1; n <= 6; n++)
        {
            // One smooth closed curve: SolidWorks only accepts a lobe as a cam if its side is a single face.
            double[] s = Turned(Geo.LobeShape(intake, 180), Geo.NoseAt(intake, n) * Geo.Deg); s[s.Length - 2] = s[0]; s[s.Length - 1] = s[1];
            foreach (int e in new int[] { 1, -1 }) { double z = Geo.CylZ(n) + e * Geo.ValveZ; Kit.Boss("Lobe " + n + (e > 0 ? "a" : "b"), Pl.Front, z - 7.5, z + 7.5, delegate { Kit.Spline(s); }); }
        }
        Kit.Cut("Bolt thread", Pl.Front, BeltZ - 4, BeltZ + 30, delegate { Kit.Circ(0, 0, 5); });
    }
    static void CamCover(int side)
    {
        Func<double[], double[]> m = delegate(double[] p) { double[] q = (double[])p.Clone(); for (int i = 0; i < q.Length; i += 2) q[i] = side * (Geo.CamX + q[i]); for (int i = 1; i < q.Length; i += 2) q[i] += Geo.CamY; return q; };
        Kit.Boss("Shell", Pl.Front, Rear, HeadFront, delegate { Kit.Poly(m(new double[] { -38.5, 0, 36.5, 0, 36.5, 20, 25, 41, -25, 41, -38.5, 22 })); });
        Kit.Cut("Inside", Pl.Front, Rear + 5, HeadFront - 4, delegate { Kit.Poly(m(new double[] { -35, -1, 33, -1, 33, 19, 23.2, 37, -23.2, 37, -35, 20.6 })); });
        Kit.Cut("Room for the cam nose", Pl.Front, HeadFront - 5, HeadFront + 5, delegate { Kit.Circ(side * Geo.CamX, Geo.CamY, 14.5); });
        foreach (double x in new double[] { -14, 0, 14 }) Kit.Boss("Rib " + x, Pl.Front, Rear + 25, side > 0 ? 190 : HeadFront - 25, delegate { Kit.Rect(side * (Geo.CamX + x) - 2.5, Geo.CamY + 40, side * (Geo.CamX + x) + 2.5, Geo.CamY + 44); });
        if (side > 0) { Kit.Boss("Oil filler neck", Pl.Top, Geo.CamY + 40, Geo.CamY + 54, delegate { Kit.Circ(Geo.CamX, 235, 21); }); Kit.Cut("Oil filler hole", Pl.Top, Geo.CamY + 30, Geo.CamY + 60, delegate { Kit.Circ(Geo.CamX, 235, 16); }); }
    }

    static void HeadBody()
    {
        double w = Geo.Roof / Math.Tan(Geo.Lean), hy = Geo.HeadY, cx = Geo.CamX, cy = Geo.CamY;
        Kit.Boss("Casting", Pl.Front, Rear, HeadFront, delegate { Kit.Poly(80, hy, 80, 236, 96, 240, 96, 290, 102, 300, 102, cy, -102, cy, -102, 300, -96, 290, -96, 240, -80, 236, -80, hy); });
        Kit.Cut("Six round chambers", Pl.Top, hy, 237, delegate { Each(delegate(double z) { Kit.Circ(0, z, Geo.Bore / 2); }); });
        Kit.Boss("Sloping chamber roofs", Pl.Front, -282, 282, delegate { Kit.Poly(-44, hy, -w, hy, 0, hy + Geo.Roof, w, hy, 44, hy, 44, 239, -44, 239); });
        Kit.Cut("Coil valley", Pl.Front, Rear - 5, HeadFront + 5, delegate { Kit.Rect(-26, HeadBoltSeat, 26, 400); });
        foreach (int s in new int[] { 1, -1 })
        {
            string tag = s > 0 ? " intake " : " exhaust "; double[] a = Geo.Along(s, 99, -28), b = Geo.Along(s, 99, 28), c = Geo.Along(s, 150, 28), d = Geo.Along(s, 150, -28);
            for (int k = 0; k < 7; k++)
            {
                double hi = k == 0 ? FrontCamZ - 8.5 : Geo.CylZ(k) - 9, lo = k == 6 ? Rear + 6 : Geo.CylZ(k + 1) + 9;
                Kit.Cut("Cam trough" + tag + (k + 1), Pl.Front, lo, hi, delegate { Kit.Poly(a[0], a[1], b[0], b[1], c[0], c[1], d[0], d[1]); });
            }
            Kit.Cut("Cam bearing line" + tag, Pl.Front, Rear + 6, HeadFront + 5, delegate { Kit.Circ(s * cx, cy, 14.5); });
        }
        for (int n = 1; n <= 6; n++) foreach (int e in new int[] { 1, -1 }) foreach (int s in new int[] { 1, -1 })
        {
            double z = Geo.CylZ(n) + e * Geo.ValveZ, r = s > 0 ? Geo.InR : Geo.ExR, q = SpringSeat + (s > 0 ? 0 : Geo.ExLen - Geo.InLen); double[] o = Geo.Along(s, 0, 0), t = Geo.Along(s, 18, 0); string tag = (s > 0 ? " intake " : " exhaust ") + n + (e > 0 ? "a" : "b");
            Kit.TurnAlong("Valve bore" + tag, true, z, o[0], o[1], s * Math.Sin(Geo.Lean), Math.Cos(Geo.Lean), -1, 0, -1, r + 0.4, 0.63, r + 0.4, 3.23, r - 2.2, 20, r - 2.2, 20, 5.52, q, 5.52, q, 15.5, 105, 15.5, 105, 0);
            double len = Math.Sqrt(Math.Pow(98 - Math.Abs(t[0]), 2) + Math.Pow(262 - t[1], 2)), pr = s > 0 ? 13 : 12;
            Kit.TurnAlong("Port" + tag, true, z, t[0], t[1], s * 98 - t[0], 262 - t[1], 0, 0, 0, pr, len, pr, len, 0);
        }
        foreach (int s in new int[] { 1, -1 }) Kit.Cut("Port openings " + (s > 0 ? "intake" : "exhaust"), Pl.Right, s * 84, s * 100, delegate { Each(delegate(double z) { Kit.Slot(z - 32, 247, z + 32, 276, 13); }); });
        Kit.Cut("Spark plug threads", Pl.Top, 225, 251, delegate { Each(delegate(double z) { Kit.Circ(0, z, 7.05); }); });
        Kit.Cut("Spark plug wells", Pl.Top, Geo.HeadY + Geo.Roof + 14.5, 305, delegate { Each(delegate(double z) { Kit.Circ(0, z, 12); }); });
        Kit.Cut("Head bolt holes", Pl.Top, hy, 302, delegate { for (int k = 0; k < 7; k++) foreach (double x in new double[] { -HeadBoltX, HeadBoltX }) Kit.Circ(x, HeadBoltZ(k), 6); });
        Kit.Cut("Room for the bolt heads", Pl.Top, HeadBoltSeat, 350, delegate { for (int k = 0; k < 7; k++) foreach (double x in new double[] { -HeadBoltX, HeadBoltX }) Kit.Circ(x, HeadBoltZ(k), 10.5); });
        Kit.Cut("Cam cap threads", Pl.Top, cy - 24, cy, delegate { for (int k = 0; k < 7; k++) foreach (double s in new double[] { -1, 1 }) foreach (double x in new double[] { -CapBoltX, CapBoltX }) Kit.Circ(s * (cx + x), CamBearingZ(k), 3); });
        Kit.Cut("Coolant holes", Pl.Top, hy, hy + 18, delegate { Each(delegate(double z) { foreach (double x in new double[] { -53.5, 53.5 }) foreach (double d in new double[] { -10, 10 }) Kit.Circ(x, z + d, 4); }); });
        foreach (int s in new int[] { 1, -1 }) Kit.Cut("Manifold studs " + (s > 0 ? "intake" : "exhaust"), Pl.Right, s * 78, s * 100, delegate { for (int k = 1; k < 6; k++) Kit.Circ(Geo.MainZ(k), 262, 4); });
    }

    static void BlockBody()
    {
        double d = Geo.Deck;
        Kit.Boss("Casting", Pl.Front, Rear, BlockFront, delegate { Kit.Poly(-70, d, 70, d, 70, 100, 108, 62, 108, Rail, -108, Rail, -108, 62, -70, 100); });
        for (int k = 0; k < 7; k++) foreach (int s in new int[] { 1, -1 }) { double z = Geo.MainZ(k) + (k == 0 ? 6 : k == 6 ? -6 : 0); Kit.Boss("Rib " + (k + 1) + (s > 0 ? " intake" : " exhaust"), Pl.Front, z - 4, z + 4, delegate { Kit.Poly(s * 69, 214, s * 78, 204, s * 78, 116, s * 108, 86, s * 108, 58, s * 69, 97); }); }
        Kit.Boss("Oil pan rails", Pl.Front, Rear, BlockFront, delegate { Kit.Rect(107, Rail, 116, Rail + 12); Kit.Rect(-107, Rail, -116, Rail + 12); });
        Kit.Cut("Six cylinders", Pl.Top, 70, d, delegate { Each(delegate(double z) { Kit.Circ(0, z, Geo.Bore / 2); }); });
        Each(delegate(double z) { Kit.Cut("Crank bay " + z, Pl.Front, z - 47 + Web, z + 47 - Web, delegate { Kit.Poly(-94, Rail - 10, 94, Rail - 10, 94, 52, 66, 80, -66, 80, -94, 52); }); });
        Kit.Cut("Seats for the main caps", Pl.Front, Rear - 5, BlockFront + 5, delegate { Kit.Rect(-58, Rail - 10, 58, 0); });
        Kit.Cut("Main bearing line", Pl.Front, Rear - 5, BlockFront + 5, delegate { Kit.Circ(0, 0, 33); });
        Kit.Cut("Main bolt threads", Pl.Top, 0, 55, delegate { for (int k = 0; k < 7; k++) foreach (double x in new double[] { -MainBoltX, MainBoltX }) Kit.Circ(x, Geo.MainZ(k), 5); });
        Kit.Cut("Water jacket", Pl.Top, 120, 205, delegate
        {
            double a = 33 * Geo.Deg, r0 = 49.5, r1 = 58; Each(delegate(double z) { foreach (int s in new int[] { 1, -1 })
            {
                double c = s * Math.Cos(a), e = Math.Sin(a); Kit.Arc(r0 * c, z - r0 * e, s * r0, z, r0 * c, z + r0 * e); Kit.Line(r0 * c, z + r0 * e, r1 * c, z + r1 * e);
                Kit.Arc(r1 * c, z + r1 * e, s * r1, z, r1 * c, z - r1 * e); Kit.Line(r1 * c, z - r1 * e, r0 * c, z - r0 * e);
            } });
        });
        Kit.Cut("Coolant holes", Pl.Top, 200, d, delegate { Each(delegate(double z) { foreach (double x in new double[] { -53.5, 53.5 }) foreach (double o in new double[] { -10, 10 }) Kit.Circ(x, z + o, 4); }); });
        Kit.Cut("Head bolt threads", Pl.Top, 145, d, delegate { for (int k = 0; k < 7; k++) foreach (double x in new double[] { -HeadBoltX, HeadBoltX }) Kit.Circ(x, HeadBoltZ(k), 5.5); });
        foreach (int s in new int[] { 1, -1 }) Kit.Cut("Core plugs " + (s > 0 ? "intake" : "exhaust"), Pl.Right, s * 66, s * 80, delegate { Each(delegate(double z) { Kit.Circ(z, 160, 16); }); });
        Kit.Cut("Tensioner thread", Pl.Front, 272, 300, delegate { Kit.Circ(Geo.IdlerX, Geo.IdlerY, 5); });
        Kit.Cut("Oil pan threads", Pl.Top, Rail - 1, Rail + 10, delegate { PanBolts(3); });
    }
    public static double[] PanBoltZ = { 280, 200, 120, 40, -40, -120, -200, -280 };
    static void PanBolts(double r) { foreach (double z in PanBoltZ) foreach (double x in new double[] { -112, 112 }) Kit.Circ(x, z, r); }

    static void PistonBody()
    {
        double r = 42.96, g = 38.8, t = Geo.PinToTop;
        Kit.TurnY("Turned body", false, -24, 0, -24, r, 13.6, r, 13.6, g, 16.5, g, 16.5, r, 20.74, r, 20.74, g, 22, g, 22, r, 25.74, r, 25.74, g, 27, g, 27, r, t - 0.5, r, t, r - 0.5, t, 0);
        Kit.Cut("Hollow inside", Pl.Top, -30, 20, delegate { Kit.Circ(0, 0, 36); });
        foreach (int s in new int[] { 1, -1 }) { string tag = s > 0 ? " front" : " rear"; Kit.Boss("Pin boss" + tag, Pl.Front, s * 14.2, s * 38, delegate { Kit.Circ(0, 0, 15); }); Kit.Boss("Pin boss web" + tag, Pl.Front, s * 14.2, s * 36.5, delegate { Kit.Rect(-11, 5, 11, 21); }); Kit.Cut("Trimmed skirt" + tag, Pl.Front, s * 38, s * 50, delegate { Kit.Rect(-50, -30, 50, 12); }); }
        Kit.Cut("Pin bore", Pl.Front, -50, 50, delegate { Kit.Circ(0, 0, 11.005); });
        Kit.TurnZ("Front clip groove", true, 30.15, 0, 30.15, 11.9, 31.45, 11.9, 31.45, 0); Kit.TurnZ("Rear clip groove", true, -30.15, 0, -30.15, 11.9, -31.45, 11.9, -31.45, 0);
        Kit.Cut("Dished top", Pl.Top, t - Geo.Dish, t + 5, delegate { Kit.Circ(0, 0, Geo.DishR); });
    }
    static void PistonRing(double y, double h) { Kit.Boss("Ring", Pl.Top, y, y + h, delegate { Kit.Circ(0, 0, 42.99); Kit.Circ(0, 0, 39.1); }); Kit.Cut("End gap", Pl.Top, y - 1, y + h + 1, delegate { Kit.Rect(-0.2, 30, 0.2, 50); }); }

    static void RodBody()
    {
        double h = RodHalf;
        Kit.Boss("Big end and beam", Pl.Front, -h, h, delegate { Kit.Poly(-42, 0, 42, 0, 42, 18, 36, 28, 19, 44, 11, 118, 11, 140, -11, 140, -11, 118, -19, 44, -36, 28, -42, 18); });
        Kit.Boss("Small end", Pl.Front, -h, h, delegate { Kit.Circ(0, Geo.Rod, 17); });
        foreach (int s in new int[] { 1, -1 }) Kit.Cut("Beam pocket " + s, Pl.Front, s * 4, s * 20, delegate { Kit.Poly(-13, 50, 13, 50, 6.5, 118, -6.5, 118); });
        Kit.Cut("Bearing seat", Pl.Front, -20, 20, delegate { Kit.Circ(0, 0, 27.5); });
        Kit.Cut("Bush seat", Pl.Front, -20, 20, delegate { Kit.Circ(0, Geo.Rod, 12.5); });
        Kit.Cut("Rod bolt threads", Pl.Top, -5, 20, delegate { Kit.Circ(BoltX, 0, 4.1); Kit.Circ(-BoltX, 0, 4.1); });
    }

    static void Oval(double z, double y0, double y1, double half) { Kit.Slot(z - half, y0, z + half, y1, (y1 - y0) / 2 - 0.5); }
    static void Blades(double z0, double z1, double r0, double r1, int n) { for (int k = 0; k < n; k++) { double a = 2 * Math.PI * k / n; Kit.Boss("Blade " + z0 + " " + (k + 1), Pl.Front, z0, z1, delegate { Kit.Poly(Turned(new double[] { r0, -0.8, r1, -0.8, r1, 0.8, r0, 0.8 }, a)); }); } }

    static void TimingHoles(double z0, double z1, double[] a, double[] b)
    { Kit.Cut("Timing pin holes", Pl.Front, z0, z1, delegate { Kit.Circ(a[0], a[1], 2); Kit.Circ(b[0], b[1], 2); }); Kit.HoleAxis("Timing axis 1", a[0], a[1], 2); Kit.HoleAxis("Timing axis 2", b[0], b[1], 2); }
    // Not an engine part. A hidden peg that swings on the timing pin and always points at half the crank angle; the cams are kept parallel to it.
    public static void Helper() { Kit.Boss("Peg", Pl.Front, 317.2, 319.2, delegate { Kit.Circ(0, 0, 1.5); }); }
    public static void Define()
    {
        // ----- bottom end -----
        Block = Def("Cylinder_Block", "Cylinder block", CastIron, Iron, "The backbone of the engine, in cast iron. Six 86 mm holes in a row for the pistons, water passages around them, and seven supports for the crankshaft underneath.", BlockBody);
        MainShell = Def("Main_Bearing_Shell", "Main bearing shell", Bz, Bronze, "Half of a smooth bearing. The crankshaft doesn't touch it: a film of oil 0.015 mm thick in this model keeps them apart.", delegate { Kit.Boss("Half shell", Pl.Front, -9.5, 9.5, delegate { HalfRing(Geo.MainR + 0.015, 33); }); });
        Thrust = Def("Thrust_Washer", "Thrust washer", Bz, Bronze, "Stops the crankshaft sliding forward and back. The clutch pushes on it every time you change gear.", delegate { Kit.Boss("Half washer", Pl.Front, 0, 1.96, delegate { HalfRing(33.5, 42); }); });
        Crank = Def("Crankshaft", "Crankshaft", St, Steel, "Turns up and down into round and round. The six throws sit 120 degrees apart in matching pairs, which is why a straight six is so smooth.", delegate
        {
            Kit.Boss("Main journal 1", Pl.Front, 270, 294, delegate { Kit.Circ(0, 0, Geo.MainR); }); Webs();
            Kit.TurnZ("Nose", false, 293, 0, 293, 25, 316, 25, 316, 20, 379, 20, 380, 19, 380, 0);
            Kit.Boss("Flywheel flange", Pl.Front, -316, -298, delegate { Kit.Circ(0, 0, 42); });
            Kit.Cut("Flywheel bolt threads", Pl.Front, -320, -300, delegate { Holes(0, 0, 30, 5, 8, 0); });
            Kit.Cut("Pulley bolt thread", Pl.Front, 340, 390, delegate { Kit.Circ(0, 0, 8); });
        });
        MainCap = Def("Main_Bearing_Cap", "Main bearing cap", CastIron, Forged, "Seven of these hold the crankshaft up into the block. Every explosion tries to push it out through them.", delegate
        {
            Kit.Boss("Cap", Pl.Front, -Web, Web, delegate { Kit.Poly(-57.95, 0, 57.95, 0, 57.95, -36, 51, -44, -51, -44, -57.95, -36); });
            Kit.Cut("Bearing seat", Pl.Front, -20, 20, delegate { Kit.Circ(0, 0, 33); }); Kit.Cut("Bolt holes", Pl.Top, -50, 5, delegate { Kit.Circ(MainBoltX, 0, 5.2); Kit.Circ(-MainBoltX, 0, 5.2); });
        });
        MainBolt = Def("Main_Cap_Bolt", "Main cap bolt", St, Dark, "Two for each main cap. Thread not modelled.", delegate { Bolt(5, 88, 15, 7); });
        Piston = Def("Piston", "Piston", Al, Alloy, "Takes the push of the burning fuel. The shallow dish on top makes room for turbo boost and sets the 8.5:1 compression.", PistonBody);
        Ring1 = Def("Top_Piston_Ring", "Top piston ring", CastIron, Red, "Springs out against the cylinder wall and keeps the burning gas above the piston.", delegate { PistonRing(25.77, 1.2); });
        Ring2 = Def("Second_Piston_Ring", "Second piston ring", CastIron, Orange, "A back-up seal that also scrapes oil down.", delegate { PistonRing(20.77, 1.2); });
        RingOil = Def("Oil_Ring", "Oil ring", CastIron, Gold, "Wipes the cylinder wall so oil doesn't get burned. A real one is three thin pieces; this is one.", delegate { PistonRing(13.65, 2.8); });
        Pin = Def("Piston_Pin", "Piston pin", St, Steel, "The hinge between the piston and its rod.", delegate { Kit.Boss("Tube", Pl.Front, -30, 30, delegate { Kit.Circ(0, 0, Geo.WristR); Kit.Circ(0, 0, 6.5); }); });
        Clip = Def("Pin_Snap_Ring", "Pin snap ring", St, Blue, "Springy clip that stops the piston pin sliding out into the cylinder wall.", delegate { Kit.Boss("Ring", Pl.Front, -0.6, 0.6, delegate { Kit.Circ(0, 0, 11.85); Kit.Circ(0, 0, 9.9); }); Kit.Cut("Gap", Pl.Front, -5, 5, delegate { Kit.Rect(-3, -20, 3, -5); }); });
        Rod = Def("Connecting_Rod", "Connecting rod", St, Forged, "Joins the piston to the crankshaft. 142 mm between the centres of its two holes.", RodBody);
        Bush = Def("Rod_Bushing", "Rod bushing", Bz, Bronze, "Bronze sleeve the piston pin turns in.", delegate { Kit.Boss("Sleeve", Pl.Front, -RodHalf, RodHalf, delegate { Kit.Circ(0, 0, 12.5); Kit.Circ(0, 0, 11.01); }); });
        RodShell = Def("Rod_Bearing_Shell", "Rod bearing shell", Bz, Bronze, "Half of the smooth bearing where the rod grips the crankshaft.", delegate { Kit.Boss("Half shell", Pl.Front, -12, 12, delegate { HalfRing(Geo.PinR + 0.015, 27.5); }); });
        RodCap = Def("Rod_Cap", "Rod cap", St, Forged, "The bottom half of the rod's big end. It comes off so the rod can go around the crankshaft.", delegate
        {
            Kit.Boss("Cap", Pl.Front, -RodHalf, RodHalf, delegate { Kit.Poly(-42, 0, 42, 0, 42, -27, 27, -27, 22, -38, -22, -38, -27, -27, -42, -27); });
            Kit.Cut("Bearing seat", Pl.Front, -20, 20, delegate { Kit.Circ(0, 0, 27.5); }); Kit.Cut("Bolt holes", Pl.Top, -50, 5, delegate { Kit.Circ(BoltX, 0, 4.3); Kit.Circ(-BoltX, 0, 4.3); });
        });
        RodBolt = Def("Rod_Bolt", "Rod bolt", St, Dark, "Two for each rod. Among the hardest-working bolts in the engine. Thread not modelled.", delegate { Bolt(4.1, 46, 12, 8); });
        FrontCover = Def("Front_Cover", "Front cover", Al, Alloy, "Closes the front of the block. On the real engine the oil pump lives in here; mine is just the cover.", delegate
        {
            Kit.Boss("Plate", Pl.Front, BlockFront, 313, delegate { Kit.Poly(-108, Rail, 108, Rail, 108, 60, 66, 102, -66, 102, -108, 60); Kit.Circ(0, 0, 25.4); });
            Kit.Boss("Pump housing", Pl.Front, 313, 317, delegate { Kit.Circ(0, 0, 46); Kit.Circ(0, 0, 25.4); });
            TimingHoles(305, 320, Geo.PinFixed(0), Geo.PinFixed(1));
        });
        RearSeal = Def("Rear_Seal_Plate", "Rear seal plate", Al, Alloy, "Keeps the oil in where the crankshaft comes out of the back.", delegate { Kit.Boss("Plate", Pl.Front, -309, Rear, delegate { Kit.Poly(-108, Rail, 108, Rail, 108, 50, 72, 86, -72, 86, -108, 50); Kit.Circ(0, 0, 42.3); }); });
        PanTop = Def("Upper_Oil_Pan", "Upper oil pan", Al, Alloy, "Bolts to the bottom of the block and stiffens it.", delegate
        {
            Kit.Boss("Tray", Pl.Front, -309, 313, delegate { Kit.Poly(-117, Rail, 117, Rail, 117, Rail - 10, 104, Rail - 10, 104, PanFloor, -104, PanFloor, -104, Rail - 10, -117, Rail - 10); });
            Kit.Cut("Inside", Pl.Top, PanFloor + 7, Rail + 5, delegate { Kit.Rect(-96, -290, 96, 292); });
            Kit.Cut("Way down to the sump", Pl.Top, PanFloor - 5, PanFloor + 10, delegate { Kit.Rect(-76, -205, 76, 45); });
            Kit.Cut("Bolt holes", Pl.Top, Rail - 20, Rail + 5, delegate { PanBolts(3.2); });
        });
        PanLow = Def("Lower_Oil_Pan", "Lower oil pan", Mild, Dark, "The sump. Oil collects here before the pump sends it round again.", delegate
        {
            Kit.Boss("Flange", Pl.Top, PanFloor - 4, PanFloor, delegate { Kit.Rect(-100, -228, 100, 68); }); Kit.Boss("Sump", Pl.Top, -188, PanFloor - 4, delegate { Kit.Rect(-84, -213, 84, 53); });
            Kit.Cut("Inside", Pl.Top, -185, PanFloor + 5, delegate { Kit.Rect(-81, -210, 81, 50); }); Kit.Boss("Drain plug", Pl.Right, 84, 92, delegate { Hex(-60, -172, 19); });
        });
        PanBolt = Def("Oil_Pan_Bolt", "Oil pan bolt", St, Dark, "Sixteen hold the upper oil pan on, the same as the real one. Thread not modelled.", delegate { Bolt(3, 17, 9, 5); });

        // ----- top end -----
        HeadGasket = Def("Head_Gasket", "Head gasket", Mild, Teal, "A 1 mm sheet that seals the block to the head, with holes for the cylinders, bolts and coolant. Turbo engines live or die by it.", delegate
        {
            Kit.Boss("Sheet", Pl.Top, Geo.Deck, Geo.HeadY, delegate { Kit.Rect(-70, Rear, 70, BlockFront); Each(delegate(double z) { Kit.Circ(0, z, Geo.GasketR); }); });
            Kit.Cut("Bolt holes", Pl.Top, Geo.Deck - 5, Geo.HeadY + 5, delegate { for (int k = 0; k < 7; k++) foreach (double x in new double[] { -HeadBoltX, HeadBoltX }) Kit.Circ(x, HeadBoltZ(k), 6); });
            Kit.Cut("Coolant holes", Pl.Top, Geo.Deck - 5, Geo.HeadY + 5, delegate { Each(delegate(double z) { foreach (double x in new double[] { -53.5, 53.5 }) foreach (double d in new double[] { -10, 10 }) Kit.Circ(x, z + d, 4); }); });
        });
        Head = Def("Cylinder_Head", "Cylinder head", Al, Alloy, "Sits on top of the block. Each cylinder has a tent-shaped roof with two intake valves on one side, two exhaust valves on the other, and the spark plug in the middle.", HeadBody);
        HeadBolt = Def("Head_Bolt", "Head bolt", St, Dark, "Fourteen clamp the head down through the gasket, the same number as the real one. Thread not modelled.", delegate { Bolt(5.5, 140, 16, 9); });
        InGuide = Def("Intake_Valve_Guide", "Intake valve guide", Bz, Bronze, "Smooth tube that keeps the valve moving straight.", delegate { Kit.Boss("Tube", Pl.Front, 29.5, 68, delegate { Kit.Circ(0, 0, 5.52); Kit.Circ(0, 0, 3.01); }); });
        ExGuide = Def("Exhaust_Valve_Guide", "Exhaust valve guide", Bz, Bronze, "A little longer than the intake one, to carry more heat out of the hot valve.", delegate { Kit.Boss("Tube", Pl.Front, 27.5, 68, delegate { Kit.Circ(0, 0, 5.52); Kit.Circ(0, 0, 3.01); }); });
        InValve = Def("Intake_Valve", "Intake valve", St, Blue, "Opens to let air and fuel in. 33.6 mm across, bigger than the exhaust valve because air is harder to pull in than to push out.", delegate { ValveBody(Geo.InR, Geo.InLen); });
        ExValve = Def("Exhaust_Valve", "Exhaust valve", St, Red, "Opens to let the burnt gas out. 29 mm across.", delegate { ValveBody(Geo.ExR, Geo.ExLen); });
        Spring = Def("Valve_Spring", "Valve spring", St, Teal, "Snaps the valve shut again after the cam has pushed it open.", delegate { Kit.Spring(SpringHeight, 10.8, 1.7, 6); Kit.Cut("Ground ends", Pl.Front, SpringHeight, SpringHeight + 20, delegate { Kit.Circ(0, 0, 20); }); Kit.Cut("Ground end below", Pl.Front, -20, 0, delegate { Kit.Circ(0, 0, 20); }); });
        Retainer = Def("Spring_Retainer", "Spring retainer", St, Steel, "Plate the spring pushes against at the top.", Retained);
        Keeper = Def("Valve_Keeper", "Valve keeper", St, Gold, "Two tiny half cones lock the retainer to the valve. 48 of them, each about the size of a grain of rice.", delegate
        {
            Kit.TurnZ("Cone with a ridge", false, -10, 3, -10, 4.13125, -2, 5.27125, -2, 3, -5.1, 3, -5.1, 2.5, -6.4, 2.5, -6.4, 3);
            Kit.Cut("Split", Pl.Right, -10, 0.1, delegate { Kit.Rect(-20, -10, 5, 10); });
        });
        Lifter = Def("Valve_Lifter", "Valve lifter", St, Forged, "Upside-down cup between the cam and the valve. It takes the sideways rubbing so the valve doesn't have to.", delegate { Kit.TurnZ("Cup", false, 0, 0, 3, 0, 3, 14.1, 4.5, 14.1, 4.5, 15.485, -20.5, 15.485, -20.5, 13.3, 0, 13.3); });
        InShim = Def("Intake_Shim", "Intake shim", St, White, "Hardened disc the cam rubs on. Mechanics swap in a thicker or thinner one to set the gap. This one is 3.15 mm.", delegate { Kit.Boss("Disc", Pl.Front, Geo.Crown, Geo.Crown + Geo.InShim, delegate { Kit.Circ(0, 0, 14); }); });
        ExShim = Def("Exhaust_Shim", "Exhaust shim", St, White, "The same thing for the exhaust side, 2.60 mm thick.", delegate { Kit.Boss("Disc", Pl.Front, Geo.Crown, Geo.Crown + Geo.ExShim, delegate { Kit.Circ(0, 0, 14); }); });
        InCam = Def("Intake_Camshaft", "Intake camshaft", CastIron, Steel, "Twelve egg-shaped lobes, one per intake valve. As each nose comes round it pushes its valve open by 8.25 mm.", delegate { CamShaft(true); });
        ExCam = Def("Exhaust_Camshaft", "Exhaust camshaft", CastIron, Steel, "The same job for the exhaust valves, with 8.40 mm of lift.", delegate { CamShaft(false); });
        CamCap = Def("Cam_Bearing_Cap", "Cam bearing cap", Al, Alloy, "Fourteen of these hold the camshafts down against the valve springs.", delegate
        {
            Kit.Boss("Cap", Pl.Front, -7.8, 7.8, delegate { Kit.Poly(-29, 0, 29, 0, 29, 10, 15, 10, 12, 21, -12, 21, -15, 10, -29, 10); });
            Kit.Cut("Bearing seat", Pl.Front, -20, 20, delegate { Kit.Circ(0, 0, 14.5); }); Kit.Cut("Bolt holes", Pl.Top, -5, 30, delegate { Kit.Circ(CapBoltX, 0, 3.2); Kit.Circ(-CapBoltX, 0, 3.2); });
        });
        CamCapBolt = Def("Cam_Cap_Bolt", "Cam cap bolt", St, Dark, "Two for each cam cap. Thread not modelled.", delegate { Bolt(3, 32, 10, 5); });
        Plug = Def("Spark_Plug", "Spark plug", Mild, White, "One per cylinder, right in the middle of the roof so the flame spreads evenly.", delegate
        {
            Kit.TurnZ("Shell and insulator", false, 0, 0, 0, 6.3, 0.7, 7, 14.5, 7, 14.5, 10, 24, 10, 24, 7, 38, 5, 47, 4, 47, 3, 51, 3, 51, 0); Kit.Boss("Hex", Pl.Front, 14.5, 22, delegate { Hex(0, 0, 20); }); Kit.Boss("Electrode", Pl.Front, -1.5, 0, delegate { Kit.Circ(0, 0, 1.2); });
        });
        Coil = Def("Ignition_Coil", "Ignition coil", Al, Dark, "Turns 12 volts into the thousands needed for a spark. One sits right on top of each plug.", delegate
        {
            Kit.Boss("Boot", Pl.Front, 26, 66, delegate { Kit.Circ(0, 0, 10); }); Kit.Boss("Coil body", Pl.Front, 65.6, 92, delegate { Kit.Slot(-16, -30, 16, 16, 5); });
            Kit.Cut("Plug socket", Pl.Front, 20, 55, delegate { Kit.Circ(0, 0, 7.2); });
        });
        InCover = Def("Intake_Cam_Cover", "Intake cam cover", Al, Red, "Keeps the oil in and the dirt out. It has the oil filler neck.", delegate { CamCover(1); });
        ExCover = Def("Exhaust_Cam_Cover", "Exhaust cam cover", Al, Red, "The matching cover on the hot side.", delegate { CamCover(-1); });
        OilCap = Def("Oil_Filler_Cap", "Oil filler cap", Rub, Dark, "Twist off to top up the oil.", delegate { Kit.Boss("Cap", Pl.Top, 0, 9, delegate { Hex(0, 0, 44); }); Kit.Boss("Plug", Pl.Top, -8, 0, delegate { Kit.Circ(0, 0, 15.9); }); });

        // ----- timing drive -----
        CamPulley = Def("Cam_Pulley", "Cam pulley", Al, Gold, "48 teeth, twice as many as the crank pulley. That is what makes the cams turn once for every two turns of the crank.", delegate
        {
            Kit.Boss("Toothed wheel", Pl.Front, 0, 24, delegate { Kit.Poly(Geo.Pulley(Geo.CamTeeth)); }); Kit.Cut("Shaft hole", Pl.Front, -5, 30, delegate { Kit.Circ(0, 0, 12.02); });
            Kit.Cut("Recess", Pl.Front, 14, 30, delegate { Kit.Circ(0, 0, 50); Kit.Circ(0, 0, 20); }); Kit.Cut("Windows", Pl.Front, -5, 30, delegate { Holes(0, 0, 35, 11, 5, 18 * Geo.Deg); });
        });
        CamPulleyBolt = Def("Cam_Pulley_Bolt", "Cam pulley bolt", St, Dark, "Clamps the pulley to the camshaft. Thread not modelled.", delegate { Kit.TurnZ("Shank and washer", false, -22, 0, -22, 5, 0, 5, 0, 17, 3, 17, 3, 0); Kit.Boss("Hex head", Pl.Front, 3, 11, delegate { Hex(0, 0, 17); }); });
        CrankGear = Def("Crank_Timing_Pulley", "Crank timing pulley", St, Gold, "24 teeth. It drives the timing belt.", delegate { Kit.Boss("Toothed wheel", Pl.Front, 0, 24, delegate { Kit.Poly(Geo.Pulley(Geo.CrankTeeth)); }); Kit.Boss("Belt guide", Pl.Front, 24, 26, delegate { Kit.Circ(0, 0, 34); }); Kit.Cut("Shaft hole", Pl.Front, -5, 30, delegate { Kit.Circ(0, 0, 20.02); }); });
        Tensioner = Def("Belt_Tensioner_Pulley", "Belt tensioner pulley", St, Steel, "Smooth wheel that pushes on the back of the belt to keep it tight, so it can't skip a tooth.", delegate { Kit.TurnZ("Wheel", false, 0, 8.02, 0, 14, 5, 14, 5, 22, 0, 22, 0, Geo.IdlerR - 0.1, 24, Geo.IdlerR - 0.1, 24, 22, 19, 22, 19, 14, 24, 14, 24, 8.02); });
        TensionerBolt = Def("Tensioner_Bolt", "Tensioner bolt", St, Dark, "The tensioner wheel turns on this. Thread not modelled.", delegate { Kit.TurnZ("Shouldered bolt", false, -49, 0, -49, 5, -24, 5, -24, 8, 0.05, 8, 0.05, 13, 3, 13, 3, 0); Kit.Boss("Hex head", Pl.Front, 3, 9, delegate { Hex(0, 0, 14); }); });
        Belt = Def("Timing_Belt", "Timing belt", Rub, Dark, "142 teeth. It ties the cams to the crank, so the valves always open at the right moment.", delegate { Kit.Boss("Toothed belt", Pl.Front, BeltZ + 1, BeltZ + 23, delegate { Kit.Poly(Geo.BeltBack()); Kit.Poly(Geo.BeltShape(0)); }); });
        CrankPulley = Def("Crank_Pulley", "Crank pulley", Mild, Dark, "Drives the belt for the alternator and water pump. A layer of rubber inside the real one soaks up vibration.", delegate
        { Kit.TurnZ("Grooved wheel", false, 0, 20.02, 0, 74, 4, 74, 6, 70, 8, 74, 10, 70, 12, 74, 14, 70, 16, 74, 18, 70, 20, 74, 24, 74, 24, 62, 14, 58, 14, 36, 32, 33, 32, 20.02); TimingHoles(-5, 40, Geo.PinTurning(0), Geo.PinTurning(1)); });
        CrankBolt = Def("Crank_Pulley_Bolt", "Crank pulley bolt", St, Dark, "One big bolt. The manual asks for 324 N m, about three times as tight as a wheel nut. Thread not modelled.", delegate { Kit.TurnZ("Shank and washer", false, -30, 0, -30, 8, 0, 8, 0, 26, 5, 26, 5, 0); Kit.Boss("Hex head", Pl.Front, 5, 17, delegate { Hex(0, 0, 22); }); });
        Flywheel = Def("Flywheel", "Flywheel", Mild, Steel, "Heavy disc that smooths out the pushes and carries the clutch.", delegate
        { Kit.TurnZ("Disc", false, -316, 14, -316, 142, -330, 142, -330, 132, -342, 130, -342, 72, -332, 68, -332, 44, -326, 44, -326, 14); Kit.Cut("Bolt holes", Pl.Front, -350, -310, delegate { Holes(0, 0, 30, 5.2, 8, 0); }); Kit.Cut("Clutch bolt holes", Pl.Front, -350, -322, delegate { Holes(0, 0, 118, 4, 6, 0); }); });
        FlywheelBolt = Def("Flywheel_Bolt", "Flywheel bolt", St, Dark, "Eight hold the flywheel on, the same number as the real one. Thread not modelled.", delegate { Bolt(5, 24, 14, 6); });

        // ----- breathing -----
        InManifold = Def("Intake_Manifold", "Intake manifold", Al, Alloy, "Shares the squeezed air from the turbos between the six cylinders. The shape is my own.", delegate
        {
            Kit.Boss("Flange", Pl.Right, 96, 106, delegate { Kit.Slot(-285, 243, 285, 281, 8); }); Kit.Boss("Six runners", Pl.Right, 104, 178, delegate { Each(delegate(double z) { Oval(z, 243.5, 279.5, 36); }); });
            Kit.Boss("Air chamber", Pl.Front, -285, 285, delegate { Kit.Circ(205, 268, 44); }); Kit.Boss("Throttle neck", Pl.Front, 284, 318, delegate { Kit.Circ(205, 268, 33); }); Kit.Boss("Throttle flange", Pl.Front, 318, 326, delegate { Kit.Slot(163, 226, 247, 310, 10); });
            Kit.Cut("Inside the runners", Pl.Right, 90, 190, delegate { Each(delegate(double z) { Kit.Slot(z - 32, 247, z + 32, 276, 13); }); }); Kit.Cut("Inside the chamber", Pl.Front, -281, 281, delegate { Kit.Circ(205, 268, 40); }); Kit.Cut("Throttle opening", Pl.Front, 275, 330, delegate { Kit.Circ(205, 268, 29); });
            Kit.Cut("Stud holes", Pl.Right, 90, 110, delegate { for (int k = 1; k < 6; k++) Kit.Circ(Geo.MainZ(k), 262, 4.2); });
        });
        ExManifold = Def("Exhaust_Manifold", "Exhaust manifold", CastIron, Rust, "Collects the hot gas from all six cylinders and aims it at the two turbos.", delegate
        {
            Kit.Boss("Flange", Pl.Right, -106, -96, delegate { Kit.Slot(-285, 243, 285, 281, 8); }); Kit.Boss("Six runners", Pl.Right, -140, -104, delegate { Each(delegate(double z) { Oval(z, 243.5, 279.5, 36); }); });
            Kit.Boss("Collector", Pl.Front, -272, 272, delegate { Kit.Circ(TurboX, 256, 29); });
            foreach (double z in TurboZ) { Kit.Boss("Turbo neck " + z, Pl.Top, 212, 240, delegate { Kit.Circ(TurboX, z, 22); }); Kit.Boss("Turbo flange " + z, Pl.Top, 205, 213, delegate { Kit.Rect(TurboX - 30, z - 30, TurboX + 30, z + 30); }); }
            Kit.Cut("Inside the runners", Pl.Right, -152, -90, delegate { Each(delegate(double z) { Kit.Slot(z - 32, 247, z + 32, 276, 13); }); }); Kit.Cut("Inside the collector", Pl.Front, -267, 267, delegate { Kit.Circ(TurboX, 256, 24); });
            Kit.Cut("Inside the necks", Pl.Top, 200, 256, delegate { foreach (double z in TurboZ) Kit.Circ(TurboX, z, 17); });
            Kit.Cut("Stud holes", Pl.Right, -110, -90, delegate { for (int k = 1; k < 6; k++) Kit.Circ(Geo.MainZ(k), 262, 4.2); });
        });
        TurbineHouse = Def("Turbine_Housing", "Turbine housing", CastIron, Rust, "Hot side of the turbo. Exhaust gas swirls in here, spins the wheel and leaves through the back.", delegate
        {
            Kit.TurnZ("Hollow shell", false, -48, 21, -48, 27, -24, 28, -19, 46, 18, 46, 22, 34, 22, 15, 13, 15, 13, 40, -13, 40, -13, 24.5); Kit.Boss("Inlet neck", Pl.Top, 43, 50, delegate { Kit.Circ(0, 0, 18.5); });
            Kit.Boss("Inlet flange", Pl.Top, 47, 55, delegate { Kit.Rect(-30, -30, 30, 30); }); Kit.Cut("Inlet hole", Pl.Top, 30, 60, delegate { Kit.Circ(0, 0, 12.5); });
        });
        TurboCentre = Def("Turbo_Centre", "Turbo centre section", CastIron, Iron, "Holds the turbo's shaft on a film of oil and keeps the hot side away from the cold side.", delegate
        { Kit.TurnZ("Body", false, 22, 5.03, 22, 32, 28, 32, 31, 21, 48, 21, 51, 32, 57, 32, 57, 5.03); Kit.Boss("Oil feed", Pl.Top, 15, 30, delegate { Hex(0, 39.5, 14); }); Kit.Boss("Oil drain", Pl.Top, -30, -15, delegate { Kit.Circ(0, 39.5, 8); }); });
        CompressorHouse = Def("Compressor_Housing", "Compressor housing", Al, Alloy, "Cold side of the turbo. The spinning wheel throws air outward, which squeezes it before it goes to the engine.", delegate
        { Kit.TurnZ("Hollow shell", false, 57, 7, 57, 36, 60, 50, 90, 50, 96, 34, 122, 32, 122, 27, 98, 23.5, 87, 23.5, 87, 44, 63, 44, 63, 7); Kit.Boss("Outlet", Pl.Top, -78, -47, delegate { Kit.Circ(0, 75, 16); }); Kit.Cut("Outlet hole", Pl.Top, -80, -30, delegate { Kit.Circ(0, 75, 11.5); }); });
        TurboWheel = Def("Turbo_Shaft_And_Wheels", "Turbo shaft and wheels", St, Blue, "Two fans on one shaft. Exhaust spins one end, and the other end pumps air. A real one can pass 100,000 turns a minute.", delegate
        {
            Kit.TurnZ("Shaft and hubs", false, -16, 0, -16, 6, -10, 8, 11, 14, 12, 14, 12, 5, 64.5, 5, 64.5, 16, 66, 16, 88, 6, 94, 5, 94, 0);
            Blades(-11, 11, 4, 23, 10); Blades(65.5, 85, 4, 22.5, 12);
        });
    }
}

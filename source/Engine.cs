// Puts the parts together, then checks fit and motion.
//
// Everything that moves as one piece is a group: the crankshaft, each rod, each piston, each valve, each camshaft.
// A group is saved as its own small assembly. Pose() says where it is at any crank angle, straight from Geometry.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public class Spot { public Part P; public double[] Pos, Rot; public int Step; }                       // a part inside its group
public class Unit { public string Kind, Id; public int N, E; public IComponent2 C; }                   // a group inside the engine

public static class Engine
{
    public static Dictionary<string, List<Spot>> Kinds = new Dictionary<string, List<Spot>>();
    public static List<Unit> Units = new List<Unit>();
    public static readonly string[] Files = { "crank", "Crankshaft_Assembly", "rod", "Rod_Assembly", "piston", "Piston_Assembly", "in", "Intake_Valve_Assembly", "ex", "Exhaust_Valve_Assembly", "incam", "Intake_Cam_Assembly", "excam", "Exhaust_Cam_Assembly" };
    public static string[] Steps = { "Pistons and rods", "Cylinder block", "Main bearings", "Crankshaft", "Main caps", "Pistons go in", "Covers, pans and flywheel", "Head gasket", "Cylinder head", "Camshafts", "Timing belt", "Spark plugs and coils", "Cam covers", "Manifolds and turbos" };
    static CultureInfo ci = CultureInfo.InvariantCulture;

    // Rows are where the part's X, Y and Z axes end up.
    static double[] Spin(double a) { double c = Math.Cos(a), s = Math.Sin(a); return new double[] { c, s, 0, -s, c, 0, 0, 0, 1 }; }
    static double[] Aim(double[] x, double[] z) { return new double[] { x[0], x[1], x[2], z[1] * x[2] - z[2] * x[1], z[2] * x[0] - z[0] * x[2], z[0] * x[1] - z[1] * x[0], z[0], z[1], z[2] }; }
    static readonly double[] Straight = { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, Over = { -1, 0, 0, 0, -1, 0, 0, 0, 1 };   // Over = half turn about Z
    static readonly double[] Up = Aim(new double[] { 1, 0, 0 }, new double[] { 0, 1, 0 }), Down = Aim(new double[] { 1, 0, 0 }, new double[] { 0, -1, 0 }), Back = Aim(new double[] { 1, 0, 0 }, new double[] { 0, 0, -1 });
    static void Put(string kind, int step, Part p, double x, double y, double z, double[] rot)
    { if (!Kinds.ContainsKey(kind)) Kinds[kind] = new List<Spot>(); Spot s = new Spot(); s.P = p; s.Pos = new double[] { x, y, z }; s.Rot = rot; s.Step = step; Kinds[kind].Add(s); }
    static void AddUnit(string kind, string id, int n, int e) { Unit u = new Unit(); u.Kind = kind; u.Id = id; u.N = n; u.E = e; Units.Add(u); }

    public static void Define()
    {
        double w = Shop.Web; int[] ends = { 1, -1 };
        Put("block", 2, Shop.Block, 0, 0, 0, Straight);
        for (int k = 0; k < 7; k++) Put("block", 3, Shop.MainShell, 0, 0, Geo.MainZ(k), Straight);
        Put("block", 3, Shop.Thrust, 0, 0, w, Straight); Put("block", 3, Shop.Thrust, 0, 0, -w - 1.96, Straight);
        Put("block", 5, Shop.Thrust, 0, 0, w, Over); Put("block", 5, Shop.Thrust, 0, 0, -w - 1.96, Over);
        for (int k = 0; k < 7; k++) { double z = Geo.MainZ(k); Put("block", 5, Shop.MainShell, 0, 0, z, Over); Put("block", 5, Shop.MainCap, 0, 0, z, Straight); foreach (int e in ends) Put("block", 5, Shop.MainBolt, e * Shop.MainBoltX, -44, z, Down); }
        Put("block", 7, Shop.FrontCover, 0, 0, 0, Straight); Put("block", 7, Shop.RearSeal, 0, 0, 0, Straight); Put("block", 7, Shop.PanTop, 0, 0, 0, Straight); Put("block", 7, Shop.PanLow, 0, 0, 0, Straight);
        foreach (double z in Shop.PanBoltZ) foreach (int e in ends) Put("block", 7, Shop.PanBolt, e * 112, Shop.Rail - 10, z, Down);
        Put("block", 8, Shop.HeadGasket, 0, 0, 0, Straight); Put("block", 9, Shop.Head, 0, 0, 0, Straight);
        for (int k = 0; k < 7; k++) foreach (int e in ends) Put("block", 9, Shop.HeadBolt, e * Shop.HeadBoltX, Shop.HeadBoltSeat, Shop.HeadBoltZ(k), Up);
        foreach (int s in ends) for (int n = 1; n <= 6; n++) foreach (int e in ends)
        {
            double[] r = ValveFrame(s), a = Geo.Along(s, 0, 0), b = Geo.Along(s, Shop.SpringSeat + (s > 0 ? 0 : Geo.ExLen - Geo.InLen), 0); double z = Geo.CylZ(n) + e * Geo.ValveZ;
            Put("block", 9, s > 0 ? Shop.InGuide : Shop.ExGuide, a[0], a[1], z, r); Put("block", 9, Shop.Spring, b[0], b[1], z, r); AddUnit(s > 0 ? "in" : "ex", (s > 0 ? "in" : "ex") + n + (e > 0 ? "a" : "b"), n, e);
        }
        foreach (int s in ends) for (int k = 0; k < 7; k++)
        { double z = Shop.CamBearingZ(k); Put("block", 10, Shop.CamCap, s * Geo.CamX, Geo.CamY, z, Straight); foreach (int e in ends) Put("block", 10, Shop.CamCapBolt, s * Geo.CamX + e * Shop.CapBoltX, Geo.CamY + 10, z, Up); }
        Put("block", 11, Shop.Tensioner, Geo.IdlerX, Geo.IdlerY, Shop.BeltZ, Straight); Put("block", 11, Shop.TensionerBolt, Geo.IdlerX, Geo.IdlerY, Shop.BeltZ + 24, Straight); Put("block", 11, Shop.Belt, 0, 0, 0, Straight);
        for (int n = 1; n <= 6; n++) { Put("block", 12, Shop.Plug, 0, Geo.HeadY + Geo.Roof, Geo.CylZ(n), Up); Put("block", 12, Shop.Coil, 0, Geo.HeadY + Geo.Roof, Geo.CylZ(n), Up); }
        Put("block", 13, Shop.InCover, 0, 0, 0, Straight); Put("block", 13, Shop.ExCover, 0, 0, 0, Straight); Put("block", 13, Shop.OilCap, Geo.CamX, Geo.CamY + 54, 235, Straight);
        Put("block", 14, Shop.InManifold, 0, 0, 0, Straight); Put("block", 14, Shop.ExManifold, 0, 0, 0, Straight);
        foreach (double z in Shop.TurboZ) foreach (Part p in new Part[] { Shop.TurbineHouse, Shop.TurboCentre, Shop.CompressorHouse, Shop.TurboWheel }) Put("block", 14, p, Shop.TurboX, Shop.TurboY, z, Straight);

        Put("crank", 4, Shop.Crank, 0, 0, 0, Straight); AddUnit("crank", "crank", 0, 0);
        Put("crank", 7, Shop.Flywheel, 0, 0, 0, Straight); for (int k = 0; k < 8; k++) Put("crank", 7, Shop.FlywheelBolt, 30 * Math.Cos(k * Math.PI / 4), 30 * Math.Sin(k * Math.PI / 4), -326, Back);
        Put("crank", 11, Shop.CrankGear, 0, 0, Shop.BeltZ, Spin(Geo.Phase(0))); Put("crank", 11, Shop.CrankPulley, 0, 0, 348, Straight); Put("crank", 11, Shop.CrankBolt, 0, 0, 380, Straight);
        for (int n = 1; n <= 6; n++) { AddUnit("piston", "piston" + n, n, 0); AddUnit("rod", "rod" + n, n, 0); }
        foreach (Part p in new Part[] { Shop.Piston, Shop.Ring1, Shop.Ring2, Shop.RingOil, Shop.Pin }) Put("piston", 6, p, 0, 0, 0, Straight); foreach (int e in ends) Put("piston", 6, Shop.Clip, 0, 0, 30.8 * e, Straight);
        Put("rod", 6, Shop.Rod, 0, 0, 0, Straight); Put("rod", 6, Shop.Bush, 0, Geo.Rod, 0, Straight); Put("rod", 6, Shop.RodShell, 0, 0, 0, Straight); Put("rod", 6, Shop.RodShell, 0, 0, 0, Over); Put("rod", 6, Shop.RodCap, 0, 0, 0, Straight);
        foreach (int e in ends) Put("rod", 6, Shop.RodBolt, e * Shop.BoltX, -27, 0, Down);
        foreach (string v in new string[] { "in", "ex" })
        {
            double tip = v == "in" ? Geo.InLen : Geo.ExLen; Put(v, 9, v == "in" ? Shop.InValve : Shop.ExValve, 0, 0, 0, Straight);
            Put(v, 9, Shop.Retainer, 0, 0, tip, Straight); Put(v, 9, Shop.Keeper, 0, 0, tip, Straight); Put(v, 9, Shop.Keeper, 0, 0, tip, Over); Put(v, 9, Shop.Lifter, 0, 0, tip, Straight); Put(v, 9, v == "in" ? Shop.InShim : Shop.ExShim, 0, 0, tip, Straight);
        }
        foreach (string v in new string[] { "incam", "excam" })
        { Put(v, 10, v == "incam" ? Shop.InCam : Shop.ExCam, 0, 0, 0, Straight); Put(v, 11, Shop.CamPulley, 0, 0, Shop.BeltZ, Spin(Geo.Phase(v == "incam" ? 2 : 1))); Put(v, 11, Shop.CamPulleyBolt, 0, 0, Shop.BeltZ + 24, Straight); AddUnit(v, v, 0, 0); }
        foreach (Spot s in Kinds["block"]) s.P.Qty++; foreach (Unit u in Units) foreach (Spot s in Kinds[u.Kind]) s.P.Qty++;
    }
    static double[] ValveFrame(int side) { double s = Math.Sin(Geo.Lean), c = Math.Cos(Geo.Lean); return Aim(new double[] { side * c, -s, 0 }, new double[] { side * s, c, 0 }); }

    // Where a group is when the crank has turned t degrees. slip turns the cams out of time, in crank degrees, for the fault test.
    public static double[] Pose(Unit u, double t, double slip)
    {
        double[] p; switch (u.Kind)
        {
            case "crank": return Pack(Spin(-t * Geo.Deg), new double[3]);
            case "rod": p = Geo.PinAt(u.N, t); return Pack(Spin(Geo.RodTilt(u.N, t)), new double[] { p[0], p[1], Geo.CylZ(u.N) });
            case "piston": return Pack(Straight, new double[] { 0, Geo.WristY(u.N, t), Geo.CylZ(u.N) });
            case "incam": return Pack(Spin(-(t + slip) / 2 * Geo.Deg), new double[] { Geo.CamX, Geo.CamY, 0 });
            case "excam": return Pack(Spin(-(t + slip) / 2 * Geo.Deg), new double[] { -Geo.CamX, Geo.CamY, 0 });
            default: int s = u.Kind == "in" ? 1 : -1; p = Geo.Along(s, -Geo.Lift(s > 0, u.N, t + slip), 0); return Pack(ValveFrame(s), new double[] { p[0], p[1], Geo.CylZ(u.N) + u.E * Geo.ValveZ });
        }
    }
    static double[] Pack(double[] rot, double[] pos) { double[] t = new double[16]; for (int i = 0; i < 9; i++) t[i] = rot[i]; for (int i = 0; i < 3; i++) t[9 + i] = pos[i] / 1000; t[12] = 1; return t; }
    static double[] Join(double[] outer, Spot s)
    {
        double[] t = new double[16]; t[12] = 1;
        for (int k = 0; k < 3; k++) { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) t[3 * i + k] += s.Rot[3 * i + j] * outer[3 * j + k]; t[9 + k] = outer[9 + k]; for (int j = 0; j < 3; j++) t[9 + k] += s.Pos[j] / 1000 * outer[3 * j + k]; }
        return t;
    }
    static readonly double[] Home = Pack(new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, new double[3]);

    // ---------- SolidWorks assemblies ----------
    static string GroupFile(string kind) { return Program.CadFile(Files[Array.IndexOf(Files, kind) + 1] + ".SLDASM"); }
    static string EngineFile { get { return Program.CadFile("00_2JZ_Engine.SLDASM"); } }
    static void Open(string path, int type) { int e = 0, w = 0; Kit.Sw.DocumentVisible(false, type); Kit.Sw.OpenDoc6(path, type, 1, "", ref e, ref w); Kit.Sw.DocumentVisible(true, type); }
    static IModelDoc2 NewAssembly(List<string> files, List<double[]> at)
    {
        foreach (string f in new HashSet<string>(files)) Open(f, f.EndsWith("ASM") ? 2 : 1);
        IModelDoc2 d = (IModelDoc2)Kit.Sw.NewDocument(Kit.Sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateAssembly), 0, 0, 0); Kit.Scratch = d;
        double[] t = new double[16 * files.Count]; string[] cs = new string[files.Count]; for (int i = 0; i < files.Count; i++) { at[i].CopyTo(t, 16 * i); cs[i] = ""; }
        IAssemblyDoc asm = (IAssemblyDoc)d; asm.AddComponents3(files.ToArray(), t, cs); int got = asm.GetComponentCount(true); if (got != files.Count) Kit.Note("has " + got + " pieces, expected " + files.Count);
        return d;
    }
    static IComponent2[] Tops(IModelDoc2 d)   // in the order they were added
    { List<IComponent2> l = new List<IComponent2>(); for (IFeature f = (IFeature)d.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "Reference") l.Add((IComponent2)f.GetSpecificFeature2()); return l.ToArray(); }
    static void Fix(IModelDoc2 d, IEnumerable<IComponent2> cs, bool fix)
    { d.ClearSelection2(true); foreach (IComponent2 c in cs) c.Select4(true, null, false); if (fix) ((IAssemblyDoc)d).FixComponent(); else ((IAssemblyDoc)d).UnfixComponent(); d.ClearSelection2(true); }
    static void Show(IComponent2 c, bool on) { c.Visible = on ? 1 : 0; }
    // Many pieces at once, without a redraw for each.
    static void ShowAll(IModelDoc2 d, IEnumerable<IComponent2> cs, bool on)
    {
        List<IComponent2> l = new List<IComponent2>(cs); if (l.Count == 0) return; Program.Quiet(d, true); d.ClearSelection2(true); d.Extension.MultiSelect2(l.ToArray(), false, null); if (on) d.ShowComponent2(); else d.HideComponent2(); d.ClearSelection2(true); Program.Quiet(d, false);
    }
    static string Pic(string name) { return Path.Combine(Program.Root, "images", "assembly", name + ".png"); }

    // The small assemblies, with a picture as each layer goes on.
    public static void BuildGroups(List<string> only)
    {
        for (int g = 0; g < Files.Length; g += 2)
        {
            string kind = Files[g]; if (only.Count > 0 && !only.Contains(kind)) continue; List<Spot> l = Kinds[kind]; Kit.Current = Files[g + 1]; Program.CloseOurs(EngineFile); Program.CloseOurs(GroupFile(kind));
            List<string> f = new List<string>(); List<double[]> at = new List<double[]>(); foreach (Spot s in l) { f.Add(Program.PartFile(s.P)); at.Add(Join(Home, s)); }
            IModelDoc2 d = NewAssembly(f, at); IComponent2[] c = Tops(d); Fix(d, c, true); Kit.Doc = d; Console.WriteLine("{0}: {1} pieces, {2} clashes", Files[g + 1], c.Length, Clashes(d, true, true, null)); Kit.Look();
            Part[][] layers = kind == "rod" ? new Part[][] { new Part[] { Shop.Rod, Shop.Bush }, new Part[] { Shop.RodShell }, new Part[] { Shop.RodCap, Shop.RodBolt } } : kind == "piston" ? new Part[][] { new Part[] { Shop.Piston }, new Part[] { Shop.Ring1, Shop.Ring2, Shop.RingOil, Shop.Pin, Shop.Clip } }
                : kind == "in" ? new Part[][] { new Part[] { Shop.InValve }, new Part[] { Shop.Retainer, Shop.Keeper }, new Part[] { Shop.Lifter, Shop.InShim } } : new Part[0][];
            foreach (IComponent2 x in c) if (layers.Length > 0) Show(x, false);
            for (int k = 0; k < layers.Length; k++) { for (int i = 0; i < c.Length; i++) if (Array.IndexOf(layers[k], l[i].P) >= 0) Show(c[i], true); Program.Shot(d, Pic((kind == "in" ? "valve" : kind) + "_" + (k + 1)), 1400); }
            Kit.Save(GroupFile(kind)); Kit.Sw.CloseDoc(d.GetTitle());
        }
    }

    // Every single piece as its own component, nothing mated. Used for the step pictures and the full fit check. Not saved.
    static List<int> step; static List<string> who;
    static IModelDoc2 Flat(out IComponent2[] c)
    {
        List<string> f = new List<string>(); List<double[]> at = new List<double[]>(); step = new List<int>(); who = new List<string>();
        Action<string, List<Spot>, double[]> put = delegate(string id, List<Spot> l, double[] pose) { foreach (Spot s in l) { f.Add(Program.PartFile(s.P)); at.Add(Join(pose, s)); step.Add(s.Step); who.Add(id); } };
        put("block", Kinds["block"], Home); foreach (Unit u in Units) put(u.Id, Kinds[u.Kind], Pose(u, 0, 0));
        IModelDoc2 d = NewAssembly(f, at); c = Tops(d); Fix(d, c, true); Console.WriteLine(c.Length + " pieces"); Kit.Doc = d; return d;
    }
    public static void StepPictures(List<string> args)
    {
        Kit.Current = "steps"; System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); IComponent2[] c; IModelDoc2 d = Flat(out c); ShowAll(d, c, false);
        Func<Predicate<int>, List<IComponent2>> some = delegate(Predicate<int> test) { List<IComponent2> l = new List<IComponent2>(); for (int i = 0; i < c.Length; i++) if (test(i)) l.Add(c[i]); return l; };
        List<IComponent2> one = some(delegate(int i) { return who[i] == "piston1" || who[i] == "rod1"; }); ShowAll(d, one, true); View(d, 0.7, 0.35, 1); Program.Shot(d, Pic("step_01"), 1400); ShowAll(d, one, false);
        for (int n = 2; n <= 14; n++)
        {
            ShowAll(d, some(delegate(int i) { return step[i] == n; }), true);
            if (n >= 3 && n <= 5) View(d, 0.65, -0.75, 0.8); else if (n == 2 || n == 6 || n == 8 || n == 9) View(d, 0.75, 0.8, 0.85); else View(d, n == 14 ? -0.9 : 0.8, 0.42, 1);
            Program.Shot(d, Pic("step_" + n.ToString("00")), 1400); Console.WriteLine("step {0}, {1:0} s", n, clock.Elapsed.TotalSeconds);
        }
        View(d, -0.9, 0.42, 1); Program.Shot(d, Path.Combine(Program.Root, "images", "engine_turbo_side.png"), 1600); View(d, 0.95, 0.42, 0.8); Program.Shot(d, Path.Combine(Program.Root, "images", "engine_intake_side.png"), 1600);
        Kit.Sw.CloseDoc(d.GetTitle());
    }
    // All the pieces at once, cylinder 1 at the top: does everything fit?
    public static void Fit() { Kit.Current = "fit"; IComponent2[] c; IModelDoc2 d = Flat(out c); int n = Clashes(d, true, true, null); Console.WriteLine("Clashes with every piece in place: " + n); if (n > 0) Kit.Note(n + " clashes"); Kit.Sw.CloseDoc(d.GetTitle()); }

    // Looks at the model from direction (x, y, z) with Y up.
    static void View(IModelDoc2 d, double x, double y, double z)
    {
        double l = Math.Sqrt(x * x + y * y + z * z); x /= l; y /= l; z /= l; double h = Math.Sqrt(x * x + z * z), rx = z / h, rz = -x / h, ux = -y * x / h, uy = h, uz = -y * z / h;
        double[] t = { rx, ux, x, 0, uy, y, rz, uz, z, 0, 0, 0, 1, 0, 0, 0 };
        ((IModelView)d.ActiveView).Orientation3 = Transform(t); d.ViewZoomtofit2();
    }
    static MathTransform Transform(double[] t) { return (MathTransform)((IMathUtility)Kit.Sw.GetMathUtility()).CreateTransform(t); }
    static void Place(IComponent2 c, double[] t) { c.Transform2 = Transform(t); }

    // ---------- checks ----------
    const double Tiny = 0.2;   // mm3. Curved faces that touch overlap by less than this from rounding.
    // Springs are modelled at their closed length and a rigid part can't squash, so spring against retainer is expected once a valve opens.
    // The belt is drawn standing still, so its teeth only line up with the pulleys every 15 degrees of crank. Between those angles, belt against pulley is not a real clash.
    static bool betweenTeeth = false;
    static bool Squash(string a, string b) { if (betweenTeeth && (a + b).Contains("Timing_Belt") && ((a + b).Contains("Pulley") || (a + b).Contains("Crankshaft_Assembly") || (a + b).Contains("Cam_Assembly"))) return true; return (a.Contains("Valve_Spring") && b.Contains("Retainer")) || (b.Contains("Valve_Spring") && a.Contains("Retainer")) || (a.Contains("Valve_Spring") && b.Contains("Valve_Assembly")) || (b.Contains("Valve_Spring") && a.Contains("Valve_Assembly")); }
    static string Plain(string s) { int i = s.LastIndexOf('-'); return i > 0 ? s.Substring(0, i) : s; }
    static int Clashes(IModelDoc2 d, bool list, bool inside, List<string> names)
    {
        IInterferenceDetectionMgr m = ((IAssemblyDoc)d).InterferenceDetectionManager; m.TreatCoincidenceAsInterference = false; m.TreatSubAssembliesAsComponents = !inside; m.IncludeMultibodyPartInterferences = false;
        object[] found = m.GetInterferences() as object[]; int n = 0; SortedDictionary<string, double[]> pairs = new SortedDictionary<string, double[]>();
        if (found != null) foreach (object o in found)
        {
            IInterference it = (IInterference)o; double v = it.Volume * 1e9; object[] cs = (object[])it.Components; string a = ((IComponent2)cs[0]).Name2, b = ((IComponent2)cs[1]).Name2;
            if (v < Tiny || Squash(a, b)) continue; n++; if (names != null) names.Add(a + " x " + b); string key = Plain(a) + "  x  " + Plain(b); double[] q; if (!pairs.TryGetValue(key, out q)) pairs[key] = q = new double[2]; q[0]++; q[1] = Math.Max(q[1], v);
        }
        m.Done(); if (list) foreach (string k in pairs.Keys) Console.WriteLine("    {0,3} times, up to {1:0.00} mm3   {2}", pairs[k][0], pairs[k][1], k); return n;
    }
    static bool Bolts(Part p) { return p.Name.Contains("Bolt") || p.Name.Contains("Filler") || p.Name.Contains("Turb") || p.Name.Contains("Compressor") || p.Name.Contains("Manifold") || p == Shop.Coil; }
    // Fixed parts one by one and every moving group as a single piece
    static IModelDoc2 Grouped(bool near, out IComponent2[] c, out List<Spot> fixedParts)
    {
        List<string> f = new List<string>(); List<double[]> at = new List<double[]>(); fixedParts = new List<Spot>();
        foreach (Spot s in Kinds["block"]) if (!near || !Bolts(s.P)) { f.Add(Program.PartFile(s.P)); at.Add(Join(Home, s)); fixedParts.Add(s); }
        foreach (Unit u in Units) { f.Add(GroupFile(u.Kind)); at.Add(Pose(u, 0, 0)); }
        if (!near) for (int i = 0; i < 2; i++) { f.Add(HelperFile); at.Add(HelperAt(i)); }
        IModelDoc2 d = NewAssembly(f, at); c = Tops(d); for (int i = 0; i < Units.Count; i++) Units[i].C = c[fixedParts.Count + i]; return d;
    }
    // Turns the engine through two full turns (one whole cycle) and looks for clashes at every step.
    // Works on a copy without mates; saves no CAD. Steps of 15 degrees move the belt by exactly one tooth, so the belt can stay in.
    // Usage: check [from] [to] [step] : several short runs can add to the same table.
    public static void Check(List<string> args)
    {
        Kit.Current = "check"; double from = args.Count > 0 ? double.Parse(args[0], ci) : 0, to = args.Count > 1 ? double.Parse(args[1], ci) : 720, by = args.Count > 2 ? double.Parse(args[2], ci) : 15;
        IComponent2[] c; List<Spot> still; IModelDoc2 d = Grouped(true, out c, out still); Fix(d, c, true); List<IComponent2> move = new List<IComponent2>(); foreach (Unit u in Units) move.Add(u.C); Fix(d, move, false); Program.Quiet(d, true);
        Action<double, double> turn = delegate(double t, double slip) { foreach (Unit u in Units) Place(u.C, Pose(u, t, slip)); };
        if (args.Contains("fault"))
        {
            // Belt jumps teeth, the thing every 2JZ owner fears. Each belt tooth is 15 crank degrees.
            foreach (double teeth in new double[] { 1, 2, 3, 4 }) { List<string> names = new List<string>(); int k = 0; foreach (double t in new double[] { 0, 360, 330, 390 }) { turn(t, teeth * 15); k += Clashes(d, false, false, names); } int vp = names.FindAll(delegate(string s) { return s.Contains("Valve_Assembly") && s.Contains("Piston_Assembly"); }).Count; Console.WriteLine("Belt slipped {0} teeth: {1} clashes, {2} of them valves hitting pistons", teeth, k, vp); if (teeth == 4 && vp == 0) Kit.Note("the check missed a deliberate fault"); }
            Kit.Sw.CloseDoc(d.GetTitle()); return;
        }
        string file = Program.CadFile("motion_and_clash_sweep.csv"); if (from == 0 || !File.Exists(file)) File.WriteAllText(file, "crank_deg,cam_deg,piston1_mm_below_top,intake1_lift_mm,exhaust1_lift_mm,firing_cylinder,clashes\n"); int total = 0;
        System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); StringBuilder o = new StringBuilder();
        for (double t = from; t < to - 1e-9; t += by)
        {
            turn(t, 0); int k = Clashes(d, true, false, null); total += k;
            o.AppendFormat(ci, "{0:0.#},{1:0.##},{2:0.00},{3:0.00},{4:0.00},{5},{6}\n", t, t / 2, Geo.Throw + Geo.Rod - Geo.WristY(1, t), Geo.Lift(true, 1, t), Geo.Lift(false, 1, t), Geo.Fire[(int)(t / 120) % 6], k); Console.WriteLine("crank {0} deg: {1} clashes ({2:0} s)", t, k, clock.Elapsed.TotalSeconds);
        }
        File.AppendAllText(file, o.ToString()); if (total > 0) Kit.Note(total + " clashes in the sweep"); Kit.Sw.CloseDoc(d.GetTitle());
    }

    // ---------- the working engine ----------
    static IFeature PlaneOf(IComponent2 c, int which) { int n = 0; for (IFeature f = (IFeature)c.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "RefPlane") { if (n == which) return f; n++; } throw new Exception("no plane in " + c.Name2); }
    static IComponent2 Child(IComponent2 c, string name) { foreach (object o in (object[])c.GetChildren()) { string s = ((IComponent2)o).Name2; if (s.Substring(s.LastIndexOf('/') + 1).Contains(name)) return (IComponent2)o; } throw new Exception("no " + name + " in " + c.Name2); }
    // Cylinder of radius r whose axis passes through the point (x, y, z) of the part (axis: 0 X, 1 Y, 2 Z)
    static IEntity Round(IComponent2 c, double r, int axis, double x, double y, double z)
    {
        double[] q = { x, y, z }; object info; foreach (object b in (object[])c.GetBodies3(0, out info)) foreach (object o in (object[])((IBody2)b).GetFaces())
        {
            ISurface s = (ISurface)((IFace2)o).GetSurface(); if (!s.IsCylinder()) continue; double[] p = (double[])s.CylinderParams; if (Math.Abs(p[3 + axis]) < 0.999 || Math.Abs(p[6] * 1000 - r) > 0.004) continue;
            bool ok = true; for (int i = 0; i < 3; i++) if (i != axis && Math.Abs(p[i] * 1000 - q[i]) > 0.01) ok = false; if (ok) return (IEntity)o;
        }
        throw new Exception("no " + r + " mm cylinder on " + c.Name2);
    }
    static void NameLast(IModelDoc2 d, string name)
    { IFeature last = null; for (IFeature f = (IFeature)d.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "MateGroup") for (IFeature s = (IFeature)f.GetFirstSubFeature(); s != null; s = (IFeature)s.GetNextSubFeature()) last = s; if (last != null) last.Name = name; }
    static bool Mate(IModelDoc2 d, string name, IEntity a, IEntity b, int type, bool flip, double num, double den, bool lockTurn)
    {
        d.ClearSelection2(true); SelectData sd = (SelectData)((ISelectionMgr)d.SelectionManager).CreateSelectData(); sd.Mark = 1; a.Select4(false, sd); b.Select4(true, sd); int err;
        object m = ((IAssemblyDoc)d).AddMate5(type, 2, flip, 0, 0, 0, num, den, 0, 0, 0, false, lockTurn, 0, out err); d.ClearSelection2(true);
        if (m == null || err != 1) { Kit.Note(name + ": mate failed, error " + err); return false; } NameLast(d, name); return true;
    }
    static void SamePlane(IModelDoc2 d, string name, IComponent2 a, IComponent2 b)
    { d.ClearSelection2(true); PlaneOf(a, 0).Select2(false, 1); PlaneOf(b, 0).Select2(true, 1); int err; object m = ((IAssemblyDoc)d).AddMate5(0, 2, false, 0, 0, 0, 1, 1, 0, 0, 0, false, false, 0, out err); if (m == null || err != 1) Kit.Note(name + ": mate failed, error " + err); else NameLast(d, name); }
    // The side of one lobe.
    static IFace2 LobeFace(IComponent2 cam, double z)
    {
        object info; List<IFace2> l = new List<IFace2>(); foreach (object b in (object[])cam.GetBodies3(0, out info)) foreach (object o in (object[])((IBody2)b).GetFaces())
        { IFace2 f = (IFace2)o; if (((ISurface)f.GetSurface()).IsPlane()) continue; double[] x = (double[])f.GetBox(); if (Math.Abs(x[2] * 1000 - z + 7.5) < 0.1 && Math.Abs(x[5] * 1000 - z - 7.5) < 0.1) l.Add(f); }
        if (l.Count != 1) throw new Exception("lobe at " + z + " has " + l.Count + " faces, expected 1"); return l[0];
    }
    static IFace2 TopFace(IComponent2 shim, double z)
    { object info; foreach (object b in (object[])shim.GetBodies3(0, out info)) foreach (object o in (object[])((IBody2)b).GetFaces()) { IFace2 f = (IFace2)o; ISurface s = (ISurface)f.GetSurface(); double[] x = (double[])f.GetBox(); if (s.IsPlane() && Math.Abs(x[2] * 1000 - z) < 0.01 && Math.Abs(x[5] * 1000 - z) < 0.01) return f; } throw new Exception("no top face"); }
    // The top of the shim stays touching the lobe. SolidWorks also has a special cam mate, but it can put a valve on the far side of its cam and leave it there; a tangent mate doesn't.
    static bool Follow(IModelDoc2 d, string name, IFace2 lobe, IFace2 shim, Unit u)
    {
        Place(u.C, Pose(u, 0, 0)); if (!Mate(d, name, (IEntity)lobe, (IEntity)shim, 4, false, 1, 1, false)) return false;
        double[] a = (double[])u.C.Transform2.ArrayData, w = Pose(u, 0, 0); double got = 0; for (int k = 9; k < 12; k++) got = Math.Max(got, Math.Abs(a[k] - w[k]) * 1000); if (got > 0.05) Kit.Note(name + ": valve is " + got.ToString("0.00") + " mm out"); return got <= 0.05;
    }
    static int MateErrors(IModelDoc2 d)
    {
        int bad = 0; for (IFeature f = (IFeature)d.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "MateGroup")
            for (IFeature s = (IFeature)f.GetFirstSubFeature(); s != null; s = (IFeature)s.GetNextSubFeature()) { bool warn; int e = s.GetErrorCode2(out warn); if (e != 0) { bad++; Console.WriteLine("   mate " + s.Name + " code " + e); } }
        return bad;
    }
    static Unit Find(string id) { return Units.Find(delegate(Unit u) { return u.Id == id; }); }

    static bool Pick(IModelDoc2 d, string name, int type, IFeature a, IFeature b)
    { d.ClearSelection2(true); a.Select2(false, 1); b.Select2(true, 1); int err; object m = ((IAssemblyDoc)d).AddMate5(type, type == 3 ? 0 : 2, false, 0, 0, 0, 1, 1, 0, 0, 0, false, false, 0, out err); d.ClearSelection2(true); if (m == null || err != 1) { Kit.Note(name + ": mate failed, error " + err); return false; } NameLast(d, name); return true; }
    // Cams at half speed. SolidWorks gear mates did not carry the cams along, and they can lose their place; this is fixed geometry (see PinTurning in Geometry.cs).
    static void Timing(IModelDoc2 d, IComponent2[] helper, IComponent2 cover, IComponent2 crank, IComponent2[] cams)
    {
        for (int i = 0; i < 2; i++)
        {
            string n = "Timing peg " + (i + 1); double[] p = Geo.PinFixed(i); Mate(d, n + " on its pin", Round(cover, 2, 2, p[0], p[1], 0), Round(helper[i], 1.5, 2, 0, 0, 0), 1, false, 1, 1, false); SamePlane(d, n + " end position", cover, helper[i]);
            Pick(d, n + " points at the crank pin", 0, PlaneOf(helper[i], 2), (IFeature)Child(crank, "51_Crank_Pulley").FeatureByName("Timing axis " + (i + 1)));
            if (i == 0) foreach (IComponent2 c in cams) Pick(d, (c.Name2.Contains("Intake") ? "Intake" : "Exhaust") + " cam at half crank speed", 3, PlaneOf(helper[0], 2), PlaneOf(c, 2)); else Pick(d, "Timing pegs stay in step", 3, PlaneOf(helper[0], 2), PlaneOf(helper[1], 2));
        }
    }
    // Pushes the crank toward t in steps, one solve each, and returns the angle it really reached. SolidWorks can land a little off, so everything else is judged against the real angle.
    static double at0 = 0; static int solves = 0;
    static double Real(IComponent2 crank) { double[] q = (double[])crank.Transform2.ArrayData; return at0 - Wrap(Math.Atan2(q[1], q[0]) / Geo.Deg + at0); }
    static double Turn(IComponent2 crank, double t, double step)
    {
        Unit u = Find("crank"); while (Math.Abs(t - at0) > 1e-9) { at0 += Math.Sign(t - at0) * Math.Min(step, Math.Abs(t - at0)); solves++; crank.SetTransformAndSolve3(Transform(Pose(u, at0, 0)), true); }
        return Real(crank);
    }
    static double[] HelperAt(int i) { double[] p = Geo.PinFixed(i); return Pack(Straight, new double[] { p[0], p[1], 0 }); }
    static string HelperFile { get { return Program.CadFile("Timing_Helper.SLDPRT"); } }
    // Small rig: crankshaft, one camshaft, a bearing for each and the timing peg. Measures the ratio the mates really give.
    public static void GearTest()
    {
        Kit.Current = "geartest"; Unit crank = Find("crank"), cam = Find("incam"); List<string> f = new List<string> { Program.PartFile(Shop.FrontCover), Program.PartFile(Shop.CamCap), GroupFile("crank"), GroupFile("incam"), HelperFile, HelperFile };
        IModelDoc2 d = NewAssembly(f, new List<double[]> { Home, Pack(Straight, new double[] { Geo.CamX, Geo.CamY, 0 }), Pose(crank, 0, 0), Pose(cam, 0, 0), HelperAt(0), HelperAt(1) }); IComponent2[] c = Tops(d); Fix(d, c, true); Fix(d, new IComponent2[] { c[2], c[3], c[4], c[5] }, false);
        Mate(d, "a", Round(c[0], 25.4, 2, 0, 0, 0), Round(Child(c[2], "Crankshaft"), Geo.MainR, 2, 0, 0, 0), 1, false, 1, 1, false); Mate(d, "b", Round(c[1], 14.5, 2, 0, 0, 0), Round(Child(c[3], "Camshaft"), 14.475, 2, 0, 0, 0), 1, false, 1, 1, false); SamePlane(d, "c", c[0], c[2]); SamePlane(d, "e", c[0], c[3]);
        Timing(d, new IComponent2[] { c[4], c[5] }, c[0], c[2], new IComponent2[] { c[3] }); d.ForceRebuild3(false); Console.WriteLine("Mate errors: " + MateErrors(d)); double worst = 0; at0 = 0;
        for (double t = 10; t <= 1440; t += 10) { double real = Turn(c[2], t, 5); double[] a = (double[])c[3].Transform2.ArrayData, q = (double[])c[2].Transform2.ArrayData; double k = Math.Atan2(a[1], a[0]) / Geo.Deg, j = Math.Atan2(q[1], q[0]) / Geo.Deg, e = Math.Abs(Wrap(k + real / 2)); worst = Math.Max(worst, e); if (e > 0.01 || t % 180 == 0) Console.WriteLine("crank {0} ({1:0.00}): cam {2:0.000}, should be {3:0.00}", t, j, k, Wrap(-real / 2)); }
        Console.WriteLine("Four crank turns, worst cam error {0:0.0000} deg", worst); if (worst > 0.01) Kit.Note("cam does not keep half speed"); Kit.Sw.CloseDoc(d.GetTitle());
    }
    public static void BuildEngine()
    {
        Kit.Current = "engine"; Program.CloseOurs(EngineFile); IComponent2[] c; List<Spot> still; IModelDoc2 d = Grouped(false, out c, out still); Kit.Doc = d; Program.Quiet(d, true); Fix(d, c, true); System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        List<IComponent2> move = new List<IComponent2>(); foreach (Unit u in Units) move.Add(u.C); IComponent2[] pegs = { c[c.Length - 2], c[c.Length - 1] }; move.AddRange(pegs); Fix(d, move, false);
        Func<Part, double[], IComponent2> at = delegate(Part p, double[] near) { int best = -1; double most = 1e9; for (int i = 0; i < still.Count; i++) if (still[i].P == p) { double g = 0; if (near != null) for (int k = 0; k < 3; k++) g += Math.Abs(still[i].Pos[k] - near[k]); if (g < most) { most = g; best = i; } } return c[best]; };
        IComponent2 block = at(Shop.Block, null), head = at(Shop.Head, null); Unit crank = Find("crank"); IComponent2 shaft = Child(crank.C, "Crankshaft");
        IEntity journal = Round(shaft, Geo.MainR, 2, 0, 0, 0);
        Mate(d, "Crankshaft in the main bearings", Round(block, 33, 2, 0, 0, 0), journal, 1, false, 1, 1, false); SamePlane(d, "Crankshaft end position", block, crank.C);
        for (int n = 1; n <= 6; n++)
        {
            Unit p = Find("piston" + n), r = Find("rod" + n); IComponent2 body = Child(p.C, "07_Piston"), rod = Child(r.C, "Connecting_Rod"); double[] o = Geo.PinAt(n, 0);
            Mate(d, "Piston " + n + " in its cylinder", Round(block, Geo.Bore / 2, 1, 0, 0, Geo.CylZ(n)), Round(body, 42.96, 1, 0, 0, 0), 1, false, 1, 1, false);
            Mate(d, "Rod " + n + " on its piston pin", Round(Child(p.C, "Piston_Pin"), Geo.WristR, 2, 0, 0, 0), Round(rod, 12.5, 2, 0, Geo.Rod, 0), 1, false, 1, 1, false);
            Mate(d, "Rod " + n + " on its crank pin", Round(shaft, Geo.PinR, 2, o[0], o[1], 0), Round(rod, 27.5, 2, 0, 0, 0), 1, false, 1, 1, false); SamePlane(d, "Rod " + n + " centred in its piston", p.C, r.C);
        }
        foreach (string id in new string[] { "incam", "excam" })
        {
            Unit u = Find(id); IComponent2 cam = Child(u.C, "Camshaft"); IEntity j = Round(cam, 14.475, 2, 0, 0, 0); string n = id == "incam" ? "Intake cam" : "Exhaust cam";
            Mate(d, n + " in its bearings", Round(head, 14.5, 2, id == "incam" ? Geo.CamX : -Geo.CamX, Geo.CamY, 0), j, 1, false, 1, 1, false); SamePlane(d, n + " end position", block, u.C);
        }
        Timing(d, pegs, at(Shop.FrontCover, null), crank.C, new IComponent2[] { Find("incam").C, Find("excam").C }); foreach (IComponent2 x in pegs) Show(x, false);
        Console.WriteLine("Bottom end and cams mated, {0:0} s", clock.Elapsed.TotalSeconds); Report(0, true);
        List<IComponent2> hold = new List<IComponent2> { crank.C, Find("incam").C, Find("excam").C, pegs[0], pegs[1] }; Fix(d, hold, true);
        foreach (Unit u in Units) if (u.Kind == "in" || u.Kind == "ex")
        {
            int s = u.Kind == "in" ? 1 : -1; double[] a = Geo.Along(s, 0, 0); double z = Geo.CylZ(u.N) + u.E * Geo.ValveZ; IComponent2 guide = at(s > 0 ? Shop.InGuide : Shop.ExGuide, new double[] { a[0], a[1], z });
            Mate(d, "Valve " + u.Id + " in its guide", Round(guide, 3.01, 2, 0, 0, 0), Round(Child(u.C, s > 0 ? "Intake_Valve" : "Exhaust_Valve"), 2.985, 2, 0, 0, 0), 1, false, 1, 1, true);
            Follow(d, "Valve " + u.Id + " follows its lobe", LobeFace(Child(Find(s > 0 ? "incam" : "excam").C, "Camshaft"), z), TopFace(Child(u.C, "Shim"), Geo.Crown + (s > 0 ? Geo.InShim : Geo.ExShim)), u);
        }
        d.ForceRebuild3(false); Console.WriteLine("Cams still held, after a full rebuild:"); Report(0, true); Fix(d, hold, false);
        Console.WriteLine("Valves mated, {0:0} s", clock.Elapsed.TotalSeconds); Report(0, true);
        d.ForceRebuild3(false); Console.WriteLine("Mate errors: " + MateErrors(d)); Program.Quiet(d, false); View(d, -0.9, 0.42, 1); Kit.Save(EngineFile); at0 = 0; Test(d, new double[] { 20 }, false); Kit.Sw.CloseDoc(d.GetTitle()); Console.WriteLine("Done, {0:0} s", clock.Elapsed.TotalSeconds);
    }
    static double Wrap(double v) { while (v > 180) v -= 360; while (v < -180) v += 360; return v; }
    // Turns the mated engine by its crankshaft alone and measures where the mates put everything else.
    static double Test(IModelDoc2 d, double[] angles, bool clash)
    {
        Program.Quiet(d, true); System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); double worstPlace = 0, worstTurn = 0; string where = ""; int hits = 0; Unit crank = Find("crank");
        foreach (double goal in angles)
        {
            double t = Turn(crank.C, goal, 15); if (Math.Abs(t - goal) > 20) { Kit.Note("asked for " + goal + " deg but the crank is at " + t); break; }
            double far = 0, twist = 0;
            foreach (Unit u in Units)
            {
                double[] is_ = (double[])u.C.Transform2.ArrayData, want = Pose(u, t, 0); double g = 0; for (int k = 9; k < 12; k++) g = Math.Max(g, Math.Abs(is_[k] - want[k]) * 1000);
                double a = u.Kind == "in" || u.Kind == "ex" || u.Kind == "piston" ? 0 : Math.Abs(Wrap((Math.Atan2(is_[1], is_[0]) - Math.Atan2(want[1], want[0])) / Geo.Deg)); if (g > worstPlace) { worstPlace = g; where = u.Id + " at " + t.ToString("0"); } worstTurn = Math.Max(worstTurn, a); far = Math.Max(far, g); twist = Math.Max(twist, a);
            }
            betweenTeeth = true; int k2 = clash ? Clashes(d, true, false, null) : 0; hits += k2; Console.WriteLine("Mated engine at {0:0.00} deg: worst position error {1:0.000} mm, worst angle error {2:0.000} deg{3}  ({4} solves, {5:0} s)", t, far, twist, clash ? ", " + k2 + " clashes" : "", solves, clock.Elapsed.TotalSeconds);
        }
        Console.WriteLine("Overall: {0:0.000} mm ({1}), {2:0.000} deg", worstPlace, where, worstTurn); if (worstPlace > 0.05 || worstTurn > 0.05) Kit.Note("the mated engine does not follow the maths"); if (hits > 0) Kit.Note(hits + " clashes in the mated engine"); return worstPlace;
    }
    // Prints where every group really is compared with where it should be.
    static void Report(double t, bool onlyWrong)
    {
        foreach (Unit u in Units)
        {
            double[] a = (double[])u.C.Transform2.ArrayData, w = Pose(u, t, 0); double g = 0; for (int k = 9; k < 12; k++) g = Math.Max(g, Math.Abs(a[k] - w[k]) * 1000); double turned = Wrap((Math.Atan2(a[1], a[0]) - Math.Atan2(w[1], w[0])) / Geo.Deg); if (onlyWrong && g < 0.05 && Math.Abs(turned) < 0.05 && a[8] * w[8] > -1e-6) continue;
            Console.WriteLine("  {0,-8} is ({1:0.00}, {2:0.00}, {3:0.00})  should be ({4:0.00}, {5:0.00}, {6:0.00})  turned {7:0.00} deg, axis {8:0.000} vs {9:0.000}", u.Id, a[9] * 1000, a[10] * 1000, a[11] * 1000, w[9] * 1000, w[10] * 1000, w[11] * 1000, turned, a[8], w[8]);
        }
    }
    static IModelDoc2 OpenEngine()
    {
        Program.CloseOurs(EngineFile); int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(EngineFile, 2, 1, "", ref e, ref w); ((IAssemblyDoc)d).ResolveAllLightWeightComponents(false);
        IComponent2[] c = Tops(d); int n = Kinds["block"].Count; if (c.Length != n + Units.Count + 2) throw new Exception("expected " + (n + Units.Count + 2) + " pieces, found " + c.Length); for (int i = 0; i < Units.Count; i++) Units[i].C = c[n + i]; return d;
    }
    // Opens the saved engine and drives it. Usage: motion [step] [clash]
    public static void Motion(List<string> args)
    {
        Kit.Current = "motion"; double by = args.Count > 0 ? double.Parse(args[0], ci) : 30; IModelDoc2 d = OpenEngine(); at0 = 0;
        List<double> a = new List<double>(); for (double t = by; t <= 720 + 1e-9; t += by) a.Add(t); Test(d, a.ToArray(), args.Contains("clash")); Console.WriteLine("Mate errors: " + MateErrors(d)); Kit.Sw.CloseDoc(d.GetTitle());
    }

    // ---------- compression ratio, measured from the solid parts ----------
    static IBody2 Solid(Part p, double[] pose)
    {
        int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(Program.PartFile(p), 1, 1, "", ref e, ref w); IBody2 b = (IBody2)((IBody2)((object[])((IPartDoc)d).GetBodies2(0, true))[0]).Copy2(false); Kit.Sw.CloseDoc(d.GetTitle()); if (!b.ApplyTransform(Transform(pose))) Kit.Note("could not move " + p.Name); return b;
    }
    static IBody2 Rod(double x, double y, double z, double dx, double dy, double dz, double r, double h) { return (IBody2)((IModeler)Kit.Sw.GetModeler()).CreateBodyFromCyl(new double[] { x / 1000, y / 1000, z / 1000, dx, dy, dz, r / 1000, h / 1000 }); }
    // Fills cylinder 1 with a solid lump, cuts away the real parts, and weighs what is left: the gas.
    static double Gas(double t)
    {
        double z = Geo.CylZ(1), top = Geo.WristY(1, t) + 26.97; List<IBody2> lump = new List<IBody2>(); lump.Add(Rod(0, top, z, 0, 1, 0, Geo.Bore / 2, 238 - top)); lump.Add(Rod(0, Geo.Deck, z, 0, 1, 0, Geo.GasketR, Geo.Gasket)); double total = 0; int err;
        object[] one = (object[])lump[0].Operations2(15903, lump[1], out err); IBody2 gas = (IBody2)one[0]; Unit p = Find("piston1"); double[] at = Pose(p, t, 0);
        List<IBody2> tools = new List<IBody2> { Solid(Shop.Piston, at), Solid(Shop.Head, Home) };
        foreach (int s in new int[] { 1, -1 }) foreach (int e in new int[] { 1, -1 }) { double[] a = Geo.Along(s, 0, 0); tools.Add(Rod(a[0], a[1], z + e * Geo.ValveZ, s * Math.Sin(Geo.Lean), Math.Cos(Geo.Lean), 0, (s > 0 ? Geo.InR : Geo.ExR) + 0.45, 45)); }   // shut valves
        tools.Add(Rod(0, Geo.HeadY + Geo.Roof, z, 0, 1, 0, 7.2, 20));   // spark plug
        List<IBody2> left = new List<IBody2> { gas };
        foreach (IBody2 tool in tools) { List<IBody2> next = new List<IBody2>(); foreach (IBody2 b in left) { object[] r = (object[])b.Operations2(15902, tool.Copy2(false), out err); if (r != null) foreach (object o in r) next.Add((IBody2)o); } left = next; }
        foreach (IBody2 b in left) { double v = ((double[])b.GetMassProperties(1))[3] * 1e6; total = Math.Max(total, v); } return total;   // the biggest lump is the chamber
    }
    public static void Volume()
    {
        Kit.Current = "volume"; double small = Gas(0), big = Gas(180); Console.WriteLine("Cylinder 1 measured from the parts: {0:0.00} cc at the top, {1:0.00} cc at the bottom, swept {2:0.00} cc, compression {3:0.00}:1", small, big, big - small, big / small); if (Math.Abs(big / small - Geo.Ratio) > 0.1) Kit.Note("compression ratio is off");
        // Balance: the crankshaft's own centre of mass should sit on its axis
        int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(GroupFile("crank"), 2, 1, "", ref e, ref w); IMassProperty m = (IMassProperty)d.Extension.CreateMassProperty(); double[] c = (double[])m.CenterOfMass, i = (double[])m.GetMomentOfInertia(0); Console.WriteLine("Crankshaft assembly {0:0.0} kg, centre of mass {1:0.0000} mm off its axis, tilt terms {2:0.0} and {3:0.0} kg mm2", m.Mass, 1000 * Math.Sqrt(c[0] * c[0] + c[1] * c[1]), i[2] * 1e6, i[5] * 1e6); Kit.Sw.CloseDoc(d.GetTitle());
        double engine = 0; foreach (Part p in Shop.All) { IModelDoc2 q = (IModelDoc2)Kit.Sw.OpenDoc6(Program.PartFile(p), 1, 1, "", ref e, ref w); engine += p.Qty * ((IMassProperty)q.Extension.CreateMassProperty()).Mass; Kit.Sw.CloseDoc(q.GetTitle()); } Console.WriteLine("Everything together {0:0} kg", engine);
    }

    // ---------- meshes for the website ----------
    static int Mesh(StringBuilder o, IModelDoc2 d, string name)
    {
        float[] t = (float[])((IPartDoc)d).GetTessTriangles(true); Dictionary<string, int> seen = new Dictionary<string, int>(); List<short> pos = new List<short>(); List<int> idx = new List<int>();
        for (int i = 0; i + 8 < t.Length; i += 9)
        {
            int[] k = new int[3];
            for (int j = 0; j < 3; j++)
            {
                short x = (short)Math.Round(t[i + 3 * j] * 5e4), y = (short)Math.Round(t[i + 3 * j + 1] * 5e4), z = (short)Math.Round(t[i + 3 * j + 2] * 5e4); string key = x + "," + y + "," + z;   // 0.02 mm
                if (!seen.TryGetValue(key, out k[j])) { k[j] = pos.Count / 3; seen[key] = k[j]; pos.Add(x); pos.Add(y); pos.Add(z); }
            }
            if (k[0] != k[1] && k[1] != k[2] && k[0] != k[2]) idx.AddRange(k);
        }
        if (pos.Count / 3 > 65535) Kit.Note(name + " mesh too big");
        byte[] pb = new byte[pos.Count * 2], ib = new byte[idx.Count * 2]; Buffer.BlockCopy(pos.ToArray(), 0, pb, 0, pb.Length); ushort[] us = new ushort[idx.Count]; for (int i = 0; i < us.Length; i++) us[i] = (ushort)idx[i]; Buffer.BlockCopy(us, 0, ib, 0, ib.Length);
        o.Append("\"pos\":\"").Append(Convert.ToBase64String(pb)).Append("\",\"idx\":\"").Append(Convert.ToBase64String(ib)).Append("\""); return idx.Count / 3;
    }
    static IModelDoc2 Front(Part p) { int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(Program.PartFile(p), 1, 1, "", ref e, ref w); Kit.Sw.ActivateDoc3(d.GetTitle(), false, 2, ref e); return Kit.Doc = d; }
    public static void Web(List<string> args)
    {
        StringBuilder o = new StringBuilder("window.JZ={\"parts\":["); int tris = 0; bool first = true; List<Part> sliced = new List<Part> { Shop.Block, Shop.Head, Shop.HeadGasket, Shop.FrontCover, Shop.RearSeal, Shop.PanTop, Shop.PanLow, Shop.MainCap, Shop.InCover, Shop.ExCover, Shop.InManifold, Shop.ExManifold };
        foreach (Part p in Shop.All)
        {
            IModelDoc2 d = Front(p); Kit.Current = p.Name;
            o.Append(first ? "" : ",").Append("{\"id\":\"").Append(p.Name).Append("\",\"title\":\"").Append(p.Title).Append("\",\"about\":\"").Append(p.About).Append("\",\"mat\":\"").Append(p.Material).Append("\",\"qty\":").Append(p.Qty).AppendFormat(ci, ",\"rgb\":[{0},{1},{2}],", p.Color[0], p.Color[1], p.Color[2]); first = false;
            int n = Mesh(o, d, p.Name);
            if (sliced.Contains(p))   // two cut-open versions, made in SolidWorks and never saved: along the engine, and across the front valves of cylinder 1
            {
                if (p != Shop.InCover && p != Shop.InManifold && p != Shop.ExCover && p != Shop.ExManifold) { Kit.Cut("Slice", Pl.Right, 0, 400, delegate { Kit.Rect(-500, -400, 500, 500); }); o.Append(",\"along\":{"); n += Mesh(o, d, p.Name); o.Append("}"); Kit.Sw.CloseDoc(d.GetTitle()); d = Front(p); }
                if (p != Shop.FrontCover && p != Shop.RearSeal && p != Shop.MainCap && p != Shop.PanLow) { Kit.Cut("Slice", Pl.Front, Geo.CylZ(1) + Geo.ValveZ, 500, delegate { Kit.Rect(-400, -400, 400, 500); }); o.Append(",\"across\":{"); n += Mesh(o, d, p.Name); o.Append("}"); }
            }
            o.Append("}"); tris += n; Kit.Sw.CloseDoc(d.GetTitle()); Console.WriteLine("{0}: {1} triangles", p.Name, n);
        }
        o.Append("],\"kinds\":{"); first = true;
        foreach (string k in Kinds.Keys) { o.Append(first ? "" : ",").Append("\"").Append(k).Append("\":["); first = false; for (int i = 0; i < Kinds[k].Count; i++) { Spot s = Kinds[k][i]; o.Append(i == 0 ? "" : ",").Append("[").Append(Shop.All.IndexOf(s.P)).Append(",").Append(s.Step); foreach (double v in s.Pos) o.Append(",").Append(v.ToString("0.###", ci)); foreach (double v in s.Rot) o.Append(",").Append(v.ToString("0.#####", ci)); o.Append("]"); } o.Append("]"); }
        o.Append("},\"units\":["); for (int i = 0; i < Units.Count; i++) { Unit u = Units[i]; o.Append(i == 0 ? "" : ",").AppendFormat("[\"{0}\",\"{1}\",{2},{3}]", u.Kind, u.Id, u.N, u.E); }
        o.Append("],\"steps\":[\"").Append(string.Join("\",\"", Steps)).Append("\"]").AppendFormat(ci, ",\"roof\":{0},\"dish\":{1},\"camX\":{2:0.####},\"camY\":{3:0.####},\"belt\":[", Geo.Roof, Geo.Dish, Geo.CamX, Geo.CamY);
        for (int i = 0; i < 284; i++) { double[] b = Geo.BeltAt(i * Geo.BeltLength / 284, Geo.Back); o.Append(i == 0 ? "" : ",").AppendFormat(ci, "{0:0.##},{1:0.##},{2:0.####}", b[0], b[1], b[2]); }
        // A few poses worked out here, so the web page's own maths can be tested against them
        o.Append("],\"test\":["); int c = 0; foreach (double t in new double[] { 0, 77, 200, 365, 473, 600 }) foreach (Unit u in Units) { double[] p = Pose(u, t, 0); o.Append(c++ == 0 ? "" : ",").AppendFormat(ci, "[{0},\"{1}\",{2:0.####},{3:0.####},{4:0.####},{5:0.######},{6:0.######}]", t, u.Id, p[9] * 1000, p[10] * 1000, p[11] * 1000, p[0], p[1]); }
        o.Append("]};"); File.WriteAllText(Path.Combine(Program.Root, "web", "jz-model.js"), o.ToString()); Console.WriteLine(tris + " triangles, " + o.Length / 1024 + " KB");
    }
}

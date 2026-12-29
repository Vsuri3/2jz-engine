// The basic SolidWorks operations every part is made from. Lengths are millimetres.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

// Front = XY plane (normal Z), Top = XZ plane (normal Y), Right = YZ plane (normal X).
public enum Pl { Front, Top, Right }

public static class Kit
{
    public static ISldWorks Sw;
    public static IModelDoc2 Doc, Scratch;
    static Pl plane;
    static double[] toSketch;
    public static List<string> Problems = new List<string>();
    public static string Current = "";

    public static void Connect()
    {
        Sw = (ISldWorks)Marshal.GetActiveObject("SldWorks.Application");
        Sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate, false);
    }
    static double M(double mm) { return mm / 1000.0; }
    public static void Note(string s) { Problems.Add(Current + ": " + s); Console.WriteLine("   !! " + Current + ": " + s); }

    public static void NewPart()
    {
        Doc = (IModelDoc2)Sw.NewDocument(Sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart), 0, 0, 0);
        if (Doc == null) throw new Exception("Could not create a new part"); lifted.Clear(); lift = 0;
    }
    static IFeature RefPlane(int index)
    {
        int n = 0;
        for (IFeature f = (IFeature)Doc.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature())
            if (f.GetTypeName2() == "RefPlane") { if (n == index) return f; n++; }
        throw new Exception("Reference plane not found");
    }
    // Sketch plane parallel to Front at height z. Made once per part and reused.
    static double lift; static Dictionary<double, IFeature> lifted = new Dictionary<double, IFeature>();
    static IFeature Lifted(double z)
    {
        IFeature f; if (lifted.TryGetValue(z, out f)) return f; Doc.ClearSelection2(true); RefPlane(0).Select2(false, 0);
        f = (IFeature)Doc.FeatureManager.InsertRefPlane(z < 0 ? 264 : 8, M(Math.Abs(z)), 0, 0, 0, 0); if (f == null) throw new Exception("no plane at " + z);
        f.Name = "Plane z " + z; f.Select2(false, 0); Doc.BlankRefGeom(); return lifted[z] = f;
    }
    static void Begin(Pl p)
    {
        plane = p; IFeature on = p == Pl.Front && lift != 0 ? Lifted(lift) : RefPlane((int)p);
        Doc.ClearSelection2(true);
        on.Select2(false, 0);
        Doc.SketchManager.InsertSketch(true);
        Doc.SketchManager.AddToDB = true;
        toSketch = (double[])((ISketch)Doc.SketchManager.ActiveSketch).ModelToSketchTransform.ArrayData;
    }
    // (u,v) are model coordinates in the sketch plane: Front=(x,y), Top=(x,z), Right=(z,y).
    static double[] S(double u, double v)
    {
        double[] m = plane == Pl.Front ? new double[] { M(u), M(v), M(lift) } : plane == Pl.Top ? new double[] { M(u), 0, M(v) } : new double[] { 0, M(v), M(u) };
        double[] t = toSketch, r = new double[3];
        for (int i = 0; i < 3; i++) r[i] = m[0] * t[i] + m[1] * t[3 + i] + m[2] * t[6 + i] + t[9 + i];
        return r;
    }
    public static void Line(double u1, double v1, double u2, double v2)
    { double[] a = S(u1, v1), b = S(u2, v2); if (Doc.SketchManager.CreateLine(a[0], a[1], 0, b[0], b[1], 0) == null) Note("line failed"); }
    public static void Poly(params double[] p)
    { int n = p.Length / 2; for (int i = 0; i < n; i++) { int j = (i + 1) % n; Line(p[2 * i], p[2 * i + 1], p[2 * j], p[2 * j + 1]); } }
    public static void Rect(double u1, double v1, double u2, double v2) { Poly(u1, v1, u2, v1, u2, v2, u1, v2); }
    // Rectangle with rounded corners.
    public static void Slot(double u1, double v1, double u2, double v2, double r)
    {
        double k = r * (1 - Math.Sqrt(0.5));
        Line(u1 + r, v1, u2 - r, v1); Arc(u2 - r, v1, u2 - k, v1 + k, u2, v1 + r); Line(u2, v1 + r, u2, v2 - r); Arc(u2, v2 - r, u2 - k, v2 - k, u2 - r, v2);
        Line(u2 - r, v2, u1 + r, v2); Arc(u1 + r, v2, u1 + k, v2 - k, u1, v2 - r); Line(u1, v2 - r, u1, v1 + r); Arc(u1, v1 + r, u1 + k, v1 + k, u1 + r, v1);
    }
    public static void Circ(double u, double v, double r)
    { double[] c = S(u, v); if (Doc.SketchManager.CreateCircleByRadius(c[0], c[1], 0, M(r)) == null) Note("circle failed"); }
    // Arc from (u1,v1) to (u2,v2) passing through (um,vm).
    public static void Arc(double u1, double v1, double um, double vm, double u2, double v2)
    { double[] a = S(u1, v1), m = S(um, vm), b = S(u2, v2); if (Doc.SketchManager.Create3PointArc(a[0], a[1], 0, b[0], b[1], 0, m[0], m[1], 0) == null) Note("arc failed"); }
    // Smooth curve through the points. Repeat the first point at the end to close it.
    public static void Spline(double[] p)
    {
        double[] q = new double[p.Length / 2 * 3];
        for (int i = 0; i < p.Length / 2; i++) { double[] s = S(p[2 * i], p[2 * i + 1]); q[3 * i] = s[0]; q[3 * i + 1] = s[1]; q[3 * i + 2] = 0; }
        if (Doc.SketchManager.CreateSpline2(q, true) == null) Note("spline failed");
    }
    public static void Axis(double u1, double v1, double u2, double v2)
    { double[] a = S(u1, v1), b = S(u2, v2); Doc.SketchManager.CreateCenterLine(a[0], a[1], 0, b[0], b[1], 0); }

    static void Finish(IFeature f, string name)
    {
        Doc.SketchManager.AddToDB = false;
        if (f != null) { f.Name = name; return; }
        Note("feature failed: " + name);
        if (Doc.SketchManager.ActiveSketch != null) Doc.SketchManager.InsertSketch(true);
    }
    static void Span(double a, double b, out bool both, out bool neg, out double d1, out double d2, out double off, out int t0)
    {
        both = a < 0 && b > 0; neg = b <= 0;
        d1 = both ? b : b - a; d2 = both ? -a : 0; off = both ? 0 : (neg ? -b : a);
        t0 = (!both && off > 0) ? (int)swStartConditions_e.swStartOffset : 0;
    }
    // Solid added between two heights along the plane's normal.
    public static void Boss(string name, Pl p, double h1, double h2, Action draw)
    {
        double a = Math.Min(h1, h2), b = Math.Max(h1, h2);
        bool both, neg; double d1, d2, off; int t0; Span(a, b, out both, out neg, out d1, out d2, out off, out t0);
        Begin(p); draw();
        Finish((IFeature)Doc.FeatureManager.FeatureExtrusion3(!both, false, neg, 0, 0, M(d1), M(d2), false, false, false, false, 0, 0,
            false, false, false, false, true, false, true, t0, M(off), neg), name);
    }
    // Material removed between two heights. A cut's default direction is the reverse of a boss.
    public static void Cut(string name, Pl p, double h1, double h2, Action draw)
    {
        double a = Math.Min(h1, h2), b = Math.Max(h1, h2);
        bool both, neg; double d1, d2, off; int t0; Span(a, b, out both, out neg, out d1, out d2, out off, out t0);
        Begin(p); draw();
        Finish((IFeature)Doc.FeatureManager.FeatureCut4(!both, false, both ? true : !neg, 0, 0, M(d1), M(d2), false, false, false, false, 0, 0,
            false, false, false, false, false, false, true, false, false, false, t0, M(off), neg, false), name);
    }
    // Spin a closed profile around the centreline drawn with Axis().
    public static void Revolve(string name, Pl p, bool cut, Action draw)
    {
        Begin(p); draw();
        Finish((IFeature)Doc.FeatureManager.FeatureRevolve2(true, true, false, cut, false, false, 0, 0, 2 * Math.PI, 0, false, false, 0, 0, 0, 0, 0, true, false, true), name);
    }
    // Turned part along Z: pairs of (z, radius).
    public static void TurnZ(string name, bool cut, params double[] p)
    { Revolve(name, Pl.Right, cut, delegate { Poly(p); Axis(-400, 0, 400, 0); }); }
    // Turned part along X: pairs of (x, radius).
    public static void TurnX(string name, bool cut, params double[] p)
    { Revolve(name, Pl.Front, cut, delegate { Poly(p); Axis(-400, 0, 400, 0); }); }

    // Turned part along Y: pairs of (y, radius).
    public static void TurnY(string name, bool cut, params double[] p)
    { double[] q = new double[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = p[i + 1]; q[i + 1] = p[i]; } Revolve(name, Pl.Front, cut, delegate { Poly(q); Axis(0, -400, 0, 400); }); }
    // Turned shape around a slanted line in the plane z = const. The line starts at (x,y) and points along (dx,dy). Pairs of (distance, radius).
    public static void TurnAlong(string name, bool cut, double z, double x, double y, double dx, double dy, params double[] p)
    {
        double l = Math.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l; double[] q = new double[p.Length];
        for (int i = 0; i < p.Length; i += 2) { q[i] = x + p[i] * dx - p[i + 1] * dy; q[i + 1] = y + p[i] * dy + p[i + 1] * dx; }
        lift = z; Revolve(name, Pl.Front, cut, delegate { Poly(q); Axis(x - 200 * dx, y - 200 * dy, x + 200 * dx, y + 200 * dy); }); lift = 0;
    }
    // Coil spring along Z from 0 to height, with flat ground ends.
    public static void Spring(double height, double r, double wire, double turns)
    {
        Begin(Pl.Front); Circ(0, 0, r); Doc.SketchManager.AddToDB = false; double pitch = (height + wire * 0.6) / turns;
        Doc.InsertHelix(false, true, false, false, 0, 0, M(pitch), turns, 0, 0);
        IFeature h = null; for (IFeature f = (IFeature)Doc.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "Helix") h = f; if (h == null) { Note("helix failed"); return; }
        Doc.ClearSelection2(true); h.Select2(false, 4);
        IFeature s = (IFeature)Doc.FeatureManager.InsertProtrusionSwept4(false, false, 0, false, false, 0, 0, false, 0, 0, 0, 0, true, true, true, 0, true, true, M(2 * wire), 0);
        if (s == null) { Note("spring sweep failed"); return; } s.Name = "Coils"; h.Select2(false, 0); Doc.BlankRefGeom(); Doc.BlankSketch(); IFeature ring = (IFeature)h.GetFirstSubFeature(); if (ring != null) { ring.Select2(false, 0); Doc.BlankSketch(); } Doc.ClearSelection2(true);
    }
    // Reference axis down the middle of a round hole that runs along Z, so mates can use it.
    public static void HoleAxis(string name, double x, double y, double r)
    {
        foreach (object o in (object[])((IBody2)((object[])((IPartDoc)Doc).GetBodies2(0, true))[0]).GetFaces())
        {
            ISurface s = (ISurface)((IFace2)o).GetSurface(); if (!s.IsCylinder()) continue; double[] p = (double[])s.CylinderParams; if (Math.Abs(p[6] * 1000 - r) > 0.001 || Math.Abs(p[0] * 1000 - x) > 0.001 || Math.Abs(p[1] * 1000 - y) > 0.001) continue;
            Doc.ClearSelection2(true); ((IEntity)o).Select4(false, null); Doc.InsertAxis2(true); IFeature a = null; for (IFeature f = (IFeature)Doc.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "RefAxis") a = f;
            if (a == null) break; a.Name = name; a.Select2(false, 0); Doc.BlankRefGeom(); Doc.ClearSelection2(true); return;
        }
        Note("no axis: " + name);
    }
    public static double[] Box() { return (double[])((IPartDoc)Doc).GetPartBox(true); }

    public static int Bodies() { object[] b = (object[])((IPartDoc)Doc).GetBodies2(0, true); return b == null ? 0 : b.Length; }
    public static void Look() { Doc.ShowNamedView2("*Isometric", 7); Doc.ViewZoomtofit2(); }
    public static bool Save(string path)
    {
        int e = 0, w = 0;
        bool ok = Doc.Extension.SaveAs3(path, 0, (int)swSaveAsOptions_e.swSaveAsOptions_Silent, null, null, ref e, ref w);
        if (!ok) Note("save failed, error " + e);
        return ok;
    }
}

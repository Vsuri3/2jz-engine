// Runs the build. Usage: jz <project folder> numbers | parts [names...] | helper | groups | steps | fit | check [from to step] | timing | engine | motion | volume | web
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public static partial class Program
{
    public static string Root;
    public static string CadFile(string name) { return Path.Combine(Root, "cad", name); }
    public static string PartFile(Part p) { return CadFile(p.Name + ".SLDPRT"); }

    static int Main(string[] a)
    {
        Root = Path.GetFullPath(a[0]); List<string> args = new List<string>(a); args.RemoveAt(0); string what = args[0]; args.RemoveAt(0);
        Geo.Solve(); Shop.Define(); Engine.Define();
        if (what == "numbers") { Geo.Print(); return 0; }
        Kit.Connect(); Kit.Sw.CommandInProgress = true; Tidy();
        try
        {
            if (what == "parts") BuildParts(args);
            if (what == "helper") { Kit.Current = "Timing_Helper"; Kit.NewPart(); Shop.Helper(); Kit.Save(CadFile("Timing_Helper.SLDPRT")); Kit.Sw.CloseDoc(Kit.Doc.GetTitle()); }
            if (what == "groups") Engine.BuildGroups(args);
            if (what == "steps") Engine.StepPictures(args);
            if (what == "fit") Engine.Fit();
            if (what == "check") Engine.Check(args);
            if (what == "engine") Engine.BuildEngine();
            if (what == "motion") Engine.Motion(args);
            if (what == "timing") Engine.GearTest();
            if (what == "volume") Engine.Volume();
            if (what == "web") Engine.Web(args);
        }
        catch (Exception ex) { Kit.Note(ex.ToString()); try { if (Kit.Scratch != null && Kit.Scratch.GetPathName() == "") Kit.Sw.CloseDoc(Kit.Scratch.GetTitle()); } catch { } }
        finally { Kit.Sw.CommandInProgress = false; }
        Console.WriteLine("Problems: " + Kit.Problems.Count); foreach (string s in Kit.Problems) Console.WriteLine("  " + s);
        return Kit.Problems.Count == 0 ? 0 : 1;
    }

    // Closes a document this program made earlier, so it can be saved over. Leaves everything else alone.
    public static void CloseOurs(string path) { IModelDoc2 d = (IModelDoc2)Kit.Sw.GetOpenDocumentByName(path); if (d != null) Kit.Sw.CloseDoc(d.GetTitle()); }

    // Closes leftovers from an earlier run: this project's own files, and unsaved assemblies made only of them. Anything else stays open.
    static void Tidy()
    {
        string cad = Path.Combine(Root, "cad") + "\\"; List<IModelDoc2> all = new List<IModelDoc2>(); for (IModelDoc2 d = (IModelDoc2)Kit.Sw.GetFirstDocument(); d != null; d = (IModelDoc2)d.GetNext()) all.Add(d);
        List<string> close = new List<string>();
        foreach (IModelDoc2 d in all)
        {
            if (d.GetPathName() != "" || d.GetType() != 2) continue; object[] cs = (object[])((IAssemblyDoc)d).GetComponents(true); bool ours = cs != null && cs.Length > 0;
            if (cs != null) foreach (object o in cs) if (!((IComponent2)o).GetPathName().StartsWith(cad, StringComparison.OrdinalIgnoreCase)) ours = false; if (ours) close.Add(d.GetTitle());
        }
        foreach (IModelDoc2 d in all) if (d.GetPathName().StartsWith(cad, StringComparison.OrdinalIgnoreCase) && d.GetType() == 2) close.Add(d.GetTitle());
        foreach (IModelDoc2 d in all) if (d.GetPathName().StartsWith(cad, StringComparison.OrdinalIgnoreCase) && d.GetType() == 1) close.Add(d.GetTitle());
        foreach (string s in close) Kit.Sw.CloseDoc(s); if (close.Count > 0) Console.WriteLine("Closed " + close.Count + " leftover files of this project");
    }
    static void BuildParts(List<string> only)
    {
        int n = 0;
        foreach (Part p in Shop.All)
        {
            n++; if (only.Count > 0 && !only.Exists(delegate(string s) { return p.Name.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0; })) continue;
            Kit.Current = p.Name; int before = Kit.Problems.Count; CloseOurs(PartFile(p));
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); Kit.NewPart(); IModelDoc2 d = Kit.Doc; Quiet(d, true);
            try
            {
                p.Build(); d.ForceRebuild3(false);
                IPartDoc pd = (IPartDoc)d; string db; pd.SetMaterialPropertyName2("", "SOLIDWORKS Materials", p.Material);
                if (pd.GetMaterialPropertyName2("", out db) != p.Material) Kit.Note("material not applied: " + p.Material);
                d.MaterialPropertyValues = new double[] { p.Color[0], p.Color[1], p.Color[2], 0.9, 1, 0.4, 0.3, 0, 0 };
                d.Extension.get_CustomPropertyManager("").Add3("Description", 30, p.Title, 1);
                int b = Kit.Bodies(); if (b != 1) Kit.Note("has " + b + " solid bodies, expected 1");
                IMassProperty mp = (IMassProperty)d.Extension.CreateMassProperty();
                Console.WriteLine("[{0}/{1}] {2}  {3:0.0} g  {4:0.0} s{5}", n, Shop.All.Count, p.Name, mp.Mass * 1000, clock.Elapsed.TotalSeconds, Kit.Problems.Count == before ? "" : "  <-- CHECK");
                Quiet(d, false); Kit.Look(); Kit.Save(PartFile(p));
                Shot(d, Path.Combine(Root, "images", "parts", p.Name + ".png"), 1400);
            }
            catch (Exception ex) { Kit.Note(ex.Message); }
            Kit.Sw.CloseDoc(d.GetTitle());
        }
    }

    // No redrawing while a part is being sketched.
    public static void Quiet(IModelDoc2 d, bool on) { IModelView v = (IModelView)d.ActiveView; if (v != null) v.EnableGraphicsUpdate = !on; d.FeatureManager.EnableFeatureTree = !on; }

    // Saves the view as a PNG on plain white, cropped to the model.
    public static void Shot(IModelDoc2 d, string png, int size)
    {
        if (!d.Extension.InsertScene(Path.Combine(Path.GetDirectoryName(Kit.Sw.GetExecutablePath() + "\\"), @"data\graphics\Scenes\Studio\Plain White.p2s"))) Console.WriteLine("   (scene not applied)"); d.ClearSelection2(true); d.ViewZoomtofit2(); ((IModelView)d.ActiveView).ZoomByFactor(0.62); d.GraphicsRedraw2();
        string bmp = Path.ChangeExtension(png, "bmp"); Directory.CreateDirectory(Path.GetDirectoryName(png)); d.SaveBMP(bmp, size * 3 / 2, size * 3 / 2);
        using (Bitmap b = new Bitmap(bmp)) using (Bitmap c = Crop(b)) c.Save(png, System.Drawing.Imaging.ImageFormat.Png);
        File.Delete(bmp);
    }
    // Trims the empty edges. The model is whatever differs from the background colour at the same height on the left edge.
    static Bitmap Crop(Bitmap b)
    {
        int x0 = b.Width, x1 = 0, y0 = b.Height, y1 = 0;
        for (int y = 0; y < b.Height; y += 4) for (int x = 0; x < b.Width; x += 4)
        { Color c = b.GetPixel(x, y); int lo = Math.Min(c.R, Math.Min(c.G, c.B)), hi = Math.Max(c.R, Math.Max(c.G, c.B)); if (lo < 150 || hi - lo > 40) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } }
        if (x1 <= x0) return new Bitmap(b);
        x0 = Math.Max(0, x0 - 40); y0 = Math.Max(0, y0 - 40); x1 = Math.Min(b.Width - 1, x1 + 40); y1 = Math.Min(b.Height - 1, y1 + 40);
        return b.Clone(new Rectangle(x0, y0, x1 - x0, y1 - y0), b.PixelFormat);
    }
}
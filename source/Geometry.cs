// The maths of the 2JZ: crank, pistons, cam lobes, compression ratio, timing belt.
// No SolidWorks in here, so the numbers can be checked before any CAD is made. Millimetres and radians.
//
// Axes: Z runs along the engine (front is +Z), Y is up, +X is the intake side, -X the exhaust side.
// Crank angle t is in degrees. t = 0 is cylinder 1 at the top, about to fire. The crank turns clockwise seen from the front.
using System;
using System.Collections.Generic;

public static class Geo
{
    public const double Deg = Math.PI / 180;
    // Toyota 1997 Supra repair manual (2JZ-GTE pages): bore, journals, pins, valves, lobe heights. Piston maker MAHLE: stroke, rod, piston height.
    public const double Bore = 86, Stroke = 86, Throw = Stroke / 2, Rod = 142, PinToTop = 34, Ratio = 8.5;
    public const double MainR = 31, PinR = 26, WristR = 11;
    public const double Deck = Throw + Rod + PinToTop;                  // 219: the block height other suppliers quote too
    public const double Gasket = 1, GasketR = 43.5, HeadY = Deck + Gasket, HeadChamber = 46;   // cc, from the piston maker's compression figures
    public static readonly int[] Fire = { 1, 5, 3, 6, 2, 4 };
    // The model's own choice: distance between cylinders.
    public const double Pitch = 94;

    // Valves lean 22.5 degrees each way (45 degrees between them, published)
    public const double Lean = 22.5 * Deg, ValveX = 18, ValveZ = 17.9;
    public const double InR = 16.8, ExR = 14.5, InLen = 98.54, ExLen = 99.065;
    public const double InLift = 8.25, ExLift = 8.40, InBase = (44.62 - InLift) / 2, ExBase = (44.82 - ExLift) / 2;   // lobe heights 44.62 and 44.82 from the manual
    public const double InOpen = 357, InClose = 590, ExOpen = 128, ExClose = 364;   // opens 3 before top, closes 50 after bottom; opens 52 before bottom, closes 4 after top
    public const double Crown = 3, InShim = 3.15, ExShim = 2.60, Film = 0.01;

    public static double CylZ(int n) { return (3.5 - n) * Pitch; }
    public static double MainZ(int k) { return (3 - k) * Pitch; }       // k = 0 at the front to 6 at the back
    public static double FireAt(int n) { return 120 * Array.IndexOf(Fire, n); }
    // Direction of a crank throw at t = 0, measured anticlockwise from the front
    public static double ThrowAt(int n) { return 90 + FireAt(n) % 360; }
    public static double[] PinAt(int n, double t) { double a = (ThrowAt(n) - t) * Deg; return new double[] { Throw * Math.Cos(a), Throw * Math.Sin(a) }; }
    public static double WristY(int n, double t) { double[] p = PinAt(n, t); return p[1] + Math.Sqrt(Rod * Rod - p[0] * p[0]); }
    public static double RodTilt(int n, double t) { return Math.Asin(PinAt(n, t)[0] / Rod); }   // turn about +Z that points the rod at the piston

    // ---------- cams ----------
    public static double CamD { get { return InLen + Crown + InShim + InBase + Film; } }        // valve face to cam centre
    static double S { get { return Math.Sin(Lean); } }
    static double C { get { return Math.Cos(Lean); } }
    // Point at distance d up a valve's axis and u across it. side = +1 intake, -1 exhaust
    public static double[] Along(int side, double d, double u) { return new double[] { side * (ValveX + d * S + u * C), HeadY + Roof - ValveX * Math.Tan(Lean) + d * C - u * S }; }
    public static double CamX { get { return Along(1, CamD, 0)[0]; } }
    public static double CamY { get { return Along(1, CamD, 0)[1]; } }

    // Lift of the lobe, a = cam angle from the nose in degrees. Smooth at both ends, and gentle enough at the nose for a flat follower.
    const double K2 = -1.4, K4 = 0.2, K10 = 0.2;
    public static double Half(bool intake) { return (intake ? InClose - InOpen : ExClose - ExOpen) / 4; }
    public static double Lobe(bool intake, double a)
    {
        while (a > 180) a -= 360; while (a < -180) a += 360; double x = Math.Abs(a) / Half(intake); if (x >= 1) return 0;
        return (intake ? InLift : ExLift) * (1 + K2 * x * x + K4 * Math.Pow(x, 4) + K10 * Math.Pow(x, 10));
    }
    public static double LobeSlope(bool intake, double a)   // mm per radian: how far off centre the lobe touches the follower
    { double h = 0.01; return (Lobe(intake, a + h) - Lobe(intake, a - h)) / (2 * h * Deg); }
    // Crank angle at which cylinder n has this valve fully open
    public static double Peak(bool intake, int n) { return FireAt(n) + (intake ? InOpen + InClose : ExOpen + ExClose) / 2; }
    public static double Lift(bool intake, int n, double t) { return Lobe(intake, (t - Peak(intake, n)) / 2); }
    // Direction of a lobe's nose at t = 0. The cam turns clockwise at half speed, and the nose points down the valve at Peak.
    public static double NoseAt(bool intake, int n) { return (intake ? 247.5 : 292.5) + Peak(intake, n) / 2; }
    // Outline of a lobe with its nose along +X. A flat follower touches at (base + lift) out and lift' across.
    public static double[] LobeShape(bool intake, int n)
    {
        double[] o = new double[2 * (n + 1)]; double b = intake ? InBase : ExBase;
        for (int i = 0; i <= n; i++) { double a = 360.0 * i / n, r = b + Lobe(intake, a), q = LobeSlope(intake, a), c = Math.Cos(a * Deg), s = Math.Sin(a * Deg); o[2 * i] = r * c - q * s; o[2 * i + 1] = r * s + q * c; }
        o[2 * n] = o[0]; o[2 * n + 1] = o[1]; return o;
    }

    // Half speed from plain geometry. PinFixed is a point on a circle round the crank, PinTurning rides round that circle on the crank.
    // The line between them always turns at half the crank's speed (the angle at the edge of a circle is half the angle at its centre).
    // Once a turn the two pins meet and the line has no direction, so there are two pairs: one meets at 187.3 degrees, the other at 97.3.
    public const double TimingR = 29.5; static readonly double[] TimingA = { 93.65 * Deg, 48.65 * Deg };
    public static double[] PinTurning(int i) { return new double[] { TimingR * Math.Cos(TimingA[i]), TimingR * Math.Sin(TimingA[i]) }; }
    public static double[] PinFixed(int i) { return new double[] { TimingR * Math.Cos(TimingA[i]), -TimingR * Math.Sin(TimingA[i]) }; }

    // ---------- combustion chamber ----------
    public static double Roof, Dish; public const double DishR = 36;
    public static double RoofVolume(double h)   // cc between the two sloping roof faces and the bottom of the head, inside the bore
    { double r = Bore / 2, s = 0, w = Math.Tan(Lean); int n = 4000; for (int i = 0; i < n; i++) { double x = r * (i + 0.5) / n; s += 2 * Math.Max(0, h - w * x) * 2 * Math.Sqrt(r * r - x * x) * r / n; } return s / 1000; }
    public static double Swept { get { return Math.PI / 4 * Bore * Bore * Stroke / 1000; } }
    public static void Solve()
    {
        double lo = 8, hi = 20; for (int i = 0; i < 50; i++) { double m = (lo + hi) / 2; if (RoofVolume(m) < HeadChamber) lo = m; else hi = m; } Roof = Math.Round((lo + hi) / 2, 2);
        double need = Swept / (Ratio - 1) - RoofVolume(Roof) - Math.PI * GasketR * GasketR * Gasket / 1000; Dish = Math.Round(need * 1000 / (Math.PI * DishR * DishR), 2);
        SolveBelt();
    }
    // Gap between an open valve's edge and the piston, square to the piston top
    public static double ValveGap(bool intake, int n, double t)
    {
        double l = Lift(intake, n, t), r = intake ? InR : ExR, best = 1e9, top = WristY(n, t) + PinToTop;
        for (int i = 0; i < 72; i++) { double a = i * 5 * Deg, u = r * Math.Cos(a), z = ValveZ + r * Math.Sin(a); double[] p = Along(1, -l, u); double floor = p[0] * p[0] + z * z < DishR * DishR ? top - Dish : top; best = Math.Min(best, p[1] - floor); }
        return best;
    }

    // ---------- timing belt ----------
    // 24 teeth on the crank and 48 on each cam make the cams turn at half speed. Tooth size and counts are the model's own.
    public const int CrankTeeth = 24, CamTeeth = 48; public const double Tooth = 8, Land = 0.7, Back = 1.3, ToothDeep = 3, IdlerR = 26;
    public static double PulleyR(int teeth) { return teeth * Tooth / (2 * Math.PI); }
    public static double IdlerX, IdlerY = 150, BeltLength; public static int BeltTeeth;
    public class Arc { public double X, Y, R, From, To, Start; public bool Left; }   // belt runs along the arc from angle From to To
    public static List<Arc> Path;
    // Belt runs clockwise seen from the front: up the exhaust side, over both cams, down the intake side past the idler, round the crank.
    static double BeltFor(double ix)
    {
        double rc = PulleyR(CrankTeeth), rm = PulleyR(CamTeeth);
        double[][] w = { new double[] { 0, 0, rc, -1 }, new double[] { -CamX, CamY, rm, -1 }, new double[] { CamX, CamY, rm, -1 }, new double[] { ix, IdlerY, IdlerR + Back, 1 } };
        int n = w.Length; double[] leave = new double[n], arrive = new double[n];
        for (int i = 0; i < n; i++)
        {   // tangent line from wheel i to wheel j. s = +1 turns left (anticlockwise), -1 turns right
            double[] a = w[i], b = w[(i + 1) % n]; double dx = b[0] - a[0], dy = b[1] - a[1], l = Math.Sqrt(dx * dx + dy * dy), dir = Math.Atan2(dy, dx), k = (a[2] * a[3] - b[2] * b[3]) / l;
            double h = dir - Math.Asin(-k);   // heading of the belt
            leave[i] = h - a[3] * Math.PI / 2; arrive[(i + 1) % n] = h - b[3] * Math.PI / 2;
        }
        Path = new List<Arc>(); double s = 0;
        for (int i = 0; i < n; i++)
        {
            Arc c = new Arc(); c.X = w[i][0]; c.Y = w[i][1]; c.R = w[i][2]; c.Left = w[i][3] > 0; c.From = arrive[i]; double sweep = leave[i] - arrive[i];
            if (c.Left) { while (sweep < 0) sweep += 2 * Math.PI; while (sweep >= 2 * Math.PI) sweep -= 2 * Math.PI; } else { while (sweep > 0) sweep -= 2 * Math.PI; while (sweep <= -2 * Math.PI) sweep += 2 * Math.PI; }
            c.To = c.From + sweep; c.Start = s; s += Math.Abs(sweep) * c.R;
            double[] p = { c.X + c.R * Math.Cos(c.To), c.Y + c.R * Math.Sin(c.To) }; double[] b = w[(i + 1) % n]; double q0 = b[0] + b[2] * Math.Cos(arrive[(i + 1) % n]), q1 = b[1] + b[2] * Math.Sin(arrive[(i + 1) % n]);
            s += Math.Sqrt((p[0] - q0) * (p[0] - q0) + (p[1] - q1) * (p[1] - q1)); Path.Add(c);
        }
        return s;
    }
    // Slide the idler until the belt is a whole number of teeth long, as a tensioner would.
    static void SolveBelt()
    {
        double start = 84; BeltTeeth = (int)Math.Ceiling(BeltFor(start) / Tooth); double lo = 40, hi = start;
        for (int i = 0; i < 60; i++) { double m = (lo + hi) / 2; if (BeltFor(m) > BeltTeeth * Tooth) lo = m; else hi = m; }
        // pushing the idler inward (smaller x) makes the belt path longer
        IdlerX = (lo + hi) / 2; BeltLength = BeltFor(IdlerX);
    }
    // Point on the belt's pitch line at distance s, moved out by d (out = away from the teeth), with its heading.
    public static double[] BeltAt(double s, double d)
    {
        s = ((s % BeltLength) + BeltLength) % BeltLength; double x = 0, y = 0, h = 0;
        for (int i = 0; i < Path.Count; i++)
        {
            Arc c = Path[i]; double arc = Math.Abs(c.To - c.From) * c.R, next = i + 1 < Path.Count ? Path[i + 1].Start : BeltLength; if (s > next + 1e-9) continue;
            double k = c.Left ? 1 : -1;
            if (s <= c.Start + arc) { double a = c.From + k * (s - c.Start) / c.R; x = c.X + c.R * Math.Cos(a); y = c.Y + c.R * Math.Sin(a); h = a + k * Math.PI / 2; }
            else { h = c.To + k * Math.PI / 2; double e = s - c.Start - arc; x = c.X + c.R * Math.Cos(c.To) + e * Math.Cos(h); y = c.Y + c.R * Math.Sin(c.To) + e * Math.Sin(h); }
            break;
        }
        return new double[] { x - d * Math.Sin(h), y + d * Math.Cos(h), h };   // the belt runs clockwise, so "out" is to its left
    }
    // Angle of a tooth space on pulley i (0 crank, 1 exhaust cam, 2 intake cam) that lines up with a belt tooth
    public static double Phase(int i) { Arc c = Path[i]; double first = Math.Ceiling(c.Start / Tooth) * Tooth - c.Start; return c.From - first / c.R; }
    public static double[] BeltShape(double grow)
    {
        List<double> o = new List<double>(); Action<double, double> add = delegate(double s, double d) { double[] p = BeltAt(s, d); o.Add(p[0]); o.Add(p[1]); };
        for (int k = 0; k < BeltTeeth; k++) { double s = k * Tooth; add(s - 2.2, -Land); add(s - 1.6, -Land - ToothDeep); add(s + 1.6, -Land - ToothDeep); add(s + 2.2, -Land); }
        return o.ToArray();
    }
    public static double[] BeltBack() { List<double> o = new List<double>(); int n = BeltTeeth * 2; for (int i = 0; i < n; i++) { double[] p = BeltAt(i * BeltLength / n, Back); o.Add(p[0]); o.Add(p[1]); } return o.ToArray(); }
    // Pulley outline with a tooth space on the +X axis
    public static double[] Pulley(int teeth)
    {
        double r = PulleyR(teeth) - Land - 0.05, b = r - ToothDeep - 0.25, e = Math.Sqrt(r * r - 2.6 * 2.6); List<double> o = new List<double>();
        for (int k = 0; k < teeth; k++) { double a = 2 * Math.PI * k / teeth; foreach (double[] q in new double[][] { new double[] { e, -2.6 }, new double[] { b, -1.9 }, new double[] { b, 1.9 }, new double[] { e, 2.6 } }) { double x = q[0], y = q[1]; o.Add(x * Math.Cos(a) - y * Math.Sin(a)); o.Add(x * Math.Sin(a) + y * Math.Cos(a)); } }
        return o.ToArray();
    }

    // ---------- report ----------
    public static void Print()
    {
        Console.WriteLine("Displacement {0:0.0} cc per cylinder, {1:0} cc in all (published 2997)", Swept, 6 * Swept);
        Console.WriteLine("Block height {0} mm", Deck);
        double v = RoofVolume(Roof) + Math.PI * GasketR * GasketR * Gasket / 1000 + Math.PI * DishR * DishR * Dish / 1000;
        Console.WriteLine("Chamber roof {0:0.00} mm high = {1:0.0} cc, piston dish {2:0.00} mm deep = {3:0.0} cc, compression {4:0.00}:1", Roof, RoofVolume(Roof), Dish, Math.PI * DishR * DishR * Dish / 1000, (Swept + v) / v);
        Console.WriteLine("Cam centres at x = +-{0:0.00}, y = {1:0.00}; valve face to cam centre {2:0.000} (exhaust side {3:0.000})", CamX, CamY, CamD, ExLen + Crown + ExShim + ExBase + Film);
        foreach (bool i in new bool[] { true, false })
        {
            double worst = 1e9, slide = 0; for (double a = 0; a < 180; a += 0.25) { double h = 0.05, dd = (Lobe(i, a + h) - 2 * Lobe(i, a) + Lobe(i, a - h)) / (h * Deg * h * Deg); worst = Math.Min(worst, (i ? InBase : ExBase) + Lobe(i, a) + dd); slide = Math.Max(slide, Math.Abs(LobeSlope(i, a))); }
            double gap = 1e9, at = 0; for (double t = 0; t < 720; t += 0.5) { double g = ValveGap(i, 1, t); if (g < gap) { gap = g; at = t; } }
            Console.WriteLine("{0}: sharpest nose radius {1:0.0} mm (must stay above 0), contact slides {2:0.0} mm off centre, closest to the piston {3:0.00} mm at {4} deg", i ? "Intake lobe " : "Exhaust lobe", worst, slide, gap, at);
        }
        // The manual lists which valves are slack with cylinder 1 at the top, and one turn later.
        foreach (double t in new double[] { 0, 360 }) { string s = ""; foreach (bool i in new bool[] { false, true }) { s += i ? "  IN" : "EX"; for (int n = 1; n <= 6; n++) if (Lift(i, n, t) == 0 && Lift(i, n, t - 20) == 0 && Lift(i, n, t + 20) == 0) s += " " + n; } Console.WriteLine("Slack valves at {0} deg: {1}   (manual: {2})", t, s, t == 0 ? "EX 1 3 5  IN 1 2 4" : "EX 2 4 6  IN 3 5 6"); }
        // Shaking forces of six equal pistons: first order, second order, and their rocking moments
        double[] f = new double[8]; for (int n = 1; n <= 6; n++) for (int o = 1; o <= 2; o++) { double a = o * FireAt(n) * Deg, z = CylZ(n); int q = 4 * (o - 1); f[q] += Math.Cos(a); f[q + 1] += Math.Sin(a); f[q + 2] += z * Math.Cos(a); f[q + 3] += z * Math.Sin(a); }
        double big = 0; foreach (double x in f) big = Math.Max(big, Math.Abs(x)); Console.WriteLine("Largest leftover shaking term {0:0.000000} (0 = perfectly balanced)", big);
        Console.WriteLine("Belt {0} teeth, {1:0.000} mm, idler at x = {2:0.00}", BeltTeeth, BeltLength, IdlerX);
        for (int i = 0; i < Path.Count; i++) Console.WriteLine("   wheel {0}: wraps {1:0} deg, phase {2:0.000}", i, Math.Abs(Path[i].To - Path[i].From) / Deg, Phase(i) / Deg);
    }
}

using CoreGraphics;
using Foundation;
using UIKit;

namespace CanavarZiplatma;

// Ortak çizim kodunun (Cizer.cs) kullandığı türlerin iPhone/iPad karşılıkları.

public abstract class Brush : IDisposable
{
    public void Dispose() { }
}

public sealed class SolidBrush(Color renk) : Brush
{
    public Color Renk { get; } = renk;
}

public sealed class ColorBlend
{
    public Color[] Colors { get; init; } = [];
    public float[] Positions { get; init; } = [];
}

/// <summary>Yalnız yukarıdan aşağıya geçiş; oyunda başka yön kullanılmıyor.</summary>
public sealed class LinearGradientBrush(RectangleF yer, Color ust, Color alt) : Brush
{
    public RectangleF Yer { get; } = yer;
    public ColorBlend InterpolationColors { get; set; } = new() { Colors = [ust, alt], Positions = [0, 1] };
}

public static class Brushes
{
    public static readonly Brush White = new SolidBrush(Color.White), Black = new SolidBrush(Color.Black), Gold = new SolidBrush(Color.Gold),
        LightGreen = new SolidBrush(Color.LightGreen), LightGray = new SolidBrush(Color.LightGray), Red = new SolidBrush(Color.Red);
}

public enum LineJoin { Miter, Round }
public enum LineCap { Flat, Round }

public sealed class Pen(Color renk, float kalinlik) : IDisposable
{
    public Color Renk { get; } = renk;
    public float Kalinlik { get; } = kalinlik;
    public LineJoin LineJoin { get; init; }
    public LineCap Uc { get; init; }
    public void Dispose() { }
}

public sealed class Font(float boy, bool kalin)
{
    private UIFont? _yazi;
    public float Boy { get; } = boy;
    internal UIFont Yazi => _yazi ??= UIFont.SystemFontOfSize(Boy, kalin ? UIFontWeight.Bold : UIFontWeight.Regular)!;
}

public enum StringAlignment { Near, Center, Far }

public sealed class GraphicsPath : IDisposable
{
    internal readonly CGPath Yol = new();
    internal readonly List<RectangleF> Elipsler = [];
    private bool _basladi;

    public void AddEllipse(RectangleF r)
    {
        Yol.AddEllipseInRect(new CGRect(r.X, r.Y, r.Width, r.Height));
        Elipsler.Add(r);
    }

    public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4)
    {
        if (!_basladi) Yol.MoveToPoint(x1, y1);
        _basladi = true;
        Yol.AddCurveToPoint(x2, y2, x3, y3, x4, y4);
    }

    public void CloseFigure() => Yol.CloseSubpath();
    public void Dispose() => Yol.Dispose();
}

public sealed class Graphics
{
    private static readonly CGColorSpace Uzay = CGColorSpace.CreateDeviceRGB();
    private CGContext _t = null!;
    private int _derinlik;

    public void Basla(CGContext tuval)
    {
        _t = tuval;
        _derinlik = 0;
    }

    public int Save()
    {
        _t.SaveState();
        return _derinlik++;
    }

    public void Restore(int durum)
    {
        for (; _derinlik > durum; _derinlik--) _t.RestoreState();
    }

    /// <summary>Elipslerin içine çizilmesini engeller. Üst üste binen elipsler için her biri ayrı ayrı dışarıda bırakılır.</summary>
    public void DisaridaBirak(GraphicsPath yol)
    {
        foreach (var e in yol.Elipsler)
        {
            _t.BeginPath();
            _t.AddRect(new CGRect(-5000, -5000, 12000, 12000));
            _t.AddEllipseInRect(new CGRect(e.X, e.Y, e.Width, e.Height));
            _t.EOClip();
        }
    }

    public void IntersectClip(RectangleF r) => _t.ClipToRect(new CGRect(r.X, r.Y, r.Width, r.Height));

    /// <summary>Çizilmekte olan yolu fırçayla doldurur.</summary>
    private void Doldur(Brush firca)
    {
        if (firca is SolidBrush duz)
        {
            var r = duz.Renk;
            _t.SetFillColor(r.R / 255f, r.G / 255f, r.B / 255f, r.A / 255f);
            _t.FillPath();
            return;
        }
        var gecis = (LinearGradientBrush)firca;
        var renkler = gecis.InterpolationColors;
        var cg = renkler.Colors.Select(r => new CGColor(Uzay, [r.R / 255f, r.G / 255f, r.B / 255f, r.A / 255f])).ToArray();
        using (var dolgu = new CGGradient(Uzay, cg, renkler.Positions.Select(p => (nfloat)p).ToArray()))
        {
            _t.SaveState();
            _t.Clip();
            _t.DrawLinearGradient(dolgu, new CGPoint(0, gecis.Yer.Top), new CGPoint(0, gecis.Yer.Bottom),
                CGGradientDrawingOptions.DrawsBeforeStartLocation | CGGradientDrawingOptions.DrawsAfterEndLocation);
            _t.RestoreState();
        }
        foreach (var c in cg) c.Dispose();
    }

    private void Ciz(Pen k)
    {
        _t.SetStrokeColor(k.Renk.R / 255f, k.Renk.G / 255f, k.Renk.B / 255f, k.Renk.A / 255f);
        _t.SetLineWidth(k.Kalinlik);
        _t.SetLineJoin(k.LineJoin == LineJoin.Round ? CGLineJoin.Round : CGLineJoin.Miter);
        _t.SetLineCap(k.Uc == LineCap.Round ? CGLineCap.Round : CGLineCap.Butt);
        _t.StrokePath();
    }

    private void Noktalar(PointF[] noktalar, bool kapali)
    {
        _t.BeginPath();
        _t.MoveTo(noktalar[0].X, noktalar[0].Y);
        for (int i = 1; i < noktalar.Length; i++) _t.AddLineToPoint(noktalar[i].X, noktalar[i].Y);
        if (kapali) _t.ClosePath();
    }

    public void FillRectangle(Brush b, float x, float y, float en, float boy)
    {
        _t.BeginPath();
        _t.AddRect(new CGRect(x, y, en, boy));
        Doldur(b);
    }

    public void FillRectangle(Brush b, RectangleF r) => FillRectangle(b, r.X, r.Y, r.Width, r.Height);

    public void FillRoundRectangle(Brush b, RectangleF r, float kose)
    {
        using var yol = CGPath.FromRoundedRect(new CGRect(r.X, r.Y, r.Width, r.Height), kose, kose);
        _t.BeginPath();
        _t.AddPath(yol);
        Doldur(b);
    }

    public void FillEllipse(Brush b, float x, float y, float en, float boy)
    {
        _t.BeginPath();
        _t.AddEllipseInRect(new CGRect(x, y, en, boy));
        Doldur(b);
    }

    public void FillEllipse(Brush b, RectangleF r) => FillEllipse(b, r.X, r.Y, r.Width, r.Height);

    public void FillPolygon(Brush b, PointF[] noktalar)
    {
        Noktalar(noktalar, true);
        Doldur(b);
    }

    public void FillPath(Brush b, GraphicsPath yol)
    {
        _t.BeginPath();
        _t.AddPath(yol.Yol);
        Doldur(b);
    }

    public void DrawPath(Pen k, GraphicsPath yol)
    {
        _t.BeginPath();
        _t.AddPath(yol.Yol);
        Ciz(k);
    }

    public void DrawEllipse(Pen k, float x, float y, float en, float boy)
    {
        _t.BeginPath();
        _t.AddEllipseInRect(new CGRect(x, y, en, boy));
        Ciz(k);
    }

    public void DrawLine(Pen k, float x1, float y1, float x2, float y2)
    {
        _t.BeginPath();
        _t.MoveTo(x1, y1);
        _t.AddLineToPoint(x2, y2);
        Ciz(k);
    }

    public void DrawLines(Pen k, PointF[] noktalar)
    {
        Noktalar(noktalar, false);
        Ciz(k);
    }

    public float YaziGenisligi(string yazi, Font f)
    {
        using var metin = new NSString(yazi);
        return (float)metin.GetSizeUsingAttributes(new UIStringAttributes { Font = f.Yazi }).Width;
    }

    /// <summary>y, yazının üst kenarıdır; satır yerleri öbür sürümlerle aynıdır.</summary>
    public void DrawString(string yazi, Font f, Brush b, float x, float y, StringAlignment hiza = StringAlignment.Near)
    {
        var r = ((SolidBrush)b).Renk;
        using var renk = UIColor.FromRGBA(r.R, r.G, r.B, r.A);
        var bicim = new UIStringAttributes { Font = f.Yazi, ForegroundColor = renk };
        float bosluk = f.Boy / 6;
        foreach (string satir in yazi.Split('\n'))
        {
            float en = hiza == StringAlignment.Near ? 0 : YaziGenisligi(satir, f);
            float sol = hiza switch { StringAlignment.Center => x - en / 2, StringAlignment.Far => x - en - bosluk, _ => x + bosluk };
            using var metin = new NSString(satir);
            metin.DrawString(new CGPoint(sol, y + f.Boy * 1.08f - (float)f.Yazi.Ascender), bicim);
            y += f.Boy * 1.33f;
        }
    }
}

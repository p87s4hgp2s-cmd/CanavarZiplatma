using System.Diagnostics;
using CoreAnimation;
using CoreGraphics;
using Foundation;
using UIKit;

namespace CanavarZiplatma;

/// <summary>Oyunu çizen ve dokunmaları oyuna ileten ekran.</summary>
public sealed partial class OyunGorunumu : UIView
{
    private readonly Oyun _oyun = new();
    private readonly RekorListesi _rekorlar;
    private readonly string _rekorDosyasi, _yarimDosyasi;
    private readonly Graphics _grafik = new();
    private readonly Stopwatch _saat = Stopwatch.StartNew();
    private CADisplayLink? _zamanlayici;
    private int _kayitliRekor;
    private bool _oyunBitti, _araVerildi;
    private OyunDurumu _gorunenDurum = OyunDurumu.Baslangic;

    public OyunGorunumu(string klasor)
    {
        Directory.CreateDirectory(klasor);
        _rekorDosyasi = Path.Combine(klasor, "rekor.txt");
        _yarimDosyasi = Path.Combine(klasor, "yarim.txt");
        _rekorlar = new RekorListesi(Path.Combine(klasor, "rekorlar.json"));
        _kayitliRekor = _oyun.Rekor = int.TryParse(Oku(_rekorDosyasi), out int r) ? r : 0;
        YarimOyunuKaydet();
        BackgroundColor = UIColor.Black;
        MultipleTouchEnabled = true; // ikinci parmakla dokunuş da zıplatır
    }

    public override void MovedToWindow()
    {
        base.MovedToWindow();
        // Yeni telefonlardaki 3 kat yoğunluk gözle ayırt edilmez ama çizimi iki katından fazla yavaşlatır.
        if (Window != null) ContentScaleFactor = (nfloat)Math.Min(2, (double)TraitCollection.DisplayScale);
    }

    /// <summary>İsim kutusunda yazan ad; boşsa puan listeye girmez.</summary>
    public Func<string> IsimAl { get; set; } = () => "";
    /// <summary>Biten bir oyundan sonra yenisi başlamadan çağrılır; ileride reklam buraya bağlanabilir.</summary>
    public Action<Action> OyunArasi { get; set; } = devam => devam();
    public event Action<bool>? AnaEkranDegisti;
    public event Action? BosaDokunuldu;

    /// <summary>Oyun; kamera çentiği ve yuvarlak köşelerin dışında kalan alana sığdırılır.</summary>
    public (float Oran, float X, float Y) Olcek()
    {
        var pay = SafeAreaInsets;
        float sol = (float)pay.Left, en = (float)(Bounds.Width - pay.Left - pay.Right), boy = (float)Bounds.Height;
        float oran = Math.Min(en / Oyun.Genislik, boy / Oyun.Yukseklik);
        return (oran, sol + (en - Oyun.Genislik * oran) / 2, (boy - Oyun.Yukseklik * oran) / 2);
    }

    public void Surdur()
    {
        if (_zamanlayici != null) return;
        Sil(_yarimDosyasi);
        _saat.Restart();
        _zamanlayici = CADisplayLink.Create(() =>
        {
            float sure = (float)_saat.Elapsed.TotalSeconds;
            _saat.Restart();
            DenemeAdimi(ref sure);
            _oyun.Ilerlet(sure);
            DurumuIzle();
            SetNeedsDisplay();
        });
        _zamanlayici.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
    }

    /// <summary>Uygulama öne geçme hakkını yitirince (arama, bildirim, ana ekran) oyun molaya girer.</summary>
    public void Durdur()
    {
        _zamanlayici?.Invalidate();
        _zamanlayici = null;
        if (_oyun.Durum == OyunDurumu.Oynuyor) _oyun.DuraklatDevam();
        SetNeedsDisplay();
    }

    /// <summary>
    /// iPhone arka plandaki uygulamayı haber vermeden kapatabilir. Moladaki oyunun puanı bir kenara yazılır;
    /// oyuna dönülürse silinir, dönülmezse sonraki açılışta listeye eklenir.
    /// </summary>
    public void ArkaPlanaGecti()
    {
        if (_oyun.Durum == OyunDurumu.Durakladi) Yaz(_yarimDosyasi, $"{_oyun.Puan}\n{IsimAl()}");
    }

    private void YarimOyunuKaydet()
    {
        string[] satirlar = Oku(_yarimDosyasi).Split('\n', 2);
        Sil(_yarimDosyasi);
        if (satirlar.Length < 2 || !int.TryParse(satirlar[0], out int puan)) return;
        _rekorlar.Ekle(satirlar[1], puan);
        if (puan > _kayitliRekor) Yaz(_rekorDosyasi, (_kayitliRekor = _oyun.Rekor = puan).ToString());
    }

    public override void Draw(CGRect rect)
    {
        var tuval = UIGraphics.GetCurrentContext();
        var (oran, x, y) = Olcek();
        if (tuval == null || oran <= 0) return;
        tuval.SaveState();
        tuval.TranslateCTM(x, y);
        tuval.ScaleCTM(oran, oran);
        tuval.ClipToRect(new CGRect(0, 0, Oyun.Genislik, Oyun.Yukseklik));
        _grafik.Basla(tuval);
        Cizer.Ciz(_grafik, _oyun, _rekorlar, IsimAl());
        tuval.RestoreState();
    }

    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        var (oran, x, y) = Olcek();
        if (oran <= 0) return;
        DenemeDokunusu();
        foreach (var dokunus in touches.ToArray<UITouch>())
        {
            var p = dokunus.LocationInView(this);
            Dokunuldu(new PointF(((float)p.X - x) / oran, ((float)p.Y - y) / oran));
        }
    }

    // Yalnızca deneme derlemesinde (deneme\OtomatikDeneme.cs) içi doludur; normal sürümde hiç çağrılmaz.
    partial void DenemeAdimi(ref float sure);
    partial void DenemeDokunusu();

    private void Dokunuldu(PointF p)
    {
        if (_araVerildi) return;
        switch (_oyun.Durum)
        {
            case OyunDurumu.Baslangic:
                if (Cizer.BaslaYeri.Contains(p)) YeniOyun();
                else BosaDokunuldu?.Invoke();
                break;
            case OyunDurumu.Oynuyor:
                if (Cizer.MolaYeri.Contains(p)) _oyun.DuraklatDevam();
                else _oyun.Zipla();
                break;
            case OyunDurumu.Durakladi:
                if (Cizer.DevamYeri.Contains(p)) _oyun.DuraklatDevam();
                else if (Cizer.MolaAnaEkranYeri.Contains(p)) AnaEkranaDon();
                break;
            case OyunDurumu.Bitti when _oyun.BitisSuresi > 0.5f: // çarpma anındaki dokunuş düğmeye basmış sayılmasın
                if (Cizer.TekrarYeri.Contains(p)) YeniOyun();
                else if (Cizer.AnaEkranYeri.Contains(p)) AnaEkranaDon();
                break;
        }
        DurumuIzle();
    }

    private void YeniOyun()
    {
        if (!_oyunBitti)
        {
            _oyun.Baslat();
            return;
        }
        _oyunBitti = false;
        _araVerildi = true;
        OyunArasi(() =>
        {
            if (!_araVerildi) return;
            _araVerildi = false;
            _oyun.Baslat();
            DurumuIzle();
        });
    }

    private void AnaEkranaDon()
    {
        _oyun.Bitir(); // yarıda bırakılan oyunun puanı da kaydedilsin
        DurumuIzle();
        _oyun.BaslangicaDon();
        DurumuIzle();
    }

    private void DurumuIzle()
    {
        if (_oyun.Durum == _gorunenDurum) return;
        bool anaEkrandaydi = _gorunenDurum == OyunDurumu.Baslangic;
        _gorunenDurum = _oyun.Durum;
        if (_gorunenDurum == OyunDurumu.Bitti)
        {
            _oyunBitti = true;
            if (_oyun.Rekor > _kayitliRekor) Yaz(_rekorDosyasi, (_kayitliRekor = _oyun.Rekor).ToString());
            _rekorlar.Ekle(IsimAl(), _oyun.Puan);
        }
        bool anaEkranda = _gorunenDurum == OyunDurumu.Baslangic;
        if (anaEkranda != anaEkrandaydi) AnaEkranDegisti?.Invoke(anaEkranda);
    }

    // Dosya işleri başarısız olursa oyun yine de sürer.
    private static string Oku(string dosya)
    {
        try { return File.ReadAllText(dosya); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return ""; }
    }

    private static void Yaz(string dosya, string metin)
    {
        try { File.WriteAllText(dosya, metin); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    private static void Sil(string dosya)
    {
        try { File.Delete(dosya); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }
}

#if DENEME
using UIKit;

namespace CanavarZiplatma;

/// <summary>
/// Yalnızca deneme derlemesine girer. DENEME_KIPI=oto: oyunu baştan sona kendi oynar ve denetler.
/// DENEME_KIPI=dokunma: DokunmaTesti.swift gerçek dokunuşları yapar, burası ona oyunun durumunu bildirir.
/// </summary>
public sealed partial class OyunGorunumu
{
    private const string DenemeIsmi = "Çağrı Şİ";
    private readonly string _kip = Environment.GetEnvironmentVariable("DENEME_KIPI") ?? "";
    private readonly HashSet<string> _gorulen = [];
    private IEnumerator<float>? _senaryo;
    private float _bekle, _dondur;
    private bool _pilot, _dokunusBekliyor;
    private int _dokunusZiplamasi, _kare;
    private float _kareSuresi;

    private string DenemeDosyasi => Path.Combine(Path.GetDirectoryName(_rekorDosyasi)!, "deneme.txt");
    private UITextField? IsimKutusu => Superview?.Subviews.OfType<UITextField>().FirstOrDefault();

    partial void DenemeDokunusu() => _dokunusBekliyor = _oyun.Durum == OyunDurumu.Oynuyor && !_oyun.Havada;

    partial void DenemeAdimi(ref float sure)
    {
        if (_kip == "") return;
        _kare++;
        _kareSuresi += sure;
        if (_dokunusBekliyor && _oyun.Havada)
        {
            _dokunusBekliyor = false;
            _dokunusZiplamasi++;
        }
        if (_kip == "dokunma")
        {
            if (!_dokunusBekliyor && DenemePilotu.ZiplamaAni(_oyun)) _oyun.Zipla();
            DurumuBildir();
            return;
        }

        if (_dondur > 0) // ekran görüntüsü alınana dek oyun olduğu yerde kalır
        {
            _dondur -= sure;
            sure = 0;
            return;
        }
        if (_pilot)
        {
            if (DenemePilotu.ZiplamaAni(_oyun)) _oyun.Zipla();
            YenilikleriGoruntule();
            if (_dondur > 0) return;
        }
        if ((_bekle -= sure) > 0) return;
        _senaryo ??= Senaryo().GetEnumerator();
        try
        {
            if (_senaryo.MoveNext()) _bekle = _senaryo.Current;
            else _bekle = float.MaxValue;
        }
        catch (Exception h)
        {
            Kaydet("HATA senaryo durdu: " + h.GetType().Name + " " + h.Message);
            Kaydet("BITTI");
            _bekle = float.MaxValue;
        }
    }

    private IEnumerable<float> Senaryo()
    {
        yield return 2;
        Denetle("açılışta ana ekran", _oyun.Durum == OyunDurumu.Baslangic && IsimKutusu is { Hidden: false });
        IsimKutusu!.Text = DenemeIsmi;
        Goruntule("01-ana-ekran");
        yield return 0.1f;

        Dokun(Cizer.BaslaYeri);
        Denetle("BAŞLA oyunu başlatır", _oyun.Durum == OyunDurumu.Oynuyor && IsimKutusu.Hidden);
        yield return 0.2f;
        Dokunuldu(new PointF(600, 250));
        yield return 0.15f;
        Denetle("dokununca zıplar", _oyun.AyakYuksekligi > 20);
        Goruntule("02-zipliyor");
        yield return 0.1f;

        Dokun(Cizer.MolaYeri);
        double metre = _oyun.Metre;
        yield return 1;
        Denetle("mola oyunu durdurur", _oyun.Durum == OyunDurumu.Durakladi && _oyun.Metre == metre);
        Goruntule("03-mola");
        yield return 0.1f;
        Dokun(Cizer.DevamYeri);
        yield return 0.3f;
        Denetle("DEVAM oyunu sürdürür", _oyun.Durum == OyunDurumu.Oynuyor && _oyun.Metre > metre);

        _pilot = true;
        int enYuksek = 0, yeniden = 0;
        _kare = 0;
        _kareSuresi = 0;
        for (float gecen = 0; gecen < 260 && !_gorulen.IsSupersetOf(["kus", "gece", "meteor", "yildirim", "kalp"]); gecen += 0.25f)
        {
            yield return 0.25f;
            enYuksek = Math.Max(enYuksek, _oyun.Puan);
            if (_oyun.Durum != OyunDurumu.Bitti) continue;
            yield return 0.7f;
            yeniden++;
            Dokun(Cizer.TekrarYeri);
            Denetle("TEKRAR yeni oyun başlatır", _oyun.Durum == OyunDurumu.Oynuyor && _oyun.Puan == 0);
        }
        Kaydet($"BILGI en yüksek puan {enYuksek}, yeniden başlama {yeniden}, saniyede {_kare / Math.Max(1, _kareSuresi):0} kare, görülenler: {string.Join(' ', _gorulen)}");
        Denetle("uzun oyun zor etaplara ulaşır", _gorulen.Contains("gece") && (_gorulen.Contains("meteor") || _gorulen.Contains("yildirim")));

        _pilot = false;
        for (int i = 0; i < 160 && _oyun.Durum != OyunDurumu.Bitti; i++) yield return 0.25f;
        Denetle("çarpınca oyun biter", _oyun.Durum == OyunDurumu.Bitti);
        int puan = _oyun.Puan;
        Denetle("puan listeye girer", _rekorlar.Kayitlar.Any(k => k.Isim == DenemeIsmi && k.Puan == puan));
        // Dosyadan yeniden okunur: telefonda kapatıp açınca liste geri gelmeli.
        var okunan = new RekorListesi(Path.Combine(Path.GetDirectoryName(_rekorDosyasi)!, "rekorlar.json"));
        Denetle("rekor listesi dosyadan geri okunur", okunan.Kayitlar.SequenceEqual(_rekorlar.Kayitlar) && okunan.Kayitlar.Count > 0);
        Denetle("en yüksek puan dosyada", Oku(_rekorDosyasi) == _oyun.Rekor.ToString() && _oyun.Rekor >= puan);
        yield return 0.8f;
        Goruntule("08-oyun-bitti");
        yield return 0.1f;
        Dokun(Cizer.AnaEkranYeri);
        yield return 0.3f;
        Denetle("ANA EKRAN geri döner", _oyun.Durum == OyunDurumu.Baslangic && IsimKutusu is { Hidden: false } k && k.Text == DenemeIsmi);
        Goruntule("09-rekor-listesi");
        yield return 0.1f;
        Kaydet("BITTI");
    }

    private void YenilikleriGoruntule()
    {
        if (_oyun.Durum != OyunDurumu.Oynuyor) return;
        bool Var(Func<Engel, bool> uyar) => _oyun.Engeller.Any(uyar);
        if (Var(e => e is Kus { X: < 700 })) Yeni("kus", "04-kus");
        else if (_oyun.GununAni is > 45 and < 60) Yeni("gece", "05-gece");
        if (_dondur > 0) return;
        if (Var(e => e is MeteorGrubu { X: < 800 and > 600 })) Yeni("meteor", "06-meteor");
        else if (Var(e => e is Yildirim { X: < Oyun.CakilmaX and > 300 })) Yeni("yildirim", "06-yildirim");
        else if (Var(e => e is Kalp { X: < 800 })) Yeni("kalp", "07-kalp");
    }

    private void Yeni(string ad, string goruntu)
    {
        if (_gorulen.Add(ad)) Goruntule(goruntu);
    }

    private void Dokun(RectangleF yer) => Dokunuldu(new PointF(yer.X + yer.Width / 2, yer.Y + yer.Height / 2));

    private void Goruntule(string ad)
    {
        Kaydet("EKRAN " + ad);
        _dondur = 7;
    }

    private void Denetle(string ne, bool tamam) => Kaydet((tamam ? "TAMAM " : "HATA ") + ne);

    private void Kaydet(string satir) => File.AppendAllText(DenemeDosyasi, satir + "\n");

    private void DurumuBildir()
    {
        var (oran, x, y) = Olcek();
        var ayrac = System.Globalization.CultureInfo.InvariantCulture;
        string durum = string.Create(ayrac, $"{_oyun.Durum};{_dokunusZiplamasi};{_rekorlar.Kayitlar.Count};{_rekorlar.Kayitlar.FirstOrDefault()?.Isim};{oran};{x};{y}");
        if (AccessibilityValue == durum) return;
        IsAccessibilityElement = true;
        AccessibilityIdentifier = "oyun";
        AccessibilityValue = durum;
    }
}
#endif

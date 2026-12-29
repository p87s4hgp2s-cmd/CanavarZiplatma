namespace CanavarZiplatma;

public enum OyunDurumu { Baslangic, Oynuyor, Durakladi, Bitti }

public enum KusYolu
{
    /// <summary>Üzerinden zıplanır.</summary>
    Alcak,
    /// <summary>Canavarın baş hizasından gelir; bunun da üzerinden zıplanır.</summary>
    Orta,
    /// <summary>Yerde kalınırsa başın üstünden geçer; zıplayana çarpar.</summary>
    Yuksek
}

public abstract class Engel
{
    /// <summary>Sol kenarın ekrandaki yeri.</summary>
    public float X;
    public float Genislik;
    /// <summary>Dünya hızına göre çarpan (kuşlar biraz daha hızlı gelir).</summary>
    public virtual float HizCarpani => 1f;
    public abstract IEnumerable<RectangleF> CarpismaAlanlari();
}

public readonly record struct Agac(float Kayma, float Genislik, float Yukseklik, bool Cam);

public sealed class AgacGrubu : Engel
{
    public required IReadOnlyList<Agac> Agaclar { get; init; }

    public override IEnumerable<RectangleF> CarpismaAlanlari()
    {
        // Kenarlardan biraz pay bırakılır ki yaprağa sürtünmek oyunu bitirmesin.
        foreach (var a in Agaclar)
            yield return new RectangleF(X + a.Kayma + 6, Oyun.ZeminY - a.Yukseklik + 6, a.Genislik - 12, a.Yukseklik - 6);
    }
}

public sealed class Kus : Engel
{
    public const float Boy = 30;
    public required KusYolu Yol { get; init; }

    public override float HizCarpani => 1.15f;

    /// <summary>Kuşun üst kenarı. Kuş baştan sona bu yükseklikte düz uçar.</summary>
    public float Y => Oyun.ZeminY - Boy - Yol switch { KusYolu.Alcak => 8, KusYolu.Orta => 64, _ => 125 };

    public override IEnumerable<RectangleF> CarpismaAlanlari()
    {
        yield return new RectangleF(X + 7, Y + 5, Genislik - 14, Boy - 10);
    }
}

/// <summary>Sağ üstten çaprazlama düşer, canavarın önünde yere çakılır ve yanan bir kaya olarak yaklaşır; üzerinden zıplanır.</summary>
public sealed class MeteorGrubu : Engel
{
    public const float Cap = 42;
    private const float Aralik = 54;
    /// <summary>Düşüş yolunun eğimi: ekranın sağ üstünden çakılma noktasına.</summary>
    public const float Egim = Oyun.ZeminY / (Oyun.Genislik - Oyun.CakilmaX);

    public required int Adet { get; init; }
    public static float GrupGenisligi(int adet) => Cap + (adet - 1) * Aralik;

    /// <summary>Her meteorun sol üst köşesi ve yere değip değmediği.</summary>
    public IEnumerable<(float X, float Y, bool Yerde)> Meteorlar()
    {
        for (int i = 0; i < Adet; i++)
        {
            // Çift meteor yan yana, aynı anda yere değer.
            float yerY = Oyun.ZeminY - Cap + 6;
            yield return (X + i * Aralik, yerY - Math.Max(0, X - Oyun.CakilmaX) * Egim, X <= Oyun.CakilmaX);
        }
    }

    public override IEnumerable<RectangleF> CarpismaAlanlari()
    {
        foreach (var (x, y, _) in Meteorlar()) yield return new RectangleF(x + 6, y + 6, Cap - 12, Cap - 6);
    }
}

/// <summary>Gece, meteor gibi sağ üstten çaprazlama düşer; yerde açtığı delik elektrik saçarak yaklaşır, üzerinden zıplanır.</summary>
public sealed class Yildirim : Engel
{
    public const float Boy = 48;
    /// <summary>Çizgisinin şeklini belirler; her yıldırım farklı görünür.</summary>
    public required int Sekil { get; init; }
    public bool Dustu => X <= Oyun.CakilmaX;

    public override IEnumerable<RectangleF> CarpismaAlanlari()
    {
        if (Dustu) yield return new RectangleF(X + 7, Oyun.ZeminY - Boy + 8, Genislik - 14, Boy - 8);
    }
}

/// <summary>Engellerle aynı sırada gelir ama çarpmaz: dokununca bir can kazandırır.</summary>
public sealed class Kalp : Engel
{
    public const float Boy = 34;
    /// <summary>Kalbin altının yerden yüksekliği. Canavarın boyundan yüksekteyse zıplayarak alınır.</summary>
    public required float AltBosluk { get; init; }
    public bool ZiplamakGerekir => AltBosluk > Oyun.CanavarBoy;
    public float Y => Oyun.ZeminY - AltBosluk - Boy;

    public override IEnumerable<RectangleF> CarpismaAlanlari()
    {
        yield return new RectangleF(X, Y, Genislik, Boy);
    }
}

/// <summary>Oyunun kuralları. Ekrandan bağımsızdır; ölçüler 1100x500'lük sanal alandadır.</summary>
public sealed class Oyun
{
    public const float Genislik = 1100, Yukseklik = 500, ZeminY = 410;
    public const float CanavarX = 120, CanavarGenislik = 56, CanavarBoy = 96;
    /// <summary>Meteor ve yıldırımın yere değdiği X. En hızlı bölümlerde bile zıplama anından önce yerde olurlar.</summary>
    public const float CakilmaX = CanavarX + 460;

    // --- Ayarlar: oyunun zorluğu buradan değiştirilir ---
    public const float BaslangicHizi = 2.5f;
    // Her etapta hız ne kadar artar: 6 birime kadar 0,25; 15 birime kadar 0,1; sonrasında hep 0,05.
    private const float HizArtisi = 0.25f, IkinciArtisSiniri = 6f, IkinciArtis = 0.1f, UcuncuArtisSiniri = 15f, UcuncuArtis = 0.05f;
    /// <summary>Zor kurallar bu etapta başlar: üçlü ve dörtlü ağaçlar, orta kuş, gündüz meteor, gece yıldırım.</summary>
    public const int ZorEtap = 5;
    /// <summary>Kaç etapta bir kalp çıkar (10, 20, 30...).</summary>
    public const int KalpEtapAraligi = 10;
    private const float DokunulmazlikSuresi = 1.8f;
    /// <summary>Kalpli etapta kalp en erken bu kadar saniye sonra gelir; o sürede büyük uyarı yanıp söner.</summary>
    public const float KalpUyariSuresi = 3.2f;
    /// <summary>Güneşliyken meteor, geceleyin yıldırım gelme olasılığı.</summary>
    private const double GoktenDusmeOlasiligi = 0.3;
    public const int EtapPuani = 200;
    /// <summary>Bir gün-gece turu kaç saniye sürer (gündüz, gün batımı, gece, gün doğumu).</summary>
    public const float GunSuresi = 78;
    private const float PikselBirimHiz = 165; // 1 birim hız = saniyede 165 piksel
    private const float PikselMetre = 40;     // 1 metre = 40 piksel = 1 puan
    private const float YerCekimi = 2600, ZiplamaHizi = 960;

    private const float Adim = 1f / 120;
    private readonly Random _rastgele;
    private readonly List<Engel> _engeller = [];
    private Engel _siradaki = null!;
    private float _bekleme, _birikenSure, _dikeyHiz, _ziplamaIstegi;
    private float _kalpBekleme;
    private bool _kalpGonderildi;

    public Oyun(Random? rastgele = null)
    {
        _rastgele = rastgele ?? new Random();
        Sifirla();
        Durum = OyunDurumu.Baslangic;
    }

    public OyunDurumu Durum { get; private set; }
    public IReadOnlyList<Engel> Engeller => _engeller;
    public double Metre { get; private set; }
    /// <summary>Gün-gece turunun kaçıncı saniyesindeyiz.</summary>
    public float GununAni { get; private set; }
    public bool Gunesli => GununAni is < 22 or > 73;
    public bool Gece => GununAni is > 36 and < 64;
    /// <summary>Kalp uyarısı başlayalı kaç saniye oldu. Kalp alınınca ya da kaçınca eksiye döner (uyarı yok).</summary>
    public float KalpUyariAni { get; private set; } = -1;
    public double KayanPiksel => Metre * PikselMetre;
    public int Puan => (int)Metre;
    public int Etap => Puan / EtapPuani + 1;
    public float Hiz => EtapHizi(Etap);
    /// <summary>Kalan can; oyun 1 canla başlar.</summary>
    public int Can { get; private set; }
    /// <summary>Can kaybedince kısa süre hiçbir engel çarpmaz.</summary>
    public float DokunulmazSure { get; private set; }
    public float CanYazisiSuresi { get; private set; }
    public float PikselHizi => Hiz * PikselBirimHiz;
    public int Rekor { get; set; }
    public bool YeniRekor { get; private set; }
    /// <summary>Ayakların yerden yüksekliği.</summary>
    public float AyakYuksekligi { get; private set; }
    public bool Havada => AyakYuksekligi > 0 || _dikeyHiz > 0;
    public float EtapYazisiSuresi { get; private set; }
    public float BitisSuresi { get; private set; }

    public RectangleF CanavarAlani
    {
        get
        {
            return new RectangleF(CanavarX + 7, ZeminY - AyakYuksekligi - CanavarBoy + 4, CanavarGenislik - 14, CanavarBoy - 6);
        }
    }

    public static float EtapHizi(int etap)
    {
        int artis = etap - 1;
        int ilk = (int)MathF.Round((IkinciArtisSiniri - BaslangicHizi) / HizArtisi);
        int ikinci = (int)MathF.Round((UcuncuArtisSiniri - IkinciArtisSiniri) / IkinciArtis);
        if (artis <= ilk) return BaslangicHizi + HizArtisi * artis;
        if (artis <= ilk + ikinci) return IkinciArtisSiniri + IkinciArtis * (artis - ilk);
        return UcuncuArtisSiniri + UcuncuArtis * (artis - ilk - ikinci);
    }

    /// <summary>6 birimden hızlıyken zıplama aynı yükseklikte kalır ama hızla orantılı çabuklaşır;
    /// yoksa engel ekrana girdiğinde zıplamak için geç kalınmış olurdu.</summary>
    private float ZiplamaCabuklugu => Math.Max(1, Hiz / IkinciArtisSiniri);

    public void Baslat()
    {
        Sifirla();
        Durum = OyunDurumu.Oynuyor;
    }

    public void BaslangicaDon()
    {
        Sifirla();
        Durum = OyunDurumu.Baslangic;
    }

    public void Zipla() => _ziplamaIstegi = 0.12f; // inişten hemen önce basılırsa da sayılır

    public void DuraklatDevam()
    {
        if (Durum == OyunDurumu.Oynuyor) Durum = OyunDurumu.Durakladi;
        else if (Durum == OyunDurumu.Durakladi) Durum = OyunDurumu.Oynuyor;
    }

    public void Ilerlet(float sure)
    {
        if (Durum == OyunDurumu.Bitti) BitisSuresi += sure;
        // Bilgisayar takılırsa oyun bir anda ileri sıçramasın.
        _birikenSure = Math.Min(_birikenSure + sure, 0.1f);
        while (_birikenSure >= Adim)
        {
            _birikenSure -= Adim;
            if (Durum == OyunDurumu.Oynuyor) BirAdim();
        }
    }

    private void Sifirla()
    {
        _engeller.Clear();
        Metre = 0;
        GununAni = 0;
        AyakYuksekligi = _dikeyHiz = _ziplamaIstegi = _birikenSure = BitisSuresi = 0;
        YeniRekor = false;
        Can = 1;
        DokunulmazSure = CanYazisiSuresi = 0;
        KalpUyariAni = -1;
        EtapYazisiSuresi = 2;
        _siradaki = EngelUret();
        _bekleme = 0.6f;
    }

    private void BirAdim()
    {
        GununAni = (GununAni + Adim) % GunSuresi;
        int eskiEtap = Etap;
        Metre += PikselHizi * Adim / PikselMetre;
        if (KalpUyariAni >= 0) KalpUyariAni += Adim;
        if (Etap != eskiEtap)
        {
            EtapYazisiSuresi = 2;
            if (Etap % KalpEtapAraligi == 0) KalpUyarisiniBaslat();
        }
        else EtapYazisiSuresi = Math.Max(0, EtapYazisiSuresi - Adim);

        DokunulmazSure = Math.Max(0, DokunulmazSure - Adim);
        CanYazisiSuresi = Math.Max(0, CanYazisiSuresi - Adim);

        CanavariIlerlet();

        foreach (var e in _engeller) e.X -= PikselHizi * e.HizCarpani * Adim;
        _engeller.RemoveAll(e => e.X + e.Genislik < -20);

        if (_kalpGonderildi && !_engeller.Any(e => e is Kalp)) KalpUyariAni = -1;

        _bekleme -= Adim;
        if (_bekleme <= 0) SiradakiniGonder();

        var canavar = CanavarAlani;
        var degen = _engeller.Find(e => e.CarpismaAlanlari().Any(canavar.IntersectsWith));
        if (degen is Kalp)
        {
            _engeller.Remove(degen);
            Can++;
            CanYazisiSuresi = 1.5f;
        }
        else if (degen != null && DokunulmazSure <= 0)
        {
            Can--;
            if (Can > 0) DokunulmazSure = DokunulmazlikSuresi;
            else Bitir();
        }
    }

    private void KalpUyarisiniBaslat()
    {
        KalpUyariAni = 0;
        _kalpGonderildi = false;
        float etapSuresi = EtapPuani * PikselMetre / PikselHizi;
        _kalpBekleme = KalpUyariSuresi + _rastgele.NextSingle() * Math.Min(3, etapSuresi * 0.35f);
    }

    private void CanavariIlerlet()
    {
        if (_ziplamaIstegi > 0 && !Havada)
        {
            _dikeyHiz = ZiplamaHizi * ZiplamaCabuklugu;
            _ziplamaIstegi = 0;
        }
        _ziplamaIstegi -= Adim;

        if (!Havada) return;
        AyakYuksekligi += _dikeyHiz * Adim;
        _dikeyHiz -= YerCekimi * ZiplamaCabuklugu * ZiplamaCabuklugu * Adim;
        if (AyakYuksekligi <= 0) AyakYuksekligi = _dikeyHiz = 0;
    }

    /// <summary>Oyunu bitirir. Oyuncu yarıda çıkınca da çağrılır ki puanı kaybolmasın.</summary>
    public void Bitir()
    {
        if (Durum is not (OyunDurumu.Oynuyor or OyunDurumu.Durakladi)) return;
        Durum = OyunDurumu.Bitti;
        if (Puan <= Rekor) return;
        Rekor = Puan;
        YeniRekor = true;
    }

    private void SiradakiniGonder()
    {
        Engel giden;
        if (KalpUyariAni >= _kalpBekleme && !_kalpGonderildi)
        {
            // Kalp araya girer, sıradaki engel ondan sonraya kalır.
            giden = KalpUret();
            _kalpGonderildi = true;
        }
        else
        {
            // Sıra ona gelene dek gün döndüyse ya da kalp uyarısı başladıysa meteor ve yıldırım yerine ağaç çıkar.
            bool uygun = _siradaki switch { MeteorGrubu => MeteorDusebilir, Yildirim => YildirimDusebilir, _ => true };
            giden = uygun ? _siradaki : AgacUret();
            _siradaki = EngelUret();
        }
        giden.X = Genislik + 10;
        _engeller.Add(giden);

        // Aralık, iki engelin canavara VARIŞ süreleri arasında ölçülür. Böylece hızlı gelen
        // kuş öndeki ağacı yakalayıp geçilmesi imkânsız bir durum oluşturmaz.
        float enAz = Math.Max(0.95f, 1.35f - 0.06f * (Etap - 1));
        float aralik = enAz + _rastgele.NextSingle() * enAz * 0.75f;
        float varisFarki = VarisSuresi(giden) - VarisSuresi(_siradaki);
        _bekleme = aralik + giden.Genislik / PikselHizi + Math.Max(0, varisFarki);
    }

    private float VarisSuresi(Engel e) => (Genislik - CanavarX) / (PikselHizi * e.HizCarpani);

    private bool MeteorDusebilir => Etap >= ZorEtap && Gunesli && KalpUyariAni < 0;
    private bool YildirimDusebilir => Etap >= ZorEtap && Gece && KalpUyariAni < 0;

    private Kalp KalpUret()
    {
        // Üç kalpten ikisi yüksektedir, zıplamadan alınmaz.
        float yer = _rastgele.Next(3) == 0 ? 15 + _rastgele.NextSingle() * 40 : 155 + _rastgele.NextSingle() * 55;
        return new Kalp { Genislik = 38, AltBosluk = yer };
    }

    private Engel EngelUret()
    {
        if (MeteorDusebilir && _rastgele.NextDouble() < GoktenDusmeOlasiligi)
        {
            int meteor = _rastgele.Next(1, 3);
            return new MeteorGrubu { Adet = meteor, Genislik = MeteorGrubu.GrupGenisligi(meteor) };
        }
        if (YildirimDusebilir && _rastgele.NextDouble() < GoktenDusmeOlasiligi)
            return new Yildirim { Genislik = 50, Sekil = _rastgele.Next(1000) };

        // İlk 50 metre yalnız ağaç; sonra kuşlar da gelir ve etapla sıklaşır.
        double kusOlasiligi = Metre < 50 ? 0 : Math.Min(0.25 + 0.03 * Etap, 0.45);
        if (_rastgele.NextDouble() < kusOlasiligi)
        {
            KusYolu[] yollar = Etap < ZorEtap ? [KusYolu.Alcak, KusYolu.Yuksek] : [KusYolu.Alcak, KusYolu.Orta, KusYolu.Yuksek];
            return new Kus { Genislik = 48, Yol = yollar[_rastgele.Next(yollar.Length)] };
        }
        return AgacUret();
    }

    private AgacGrubu AgacUret()
    {
        // Etap ilerledikçe yan yana ağaç sayısı ve boyu artar.
        int enCok = Etap < ZorEtap ? 2 : 4;
        int enAz = Etap < ZorEtap ? 1 : 2;
        float enUzun = Math.Min(70 + 6 * (Etap - 1), 95);
        int adet = _rastgele.Next(enAz, enCok + 1);
        // Yavaşken dörtlü ağacın üstünden ancak ağaçlar kısaysa rahat atlanır.
        if (adet == 4 && Hiz < 4) enUzun = Math.Min(enUzun, 75);
        bool cam = _rastgele.Next(2) == 0;

        var agaclar = new List<Agac>();
        float x = 0;
        for (int i = 0; i < adet; i++)
        {
            float boy = enUzun - _rastgele.NextSingle() * 22;
            float en = 38 + _rastgele.NextSingle() * 6;
            agaclar.Add(new Agac(x, en, boy, cam));
            x += en - 6; // dallar hafifçe iç içe girer
        }
        return new AgacGrubu { Agaclar = agaclar, Genislik = x + 6 };
    }
}

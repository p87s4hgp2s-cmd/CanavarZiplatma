namespace CanavarZiplatma;

/// <summary>Oyunu ekrana çizer. Resim dosyası kullanılmaz, her şey kodla çizilir.</summary>
public static class Cizer
{
    private static readonly Font KucukYazi = new(17, kalin: false);
    private static readonly Font OrtaYazi = new(20, kalin: true);
    private static readonly Font DugmeYazi = new(24, kalin: true);
    private static readonly Font BuyukYazi = new(46, kalin: true);
    private static readonly Font DevYazi = new(96, kalin: true);
    private static readonly Font BaslikYazi = new(38, kalin: true);

    // Gökyüzünün gün içindeki renkleri (saniye, üst renk, alt renk). Aradaki anlar karıştırılır.
    private static readonly (float An, Color Ust, Color Alt)[] Gokler =
    [
        (0, Color.FromArgb(120, 195, 240), Color.FromArgb(225, 243, 250)),
        (16, Color.FromArgb(120, 195, 240), Color.FromArgb(225, 243, 250)),
        (24, Color.FromArgb(105, 150, 215), Color.FromArgb(253, 222, 170)),
        (31, Color.FromArgb(105, 90, 165), Color.FromArgb(250, 160, 110)),
        (38, Color.FromArgb(14, 20, 58), Color.FromArgb(58, 70, 125)),
        (66, Color.FromArgb(14, 20, 58), Color.FromArgb(58, 70, 125)),
        (72, Color.FromArgb(110, 120, 190), Color.FromArgb(250, 190, 170)),
        (Oyun.GunSuresi, Color.FromArgb(120, 195, 240), Color.FromArgb(225, 243, 250)),
    ];

    private static readonly RectangleF SolPencere = new(205, 52, 455, 345), SagPencere = new(672, 52, 300, 345);
    // Dokunulan yerler. İsim kutusu, açılan klavyenin altında kalmasın diye yukarıdadır.
    public static readonly RectangleF IsimKutusuYeri = new(262, 136, 340, 46);
    public static readonly RectangleF BaslaYeri = new(307, 312, 250, 66);
    /// <summary>Yalnız mağaza sürümünde görünür.</summary>
    public static readonly RectangleF GizlilikYeri = new(944, 440, 140, 48);
    public static bool GizlilikGorunur { get; set; }
    public static readonly RectangleF TekrarYeri = new(230, 258, 405, 58), AnaEkranYeri = new(230, 326, 405, 54);
    public static readonly RectangleF DevamYeri = new(280, 190, 260, 72), MolaAnaEkranYeri = new(560, 190, 260, 72);
    /// <summary>Görünen mola düğmesi küçük, dokunma alanı geniştir.</summary>
    public static readonly RectangleF MolaYeri = new(970, 0, 130, 100);

    public static void Ciz(Graphics g, Oyun o, RekorListesi rekorlar, string isim)
    {
        ArkaPlan(g, o);
        foreach (var y in o.Engeller.OfType<Yildirim>()) YildirimCiz(g, o, y);
        KalpUyarisiCiz(g, o); // engellerin arkasında kalır, hiçbirini örtmez
        foreach (var e in o.Engeller)
        {
            if (e is AgacGrubu grup)
                foreach (var a in grup.Agaclar) AgacCiz(g, grup.X + a.Kayma, a);
            else if (e is Kus kus)
                KusCiz(g, kus);
            else if (e is Kalp kalp)
            {
                // Uzaktan seçilsin diye kalbin çevresinde büyüyüp küçülen bir ışık vardır.
                float isik = 14 + 7 * MathF.Sin(o.KalpUyariAni * 9), ox = kalp.X + kalp.Genislik / 2, oy = kalp.Y + Kalp.Boy / 2;
                using var hale = new SolidBrush(Color.FromArgb(90, 255, 235, 120));
                foreach (float yari in new[] { 20 + isik, 12 + isik })
                    g.FillEllipse(hale, ox - yari, oy - yari, yari * 2, yari * 2);
                KalpCiz(g, kalp.X, kalp.Y + 3 * MathF.Sin(kalp.X * 0.03f), kalp.Genislik, Kalp.Boy);
            }
            else if (e is MeteorGrubu meteorlar)
                foreach (var (x, y, yerde) in meteorlar.Meteorlar()) MeteorCiz(g, x, y, yerde);
        }
        // Can kaybedince canavar, dokunulmaz olduğu sürece yanıp söner.
        if (o.DokunulmazSure <= 0 || (int)(o.DokunulmazSure * 10) % 2 == 0) CanavarCiz(g, o);
        Gosterge(g, o);
        if (o.CanYazisiSuresi > 0 && o.Durum == OyunDurumu.Oynuyor)
            Ortala(g, "+1 CAN", OrtaYazi, Brushes.Red, Oyun.CanavarX + 28, Oyun.ZeminY - o.AyakYuksekligi - 140);
        Mesajlar(g, o, rekorlar, isim);
    }

    /// <summary>0 = a'nın başı, 1 = b'nin sonu; arada yumuşak geçiş.</summary>
    private static float Gecis(float a, float b, float an)
    {
        float t = Math.Clamp((an - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static Color Karistir(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    private static void ArkaPlan(Graphics g, Oyun o)
    {
        float an = o.GununAni;
        // 0 = gündüz, 1 = gece
        float gece = Gecis(29, 38, an) - Gecis(65, 73, an);

        int s = 1;
        while (s < Gokler.Length - 1 && an > Gokler[s].An) s++;
        float ara = Gecis(Gokler[s - 1].An, Gokler[s].An, an);
        using (var gok = new LinearGradientBrush(new RectangleF(0, -1, Oyun.Genislik, Oyun.ZeminY + 2),
            Karistir(Gokler[s - 1].Ust, Gokler[s].Ust, ara), Karistir(Gokler[s - 1].Alt, Gokler[s].Alt, ara)))
            g.FillRectangle(gok, 0, 0, Oyun.Genislik, Oyun.ZeminY);

        double kayma = o.KayanPiksel;
        var tepeler = new RectangleF[5];
        for (int i = 0; i < tepeler.Length; i++)
            tepeler[i] = new RectangleF(Kaydir(i * 340, kayma * 0.3, 1700) - 450, Oyun.ZeminY - 80 - i % 2 * 35, 450, 260);

        // Güneş ve ay tepelerin arkasına batar: tepelerin olduğu yere çizilmezler.
        var onceki = g.Save();
        using (var tepeYolu = new GraphicsPath())
        {
            foreach (var t in tepeler) tepeYolu.AddEllipse(t);
            g.DisaridaBirak(tepeYolu);
        }
        g.IntersectClip(new RectangleF(0, 0, Oyun.Genislik, Oyun.ZeminY));

        if (gece > 0)
        {
            for (int i = 0; i < 60; i++)
            {
                float parlama = 0.65f + 0.35f * MathF.Sin(an * 2 + i);
                using var yildiz = new SolidBrush(Color.FromArgb((int)(230 * gece * parlama), 255, 250, 225));
                float cap = 1.5f + i % 3 * 0.8f;
                g.FillEllipse(yildiz, i * 197 % 1100, 45 + i * 83 % 250, cap, cap);
            }
        }

        float gunesBatis = Gecis(12, 36, an), gunesDogus = Gecis(66, Oyun.GunSuresi, an);
        float gunesY = 95 + 340 * (gunesBatis - gunesDogus);
        using (var gunes = new SolidBrush(Color.FromArgb(230, Karistir(Color.FromArgb(255, 236, 150), Color.FromArgb(255, 140, 70), gunesBatis - gunesDogus))))
            g.FillEllipse(gunes, 830, gunesY, 70, 70);

        AyCiz(g, 600, 430 - 345 * (Gecis(34, 44, an) - Gecis(62, 71, an)));
        g.Restore(onceki);

        using var bulut = new SolidBrush(Color.FromArgb((int)(190 - 135 * gece), Color.White));
        for (int i = 0; i < 5; i++)
        {
            float x = Kaydir(i * 290, kayma * 0.12, 1450) - 150;
            float y = 85 + i * 53 % 110;
            g.FillEllipse(bulut, x, y + 12, 110, 28);
            g.FillEllipse(bulut, x + 20, y, 45, 38);
            g.FillEllipse(bulut, x + 50, y + 4, 40, 34);
        }

        using var tepe = new SolidBrush(Color.FromArgb(120, Karistir(Color.FromArgb(95, 155, 115), Color.FromArgb(40, 65, 85), gece)));
        foreach (var t in tepeler) g.FillEllipse(tepe, t);

        using var toprak = new SolidBrush(Karistir(Color.FromArgb(176, 132, 88), Color.FromArgb(88, 70, 72), gece));
        using var cim = new SolidBrush(Karistir(Color.FromArgb(96, 170, 72), Color.FromArgb(48, 105, 72), gece));
        using var tas = new SolidBrush(Karistir(Color.FromArgb(148, 106, 68), Color.FromArgb(68, 54, 60), gece));
        g.FillRectangle(toprak, 0, Oyun.ZeminY, Oyun.Genislik, Oyun.Yukseklik - Oyun.ZeminY);
        g.FillRectangle(cim, 0, Oyun.ZeminY - 2, Oyun.Genislik, 14);
        for (int i = 0; i < 16; i++)
            g.FillEllipse(tas, Kaydir(i * 75, kayma, 1200) - 50, Oyun.ZeminY + 26 + i * 37 % 48, 10 + i % 3 * 7, 6);
    }

    private static void AyCiz(Graphics g, float x, float y)
    {
        using var hale = new SolidBrush(Color.FromArgb(28, 220, 228, 255));
        using var ay = new SolidBrush(Color.FromArgb(240, 240, 225));
        using var krater = new SolidBrush(Color.FromArgb(212, 212, 200));
        g.FillEllipse(hale, x - 22, y - 22, 114, 114);
        g.FillEllipse(hale, x - 11, y - 11, 92, 92);
        g.FillEllipse(ay, x, y, 70, 70);
        g.FillEllipse(krater, x + 14, y + 16, 16, 16);
        g.FillEllipse(krater, x + 41, y + 27, 11, 11);
        g.FillEllipse(krater, x + 25, y + 45, 13, 13);
        g.FillEllipse(krater, x + 43, y + 9, 7, 7);
    }

    private static float Kaydir(double baslangic, double kayma, double tur) =>
        (float)(((baslangic - kayma) % tur + tur) % tur);

    private static void AgacCiz(Graphics g, float x, Agac a)
    {
        float ust = Oyun.ZeminY - a.Yukseklik, orta = x + a.Genislik / 2;
        using var govde = new SolidBrush(Color.FromArgb(118, 78, 44));
        using var koyu = new SolidBrush(Color.FromArgb(30, 105, 55));
        using var acik = new SolidBrush(Color.FromArgb(58, 145, 75));
        g.FillRectangle(govde, orta - 5, Oyun.ZeminY - a.Yukseklik * 0.35f, 10, a.Yukseklik * 0.35f + 2);

        if (a.Cam)
        {
            for (int i = 2; i >= 0; i--)
            {
                float yari = a.Genislik / 2 * (0.6f + 0.2f * i);
                float y = ust + a.Yukseklik * 0.2f * i;
                g.FillPolygon(i == 1 ? acik : koyu,
                    [new PointF(orta, y), new PointF(orta - yari, y + a.Yukseklik * 0.38f), new PointF(orta + yari, y + a.Yukseklik * 0.38f)]);
            }
        }
        else
        {
            float tac = a.Yukseklik * 0.72f;
            g.FillEllipse(koyu, x, ust, a.Genislik, tac);
            g.FillEllipse(acik, x + 6, ust + 5, a.Genislik * 0.5f, tac * 0.5f);
        }
    }

    private static void KusCiz(Graphics g, Kus k)
    {
        float x = k.X, y = k.Y;
        float kanat = MathF.Sin(k.X * 0.06f) * 17;
        using var govde = new SolidBrush(Color.FromArgb(200, 62, 62));
        using var kanatRengi = new SolidBrush(Color.FromArgb(140, 35, 45));
        using var gaga = new SolidBrush(Color.FromArgb(250, 185, 50));
        g.FillPolygon(govde, [new PointF(x + 36, y + 14), new PointF(x + 50, y + 6), new PointF(x + 50, y + 20)]);
        g.FillEllipse(govde, x + 8, y + 5, 34, 20);
        g.FillEllipse(govde, x + 3, y + 3, 17, 17);
        g.FillPolygon(gaga, [new PointF(x + 5, y + 9), new PointF(x - 6, y + 13), new PointF(x + 5, y + 16)]);
        g.FillEllipse(Brushes.White, x + 6, y + 6, 7, 7);
        g.FillEllipse(Brushes.Black, x + 7, y + 8, 3.5f, 3.5f);
        g.FillPolygon(kanatRengi, [new PointF(x + 18, y + 13), new PointF(x + 35, y + 13), new PointF(x + 33, y + 13 - kanat)]);
    }

    private static void MeteorCiz(Graphics g, float x, float y, bool yerde)
    {
        const float cap = MeteorGrubu.Cap;
        float ox = x + cap / 2, oy = y + cap / 2;
        // Alev: düşerken geldiği yöne (sağ üste) uzanır, yerdeyken yukarı doğru yanar.
        float yonX = yerde ? 0.25f : 1, yonY = yerde ? -1 : -MeteorGrubu.Egim;
        float boy = MathF.Sqrt(yonX * yonX + yonY * yonY);
        yonX /= boy; yonY /= boy;
        float titreme = 5 * MathF.Sin(x * 0.11f), yari = cap / 2 + 1;
        foreach (var (uzunluk, en, renk) in new[]
        {
            (yerde ? 44f : 130f, 1f, Color.FromArgb(170, 235, 60, 30)),
            (yerde ? 34f : 90f, 0.75f, Color.FromArgb(210, 255, 140, 30)),
            (yerde ? 26f : 58f, 0.5f, Color.FromArgb(230, 255, 230, 110)),
        })
        {
            using var alev = new SolidBrush(renk);
            g.FillPolygon(alev,
            [
                new PointF(ox - yonY * yari * en, oy + yonX * yari * en),
                new PointF(ox + yonX * (uzunluk + titreme), oy + yonY * (uzunluk + titreme)),
                new PointF(ox + yonY * yari * en, oy - yonX * yari * en)
            ]);
        }
        using var kaya = new SolidBrush(Color.FromArgb(98, 62, 52));
        using var kor = new Pen(Color.FromArgb(255, 120, 40), 3);
        using var krater = new SolidBrush(Color.FromArgb(62, 38, 36));
        g.FillEllipse(kaya, x, y, cap, cap);
        g.DrawEllipse(kor, x + 1, y + 1, cap - 2, cap - 2);
        g.FillEllipse(krater, x + 9, y + 11, 11, 10);
        g.FillEllipse(krater, x + 24, y + 20, 9, 8);
        g.FillEllipse(krater, x + 13, y + 27, 7, 6);
    }

    /// <summary>Kara buluttan çaprazlama iner, yere değince gökyüzü parlar, yerde elektrik saçan ufak bir delik kalır.</summary>
    private static void YildirimCiz(Graphics g, Oyun o, Yildirim y)
    {
        const float zemin = Oyun.ZeminY, bulutY = 82;
        float orta = y.X + y.Genislik / 2, dususX = Oyun.CakilmaX + y.Genislik / 2;
        float bulutX = dususX + (zemin - bulutY) / MeteorGrubu.Egim;
        float dusus = (Oyun.CakilmaX - y.X) / o.PikselHizi; // düşeli kaç saniye oldu; düşmeden önce eksi

        // Çakma: gökyüzü bir kez aydınlanıp söner
        if (dusus is >= 0 and < 0.35f && o.Durum != OyunDurumu.Bitti)
        {
            using var parlama = new SolidBrush(Color.FromArgb((int)(150 * (1 - dusus / 0.35f)), 215, 225, 255));
            g.FillRectangle(parlama, 0, 38, Oyun.Genislik, zemin - 40);
        }

        if (y.Dustu) DelikCiz(g, y);
        if (dusus >= 0.35f) return;

        // Yıldırımın ucu meteorla aynı eğimde iner; yere değince deliğe bağlı kalıp söner.
        float ucY = Math.Min(zemin, zemin - (orta - dususX) * MeteorGrubu.Egim);
        if (ucY > bulutY)
        {
            var rastgele = new Random(y.Sekil);
            var noktalar = new List<PointF> { new(bulutX, bulutY) };
            for (int i = 1; i < 9; i++)
            {
                // Kırıklar çizginin iki yanına sırayla sapar. Yerleri sabittir, uç indikçe yenileri görünür.
                float t = i / 9f, sapma = (i % 2 == 0 ? 1 : -1) * (10 + rastgele.NextSingle() * 16);
                float kirikY = bulutY + (zemin - bulutY) * t;
                if (kirikY >= ucY - 8) break;
                noktalar.Add(new PointF(bulutX + (orta - bulutX) * (kirikY - bulutY) / (ucY - bulutY) + sapma * 0.6f, kirikY + sapma * 0.75f));
            }
            noktalar.Add(new PointF(orta, ucY));
            if (noktalar.Count > 5)
            {
                var kok = noktalar[4];
                Zikzak(g, [kok, new(kok.X - 48, kok.Y + 6), new(kok.X - 62, kok.Y + 38), new(kok.X - 108, kok.Y + 52)], 0.5f);
            }
            Zikzak(g, noktalar.ToArray(), 1);
            if (!y.Dustu)
            {
                using var uc = new SolidBrush(Color.FromArgb(150, 170, 210, 255));
                g.FillEllipse(uc, orta - 15, ucY - 15, 30, 30);
                g.FillEllipse(Brushes.White, orta - 6, ucY - 6, 12, 12);
            }
        }

        using var bulut = new SolidBrush(Color.FromArgb(240, 70, 74, 98));
        g.FillEllipse(bulut, bulutX - 75, 58, 150, 40);
        g.FillEllipse(bulut, bulutX - 45, 42, 60, 46);
        g.FillEllipse(bulut, bulutX, 46, 50, 40);
    }

    private static void DelikCiz(Graphics g, Yildirim y)
    {
        const float zemin = Oyun.ZeminY;
        using (var isik = new SolidBrush(Color.FromArgb(70, 120, 190, 255)))
            g.FillEllipse(isik, y.X - 6, zemin - Yildirim.Boy - 4, y.Genislik + 12, Yildirim.Boy + 16);
        using (var kenar = new SolidBrush(Color.FromArgb(120, 98, 92)))
            g.FillEllipse(kenar, y.X - 2, zemin - 5, y.Genislik + 4, 22);
        using (var delik = new SolidBrush(Color.FromArgb(12, 10, 20)))
            g.FillEllipse(delik, y.X + 3, zemin - 2, y.Genislik - 6, 16);

        // Delikten çıkan, kısa aralıklarla şekil değiştiren elektrik
        var kivilcim = new Random(y.Sekil + (int)(y.X / 40));
        for (int i = 0; i < 4; i++)
        {
            float x = y.X + 10 + i * 10;
            Zikzak(g,
            [
                new(x, zemin + 6), new(x + kivilcim.Next(-9, 10), zemin - Yildirim.Boy * 0.3f),
                new(x + kivilcim.Next(-9, 10), zemin - Yildirim.Boy * 0.62f), new(x + kivilcim.Next(-9, 10), zemin - Yildirim.Boy + kivilcim.Next(12))
            ], 0.45f);
        }
    }

    private static void Zikzak(Graphics g, PointF[] noktalar, float kalinlik)
    {
        using var dis = new Pen(Color.FromArgb(120, 110, 170, 255), 14 * kalinlik) { LineJoin = LineJoin.Round };
        using var orta = new Pen(Color.FromArgb(255, 255, 235, 90), 7 * kalinlik) { LineJoin = LineJoin.Round };
        using var ic = new Pen(Color.White, 3 * kalinlik) { LineJoin = LineJoin.Round };
        g.DrawLines(dis, noktalar);
        g.DrawLines(orta, noktalar);
        g.DrawLines(ic, noktalar);
    }

    /// <summary>Kalpli etapta: gökyüzü pembe pembe yanıp söner, dev etap yazısı kalplerle birkaç kez belirir.</summary>
    private static void KalpUyarisiCiz(Graphics g, Oyun o)
    {
        float an = o.KalpUyariAni;
        if (an < 0 || o.Durum is OyunDurumu.Bitti or OyunDurumu.Durakladi) return;
        const float vurus = Oyun.KalpUyariSuresi / 4; // dört kez belirir
        float guc = MathF.Sin(MathF.PI * (an % vurus) / vurus);

        using (var pembe = new SolidBrush(Color.FromArgb((int)(125 * guc), 255, 60, 120)))
            g.FillRectangle(pembe, 0, 38, Oyun.Genislik, Oyun.ZeminY - 40);

        int saydamlik = (int)(255 * Math.Min(1, guc * 1.8f));
        using var golge = new SolidBrush(Color.FromArgb(saydamlik, 110, 0, 50));
        using var beyaz = new SolidBrush(Color.FromArgb(saydamlik, Color.White));
        using var sari = new SolidBrush(Color.FromArgb(saydamlik, 255, 235, 90));
        const float orta = Oyun.Genislik / 2;
        if (an < Oyun.KalpUyariSuresi)
        {
            string yazi = $"ETAP {o.Etap}";
            float yarim = g.YaziGenisligi(yazi, DevYazi) / 2 + 16;
            Ortala(g, yazi, DevYazi, golge, orta + 4, 56);
            Ortala(g, yazi, DevYazi, beyaz, orta, 52);
            float kalp = 70 + 22 * guc;
            KalpCiz(g, orta - yarim - 60 - kalp / 2, 118 - kalp / 2, kalp, kalp * 0.9f);
            KalpCiz(g, orta + yarim + 60 - kalp / 2, 118 - kalp / 2, kalp, kalp * 0.9f);
            Ortala(g, "KALP GELİYOR!", BuyukYazi, golge, orta + 2, 178);
            Ortala(g, "KALP GELİYOR!", BuyukYazi, sari, orta, 176);
        }
        else
        {
            Ortala(g, "KALP GELİYOR!", BuyukYazi, golge, orta + 2, 58);
            Ortala(g, "KALP GELİYOR!", BuyukYazi, sari, orta, 56);
        }
    }

    private static void KalpCiz(Graphics g, float x, float y, float en, float boy)
    {
        using var yol = new GraphicsPath();
        yol.AddBezier(x + en / 2, y + boy * 0.25f, x + en * 0.35f, y - boy * 0.12f, x - en * 0.12f, y, x, y + boy * 0.38f);
        yol.AddBezier(x, y + boy * 0.38f, x + en * 0.05f, y + boy * 0.65f, x + en * 0.35f, y + boy * 0.8f, x + en / 2, y + boy);
        yol.AddBezier(x + en / 2, y + boy, x + en * 0.65f, y + boy * 0.8f, x + en * 0.95f, y + boy * 0.65f, x + en, y + boy * 0.38f);
        yol.AddBezier(x + en, y + boy * 0.38f, x + en * 1.12f, y, x + en * 0.65f, y - boy * 0.12f, x + en / 2, y + boy * 0.25f);
        yol.CloseFigure();
        using var kirmizi = new SolidBrush(Color.FromArgb(240, 45, 80));
        using var kenar = new Pen(Color.White, en * 0.06f);
        using var parlak = new SolidBrush(Color.FromArgb(170, Color.White));
        g.FillPath(kirmizi, yol);
        g.DrawPath(kenar, yol);
        g.FillEllipse(parlak, x + en * 0.17f, y + boy * 0.18f, en * 0.17f, boy * 0.17f);
    }

    private static void CanavarCiz(Graphics g, Oyun o)
    {
        const float en = Oyun.CanavarGenislik, boy = Oyun.CanavarBoy;
        float x = Oyun.CanavarX, alt = Oyun.ZeminY - o.AyakYuksekligi, ust = alt - boy;
        bool carpti = o.Durum == OyunDurumu.Bitti;

        float golge = Math.Max(0.4f, 1 - o.AyakYuksekligi / 300);
        using (var golgeRengi = new SolidBrush(Color.FromArgb(60, Color.Black)))
            g.FillEllipse(golgeRengi, x + en / 2 - 28 * golge, Oyun.ZeminY - 2, 56 * golge, 8);

        using var turuncu = new SolidBrush(Color.FromArgb(255, 140, 50));
        using var pembe = new SolidBrush(Color.FromArgb(255, 105, 170));
        using var sari = new SolidBrush(Color.FromArgb(255, 222, 95));
        using var yesil = new SolidBrush(Color.FromArgb(110, 215, 90));
        using var mavi = new SolidBrush(Color.FromArgb(45, 150, 235));
        using var kirmizi = new SolidBrush(Color.FromArgb(230, 60, 75));

        // Yerdeyken bacaklar koşar, havadayken toplanır.
        float faz = o.Havada ? 0 : MathF.Sin((float)(o.KayanPiksel * 0.07 % (2 * Math.PI)));
        g.FillEllipse(kirmizi, x + 9 + faz * 7, alt - 14 - Math.Max(0, faz) * 6, 19, 14);
        g.FillEllipse(kirmizi, x + 29 - faz * 7, alt - 14 - Math.Max(0, -faz) * 6, 19, 14);

        // Kuyruk ve sırt dikenleri
        g.FillPolygon(mavi, [new PointF(x + 10, alt - 32), new PointF(x - 18, alt - 40 + faz * 5), new PointF(x + 10, alt - 14)]);
        Brush[] dikenler = [pembe, turuncu, sari, yesil];
        for (int i = 0; i < dikenler.Length; i++)
        {
            float y = ust + 20 + i * 11, girinti = i is 0 ? 5 : i is 1 ? 1 : 0;
            g.FillPolygon(dikenler[i], [new PointF(x + 8, y), new PointF(x - 9 + girinti, y + 3), new PointF(x + 8, y + 12)]);
        }

        // Boynuzlar
        g.FillPolygon(sari, [new PointF(x + 12, ust + 18), new PointF(x + 8, ust - 4), new PointF(x + 24, ust + 10)]);
        g.FillPolygon(sari, [new PointF(x + 33, ust + 10), new PointF(x + 48, ust - 4), new PointF(x + 45, ust + 18)]);

        // Gövde: yukarıdan aşağıya mordan pembeye, oradan turkuaza döner
        var govdeYeri = new RectangleF(x, ust + 5, en, boy - 13);
        using (var govde = new LinearGradientBrush(RectangleF.Inflate(govdeYeri, 1, 1), Color.Black, Color.Black))
        {
            govde.InterpolationColors = new ColorBlend
            {
                Colors = carpti
                    ? [Color.FromArgb(150, 125, 165), Color.FromArgb(185, 150, 170), Color.FromArgb(130, 165, 170)]
                    : [Color.FromArgb(135, 70, 215), Color.FromArgb(225, 80, 175), Color.FromArgb(35, 195, 200)],
                Positions = [0, 0.5f, 1]
            };
            g.FillEllipse(govde, govdeYeri);
        }
        g.FillEllipse(sari, x + 15, ust + boy * 0.58f, 32, boy * 0.29f);
        g.FillEllipse(turuncu, x + 21, ust + boy * 0.64f, 20, 4);
        g.FillEllipse(turuncu, x + 20, ust + boy * 0.71f, 22, 4);
        g.FillEllipse(turuncu, x + 22, ust + boy * 0.78f, 18, 4);
        g.FillEllipse(yesil, x + 5, ust + boy * 0.55f, 7, 7);
        g.FillEllipse(yesil, x + 6, ust + boy * 0.68f, 5, 5);

        // Kol: koşarken sallanır, zıplarken yukarı kalkar
        using (var kol = new Pen(Color.FromArgb(45, 150, 235), 8) { Uc = LineCap.Round })
            g.DrawLine(kol, x + 12, ust + boy * 0.6f, x + 6 + faz * 5, ust + boy * (o.Havada ? 0.44f : 0.76f));

        // Gözler
        float gozY = ust + boy * 0.19f;
        const float goz = 18;
        foreach (float gozX in new[] { x + 17, x + 36 })
        {
            g.FillEllipse(Brushes.White, gozX, gozY, goz, goz);
            if (carpti)
            {
                using var kalem = new Pen(Color.Black, 2.5f);
                g.DrawLine(kalem, gozX + 4, gozY + 4, gozX + goz - 4, gozY + goz - 4);
                g.DrawLine(kalem, gozX + goz - 4, gozY + 4, gozX + 4, gozY + goz - 4);
            }
            else
            {
                g.FillEllipse(mavi, gozX + 6, gozY + 4, 11, 11);
                g.FillEllipse(Brushes.Black, gozX + 9, gozY + 6, 6, 6);
            }
        }
        g.FillEllipse(pembe, x + 10, ust + boy * 0.4f, 9, 6);

        // Dişli ağız
        float agizY = ust + boy * 0.45f;
        using var agiz = new SolidBrush(Color.FromArgb(70, 10, 50));
        g.FillRectangle(agiz, x + 22, agizY, 28, 9);
        for (int i = 0; i < 3; i++)
            g.FillPolygon(Brushes.White,
                [new PointF(x + 23 + i * 9, agizY), new PointF(x + 31 + i * 9, agizY), new PointF(x + 27 + i * 9, agizY + 6)]);
    }

    private static void Gosterge(Graphics g, Oyun o)
    {
        using var zemin = new SolidBrush(Color.FromArgb(120, 25, 30, 50));
        g.FillRectangle(zemin, 0, 0, Oyun.Genislik, 38);
        g.DrawString($"Puan: {o.Puan}", OrtaYazi, Brushes.White, 16, 5);
        g.DrawString($"Etap: {o.Etap}", OrtaYazi, Brushes.White, 168, 5);
        g.DrawString($"Hız: {o.Hiz:0.0#}", OrtaYazi, Brushes.White, 282, 5);
        g.DrawString($"Rekor: {Math.Max(o.Rekor, o.Puan)}", OrtaYazi, Brushes.Gold, 402, 5);
        KalpCiz(g, 585, 8, 24, 22);
        g.DrawString($"x {o.Can}", OrtaYazi, Brushes.White, 613, 5);
        if (o.Durum == OyunDurumu.Oynuyor)
        {
            using var dugme = new SolidBrush(Color.FromArgb(150, 25, 30, 50));
            g.FillRoundRectangle(dugme, new RectangleF(1022, 6, 64, 58), 12);
            g.FillRectangle(Brushes.White, 1040, 19, 10, 32);
            g.FillRectangle(Brushes.White, 1058, 19, 10, 32);
        }
    }

    private static void Mesajlar(Graphics g, Oyun o, RekorListesi rekorlar, string isim)
    {
        float orta = SolPencere.X + SolPencere.Width / 2;
        switch (o.Durum)
        {
            case OyunDurumu.Baslangic:
                Pencere(g, SolPencere);
                Ortala(g, "CANAVAR ZIPLATMA", BaslikYazi, Brushes.Gold, orta, 58);
                Ortala(g, "Adın (istersen boş bırak)", KucukYazi, Brushes.White, orta, 108);
                Ortala(g, "İsim yazarsan puanın rekor listesine girer.", KucukYazi, Brushes.LightGray, orta, 188);
                Ortala(g, "Zıplamak için ekrana dokun.\nAğaç, alçak ve orta kuşların üstünden zıpla,\nyüksek kuşta yerde kal!", KucukYazi, Brushes.White, orta, 226);
                Dugme(g, BaslaYeri, "BAŞLA", true);
                if (GizlilikGorunur) Dugme(g, GizlilikYeri, "Gizlilik", false);
                RekorTablosu(g, rekorlar);
                break;
            case OyunDurumu.Durakladi:
                Pencere(g, new RectangleF(250, 100, 600, 190));
                Ortala(g, "MOLA", BuyukYazi, Brushes.Gold, Oyun.Genislik / 2, 112);
                Dugme(g, DevamYeri, "DEVAM", true);
                Dugme(g, MolaAnaEkranYeri, "ANA EKRAN", false);
                break;
            case OyunDurumu.Bitti:
                Pencere(g, SolPencere);
                Ortala(g, "ÇARPTIN!", BuyukYazi, Brushes.Gold, orta, 66);
                if (isim.Length > 0) Ortala(g, isim, OrtaYazi, Brushes.White, orta, 135);
                Ortala(g, $"Puan: {o.Puan}    Etap: {o.Etap}", OrtaYazi, Brushes.White, orta, 172);
                Ortala(g, o.YeniRekor ? "YENİ REKOR!" : $"Rekor: {o.Rekor}", OrtaYazi, Brushes.Gold, orta, 208);
                Dugme(g, TekrarYeri, "YENİDEN OYNA", true);
                Dugme(g, AnaEkranYeri, "ANA EKRAN", false);
                RekorTablosu(g, rekorlar);
                break;
            case OyunDurumu.Oynuyor when o.EtapYazisiSuresi > 0 && o.KalpUyariAni < 0:
                int saydamlik = (int)(255 * Math.Min(1, o.EtapYazisiSuresi));
                using (var golge = new SolidBrush(Color.FromArgb(saydamlik, 60, 30, 100)))
                using (var firca = new SolidBrush(Color.FromArgb(saydamlik, Color.White)))
                {
                    Ortala(g, $"ETAP {o.Etap}", BuyukYazi, golge, Oyun.Genislik / 2 + 2, 82);
                    Ortala(g, $"ETAP {o.Etap}", BuyukYazi, firca, Oyun.Genislik / 2, 80);
                }
                break;
        }
    }

    private static void RekorTablosu(Graphics g, RekorListesi liste)
    {
        var rekorlar = liste.Kayitlar;
        Pencere(g, SagPencere);
        float orta = SagPencere.X + SagPencere.Width / 2;
        Ortala(g, "REKOR LİSTESİ", OrtaYazi, Brushes.Gold, orta, 64);
        if (rekorlar.Count == 0) Ortala(g, "Henüz kayıt yok", KucukYazi, Brushes.LightGray, orta, 110);

        for (int i = 0; i < rekorlar.Count; i++)
        {
            float y = 100 + i * 28;
            var firca = ReferenceEquals(rekorlar[i], liste.SonEklenen) ? Brushes.LightGreen : Brushes.White;
            g.DrawString($"{i + 1}.", KucukYazi, firca, SagPencere.X + 42, y, StringAlignment.Far);
            g.DrawString(rekorlar[i].Isim, KucukYazi, firca, SagPencere.X + 48, y);
            g.DrawString(rekorlar[i].Puan.ToString(), KucukYazi, firca, SagPencere.Right - 18, y, StringAlignment.Far);
        }
    }

    private static void Dugme(Graphics g, RectangleF yer, string yazi, bool ana)
    {
        using var zemin = new SolidBrush(ana ? Color.FromArgb(70, 160, 80) : Color.FromArgb(85, 90, 135));
        g.FillRoundRectangle(zemin, yer, 12);
        Ortala(g, yazi, DugmeYazi, Brushes.White, yer.X + yer.Width / 2, yer.Y + yer.Height / 2 - 17);
    }

    private static void Pencere(Graphics g, RectangleF yer)
    {
        using var zemin = new SolidBrush(Color.FromArgb(215, 35, 30, 60));
        g.FillRectangle(zemin, yer);
    }

    private static void Ortala(Graphics g, string yazi, Font font, Brush firca, float x, float y)
    {
        g.DrawString(yazi, font, firca, x, y, StringAlignment.Center);
    }
}

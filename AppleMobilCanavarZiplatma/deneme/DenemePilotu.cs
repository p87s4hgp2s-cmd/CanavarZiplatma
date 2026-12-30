#if DENEME
namespace CanavarZiplatma;

/// <summary>Denemede oyunu oynayan yapay oyuncu: zıplamanın tepesi engelin ortasına denk gelsin diye zıplar.</summary>
public static class DenemePilotu
{
    public static bool ZiplamaAni(Oyun o)
    {
        if (o.Durum != OyunDurumu.Oynuyor || o.Havada) return false;
        float yariZiplama = 960f / 2600 / Math.Max(1, o.Hiz / 6);
        foreach (var e in o.Engeller)
        {
            if (e is Kus { Yol: KusYolu.Yuksek } or Kalp { ZiplamakGerekir: false }) continue;
            float kalan = (e.X + e.Genislik / 2 - Oyun.CanavarX - Oyun.CanavarGenislik / 2) / (o.PikselHizi * e.HizCarpani);
            if (kalan > 0 && kalan <= yariZiplama) return true;
        }
        return false;
    }
}
#endif

using System.Text.Json;

namespace CanavarZiplatma;

public sealed record RekorKaydi(string Isim, int Puan);

/// <summary>İsim yazılarak oynanan oyunların en iyi 10 puanı, yüksekten düşüğe. Aynı isim birden çok kez yer alabilir.</summary>
public sealed class RekorListesi
{
    public const int EnCokKayit = 10;
    private static readonly JsonSerializerOptions Ayar = new() { WriteIndented = true };

    private readonly string _dosya;
    private List<RekorKaydi> _kayitlar = [];

    public RekorListesi(string dosya)
    {
        _dosya = dosya;
        try
        {
            var okunan = JsonSerializer.Deserialize<List<RekorKaydi>>(File.ReadAllText(dosya)) ?? [];
            _kayitlar = Sirala(okunan.Where(k => !string.IsNullOrWhiteSpace(k?.Isim)));
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException or JsonException)
        {
            // Dosya henüz yoksa ya da okunamıyorsa liste boş başlar.
        }
    }

    public IReadOnlyList<RekorKaydi> Kayitlar => _kayitlar;

    /// <summary>Son oyunun kaydı; ilk ona giremediyse ya da isimsizse boştur.</summary>
    public RekorKaydi? SonEklenen { get; private set; }

    public void Ekle(string isim, int puan)
    {
        SonEklenen = null;
        if (isim.Length == 0 || puan <= 0) return;
        var yeni = new RekorKaydi(isim, puan);
        _kayitlar = Sirala(_kayitlar.Append(yeni));
        if (!_kayitlar.Any(k => ReferenceEquals(k, yeni))) return;
        SonEklenen = yeni;
        try { File.WriteAllText(_dosya, JsonSerializer.Serialize(_kayitlar, Ayar)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { /* yazılamazsa oyun sürsün */ }
    }

    private static List<RekorKaydi> Sirala(IEnumerable<RekorKaydi> kayitlar) =>
        kayitlar.OrderByDescending(k => k.Puan).Take(EnCokKayit).ToList();
}

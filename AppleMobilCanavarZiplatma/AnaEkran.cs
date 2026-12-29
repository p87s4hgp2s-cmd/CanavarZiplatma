using CoreGraphics;
using Foundation;
using UIKit;

namespace CanavarZiplatma;

/// <summary>Oyun görünümü ile ana ekrandaki isim kutusunu barındırır.</summary>
public sealed class AnaEkran : UIViewController
{
    private const int EnUzunIsim = 14;
    private readonly UITextField _isim = new()
    {
        TextAlignment = UITextAlignment.Center,
        BackgroundColor = UIColor.White,
        TextColor = UIColor.Black,
        ReturnKeyType = UIReturnKeyType.Done,
        AutocapitalizationType = UITextAutocapitalizationType.Words,
        AutocorrectionType = UITextAutocorrectionType.No,
        SpellCheckingType = UITextSpellCheckingType.No,
        AccessibilityLabel = "Oyuncu adı"
    };

    public OyunGorunumu Oyun { get; } = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "..", "Library", "Application Support"));

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        View!.BackgroundColor = UIColor.Black;
        Oyun.Frame = View.Bounds;
        Oyun.AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight;
        View.AddSubview(Oyun);
        View.AddSubview(_isim);

        Oyun.IsimAl = () => (_isim.Text ?? "").Trim();
        Oyun.BosaDokunuldu += () => _isim.ResignFirstResponder();
        Oyun.AnaEkranDegisti += anaEkranda =>
        {
            if (!anaEkranda) _isim.ResignFirstResponder();
            _isim.Hidden = !anaEkranda;
        };
        _isim.ShouldReturn = kutu =>
        {
            kutu.ResignFirstResponder();
            return true;
        };
        // Yazım sırasında kesmek harf birleştirmeyi bozabildiği için fazlası yazıldıktan sonra kırpılır.
        _isim.EditingChanged += (_, _) =>
        {
            if (_isim.MarkedTextRange == null && _isim.Text is { Length: > EnUzunIsim } uzun) _isim.Text = uzun[..EnUzunIsim];
        };
    }

    public override void ViewDidLayoutSubviews()
    {
        base.ViewDidLayoutSubviews();
        var (oran, x, y) = Oyun.Olcek();
        if (oran <= 0) return;
        var yer = Cizer.IsimKutusuYeri;
        _isim.Frame = new CGRect(x + yer.X * oran, y + yer.Y * oran, yer.Width * oran, yer.Height * oran);
        _isim.Font = UIFont.SystemFontOfSize(24 * oran, UIFontWeight.Bold);
        Oyun.SetNeedsDisplay();
    }

    public override void ViewSafeAreaInsetsDidChange()
    {
        base.ViewSafeAreaInsetsDidChange();
        View!.SetNeedsLayout();
    }

    public override bool PrefersStatusBarHidden() => true;
    public override bool PrefersHomeIndicatorAutoHidden => true;
    // Hızlı dokunuşlar yanlışlıkla ana ekrana dönüş hareketi sayılmasın: ilk kaydırma yalnızca çubuğu gösterir.
    public override UIRectEdge PreferredScreenEdgesDeferringSystemGestures => UIRectEdge.All;
    public override UIInterfaceOrientationMask GetSupportedInterfaceOrientations() => UIInterfaceOrientationMask.Landscape;
}

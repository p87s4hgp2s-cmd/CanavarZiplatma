using CanavarZiplatma;
using Foundation;
using UIKit;

UIApplication.Main(args, null, typeof(Uygulama));

[Register("Uygulama")]
public sealed class Uygulama : UIApplicationDelegate
{
    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions) => true;
}

[Register("OyunSahnesi")]
public sealed class OyunSahnesi : UIResponder, IUIWindowSceneDelegate
{
    private AnaEkran? _ekran;

    [Export("window")]
    public UIWindow? Window { get; set; }

    [Export("scene:willConnectToSession:options:")]
    public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        if (scene is not UIWindowScene pencereSahnesi) return;
        _ekran = new AnaEkran();
        Window = new UIWindow(pencereSahnesi) { RootViewController = _ekran };
        Window.MakeKeyAndVisible();
    }

    [Export("sceneDidBecomeActive:")]
    public void DidBecomeActive(UIScene scene)
    {
        UIApplication.SharedApplication.IdleTimerDisabled = true; // oyun açıkken ekran kararmasın
        _ekran?.Oyun.Surdur();
    }

    [Export("sceneWillResignActive:")]
    public void WillResignActive(UIScene scene) => _ekran?.Oyun.Durdur();

    [Export("sceneDidEnterBackground:")]
    public void DidEnterBackground(UIScene scene) => _ekran?.Oyun.ArkaPlanaGecti();
}

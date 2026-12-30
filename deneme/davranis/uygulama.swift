// Yalnız simülatör denemesi. Kipler: web (her yön, tarayıcı gibi), ana (ana ekrana eklenmiş gibi: navigator.standalone), gercek (App Store kabuğunun ayarları: yalnız yatay, scrollEnabled=false, yakınlaştırma kapalı)
import UIKit
import WebKit
let kip = UserDefaults.standard.string(forKey: "kip") ?? "web"
final class Sayfa: UIViewController, UIScrollViewDelegate {
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { kip == "gercek" ? .landscape : .allButUpsideDown }
    override var prefersStatusBarHidden: Bool { true }
    override var prefersHomeIndicatorAutoHidden: Bool { false }
    override func viewDidLoad() {
        super.viewDidLoad(); view.backgroundColor = UIColor(red: 15/255, green: 28/255, blue: 34/255, alpha: 1)
        let c = WKWebViewConfiguration(); c.allowsInlineMediaPlayback = true
        if kip != "web" { c.userContentController.addUserScript(WKUserScript(source: "Object.defineProperty(navigator,'standalone',{get:function(){return true},configurable:true})", injectionTime: .atDocumentStart, forMainFrameOnly: true)) }
        let w = WKWebView(frame: view.bounds, configuration: c); w.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        w.isOpaque = false; w.backgroundColor = view.backgroundColor
        w.scrollView.contentInsetAdjustmentBehavior = .never
        if kip == "gercek" { w.scrollView.isScrollEnabled = false; w.scrollView.delegate = self }
        view.addSubview(w); w.load(URLRequest(url: URL(string: "http://localhost:8791/oyun.html?k=\(kip)")!))
    }
    func scrollViewWillBeginZooming(_ s: UIScrollView, with v: UIView?) { s.pinchGestureRecognizer?.isEnabled = false }
}
final class Uygulama: UIResponder, UIApplicationDelegate {
    var window: UIWindow?
    func application(_ a: UIApplication, didFinishLaunchingWithOptions o: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        window = UIWindow(frame: UIScreen.main.bounds); window?.rootViewController = Sayfa(); window?.makeKeyAndVisible(); return true
    }
}
UIApplicationMain(CommandLine.argc, CommandLine.unsafeArgv, nil, NSStringFromClass(Uygulama.self))

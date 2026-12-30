// Yalnız simülatör denemesi: oyunun sahte veriyle çalışan kopyasını tam ekran, yatay açar.
import UIKit
import WebKit
final class Sayfa: UIViewController {
    override var supportedInterfaceOrientations: UIInterfaceOrientationMask { .landscapeRight }
    override var prefersStatusBarHidden: Bool { true }
    override var prefersHomeIndicatorAutoHidden: Bool { true }
    override func viewDidLoad() {
        super.viewDidLoad(); view.backgroundColor = .black
        let c = WKWebViewConfiguration(); c.allowsInlineMediaPlayback = true
        let w = WKWebView(frame: view.bounds, configuration: c); w.autoresizingMask = [.flexibleWidth, .flexibleHeight]
        w.scrollView.contentInsetAdjustmentBehavior = .never; w.scrollView.bounces = false; view.addSubview(w)
        w.load(URLRequest(url: URL(string: "http://localhost:8791/oyun.html")!))
    }
}
final class Uygulama: UIResponder, UIApplicationDelegate {
    var window: UIWindow?
    func application(_ a: UIApplication, didFinishLaunchingWithOptions o: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        window = UIWindow(frame: UIScreen.main.bounds); window?.rootViewController = Sayfa(); window?.makeKeyAndVisible(); return true
    }
}
UIApplicationMain(CommandLine.argc, CommandLine.unsafeArgv, nil, NSStringFromClass(Uygulama.self))

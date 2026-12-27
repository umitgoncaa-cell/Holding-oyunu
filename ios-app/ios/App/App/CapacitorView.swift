import SwiftUI
import Capacitor
import StoreKit
import AuthenticationServices

public struct CapacitorView: UIViewControllerRepresentable {
    public func makeUIViewController(context: Context) -> CAPBridgeViewController {
        HoldingViewController()
    }

    public func updateUIViewController(_ vc: CAPBridgeViewController, context: Context) {}
}

class HoldingViewController: CAPBridgeViewController {
    override func capacitorDidLoad() {
        bridge?.registerPluginInstance(HoldingIOSPlugin())
    }
}

/// App Store satın alma, Apple ile giriş ve Google girişi için güvenli tarayıcı penceresi
@objc(HoldingIOSPlugin)
class HoldingIOSPlugin: CAPPlugin, CAPBridgedPlugin {
    let identifier = "HoldingIOSPlugin"
    let jsName = "HoldingIOS"
    let pluginMethods: [CAPPluginMethod] = [
        CAPPluginMethod(name: "products", returnType: CAPPluginReturnPromise),
        CAPPluginMethod(name: "purchase", returnType: CAPPluginReturnPromise),
        CAPPluginMethod(name: "pending", returnType: CAPPluginReturnPromise),
        CAPPluginMethod(name: "finish", returnType: CAPPluginReturnPromise),
        CAPPluginMethod(name: "appleSignIn", returnType: CAPPluginReturnPromise),
        CAPPluginMethod(name: "webAuth", returnType: CAPPluginReturnPromise)
    ]
    private var updates: Task<Void, Never>?
    private var appleCall: CAPPluginCall?
    private var webSession: ASWebAuthenticationSession?

    override func load() {
        // Uygulama dışında onaylanan (ör. aile onayı) alımlar: oyun açıkken web tarafına haber verilir
        updates = Task { [weak self] in
            for await _ in StoreKit.Transaction.updates { self?.notifyListeners("purchaseUpdated", data: [:]) }
        }
    }
    deinit { updates?.cancel() }

    @objc func products(_ call: CAPPluginCall) {
        let ids = call.getArray("ids", String.self) ?? []
        Task {
            do {
                let list = try await Product.products(for: ids)
                call.resolve(["products": list.map { p in
                    ["id": p.id, "price": NSDecimalNumber(decimal: p.price).stringValue, "currency": p.priceFormatStyle.currencyCode, "display": p.displayPrice]
                }])
            } catch { call.reject("Fiyatlar App Store'dan alınamadı: \(error.localizedDescription)") }
        }
    }

    @objc func purchase(_ call: CAPPluginCall) {
        guard let id = call.getString("id"), let acc = call.getString("account"), let uuid = UUID(uuidString: acc) else { call.reject("Geçersiz istek"); return }
        Task { @MainActor in
            do {
                guard let product = try await Product.products(for: [id]).first else { call.reject("Bu ürün App Store'da bulunamadı"); return }
                switch try await product.purchase(options: [.appAccountToken(uuid)]) {
                case .success(let result):
                    switch result {
                    case .verified: call.resolve(["state": "ok", "jws": result.jwsRepresentation])
                    case .unverified: call.reject("Satın alma App Store tarafından doğrulanamadı")
                    }
                case .userCancelled: call.resolve(["state": "cancel"])
                case .pending: call.resolve(["state": "pending"])
                @unknown default: call.reject("Satın alma tamamlanamadı")
                }
            } catch { call.reject("Satın alma tamamlanamadı: \(error.localizedDescription)") }
        }
    }

    /// Ödenmiş ama oyuna henüz işlenmemiş alımlar
    @objc func pending(_ call: CAPPluginCall) {
        Task {
            var items: [[String: Any]] = []
            for await r in StoreKit.Transaction.unfinished {
                if case .verified(let t) = r { items.append(["productId": t.productID, "jws": r.jwsRepresentation]) }
            }
            call.resolve(["items": items])
        }
    }

    /// Sunucu ödülü verdikten sonra çağrılır
    @objc func finish(_ call: CAPPluginCall) {
        let id = call.getString("transactionId") ?? ""
        Task {
            for await r in StoreKit.Transaction.unfinished {
                if case .verified(let t) = r, String(t.id) == id { await t.finish() }
            }
            call.resolve()
        }
    }

    @objc func appleSignIn(_ call: CAPPluginCall) {
        DispatchQueue.main.async {
            let req = ASAuthorizationAppleIDProvider().createRequest()
            req.requestedScopes = [.fullName, .email]
            req.nonce = call.getString("nonceHash")
            self.appleCall = call
            let c = ASAuthorizationController(authorizationRequests: [req])
            c.delegate = self
            c.presentationContextProvider = self
            c.performRequests()
        }
    }

    @objc func webAuth(_ call: CAPPluginCall) {
        guard let s = call.getString("url"), let url = URL(string: s), url.scheme == "https" else { call.reject("Geçersiz adres"); return }
        DispatchQueue.main.async {
            let ses = ASWebAuthenticationSession(url: url, callbackURLScheme: "holdingarenasi") { cb, err in
                self.webSession = nil
                if let cb = cb { call.resolve(["url": cb.absoluteString]); return }
                if let e = err as? ASWebAuthenticationSessionError, e.code == .canceledLogin { call.resolve(["cancel": true]); return }
                call.reject(err?.localizedDescription ?? "Giriş tamamlanamadı")
            }
            ses.presentationContextProvider = self
            self.webSession = ses
            if !ses.start() { self.webSession = nil; call.reject("Giriş penceresi açılamadı") }
        }
    }
}

extension HoldingIOSPlugin: ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding, ASWebAuthenticationPresentationContextProviding {
    private var anchor: ASPresentationAnchor { bridge?.webView?.window ?? ASPresentationAnchor() }
    func presentationAnchor(for controller: ASAuthorizationController) -> ASPresentationAnchor { anchor }
    func presentationAnchor(for session: ASWebAuthenticationSession) -> ASPresentationAnchor { anchor }

    func authorizationController(controller: ASAuthorizationController, didCompleteWithAuthorization authorization: ASAuthorization) {
        defer { appleCall = nil }
        guard let c = authorization.credential as? ASAuthorizationAppleIDCredential, let d = c.identityToken, let t = String(data: d, encoding: .utf8) else {
            appleCall?.reject("Apple kimliği alınamadı"); return
        }
        var out: [String: Any] = ["token": t]
        // Tek kullanımlık, 5 dakika geçerli: ileride hesap silinirken Apple yetkisini iptal etmek için sunucuda jetona çevrilir
        if let k = c.authorizationCode, let code = String(data: k, encoding: .utf8) { out["authorizationCode"] = code }
        appleCall?.resolve(out)
    }
    func authorizationController(controller: ASAuthorizationController, didCompleteWithError error: Error) {
        if let e = error as? ASAuthorizationError, e.code == .canceled { appleCall?.resolve(["cancel": true]) } else { appleCall?.reject("Apple ile giriş tamamlanamadı") }
        appleCall = nil
    }
}

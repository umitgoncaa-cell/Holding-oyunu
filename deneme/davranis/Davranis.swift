// Gerçek dokunma, döndürme, klavye ve arkaya alma XCUITest ile yapılır; sayfa ölçümleri kopru.js üzerinden okunur.
import XCTest
import ObjectiveC

final class Davranis: XCTestCase {
    let K = "/tmp/dvr"
    var D = "/tmp/dvr/sonuc"
    @MainActor var app: XCUIApplication!
    var kip = "web"
    var ox: CGFloat = 0, oy: CGFloat = 0
    static var no = 0, komut = 0
    static let baslangic = Date()

    override class func setUp() {
        super.setUp()
        // Oyunun bitmeyen canlandırmaları testin her dokunuşta bir dakika beklemesine yol açmasın
        if let c: AnyClass = NSClassFromString("XCUIApplicationProcess") {
            for ad in ["waitForQuiescenceIncludingAnimationsIdle:", "waitForQuiescenceIncludingAnimationsIdle:isPreEvent:"] {
                guard let m = class_getInstanceMethod(c, NSSelectorFromString(ad)) else { continue }
                if ad.hasSuffix("isPreEvent:") {
                    let b: @convention(block) (AnyObject, Bool, Bool) -> Bool = { _, _, _ in true }
                    method_setImplementation(m, imp_implementationWithBlock(b))
                } else {
                    let b: @convention(block) (AnyObject, Bool) -> Bool = { _, _ in true }
                    method_setImplementation(m, imp_implementationWithBlock(b))
                }
            }
        }
    }
    override func setUp() {
        super.setUp()
        continueAfterFailure = true
        D = ProcessInfo.processInfo.environment["SONUC"] ?? D
        try? FileManager.default.createDirectory(atPath: D, withIntermediateDirectories: true)
    }
    override func record(_ issue: XCTIssue) { kayit("TEST SORUNU", ["ne": String(issue.compactDescription.prefix(300))]) }

    // MARK: yardımcılar
    func uyu(_ s: Double) { Thread.sleep(forTimeInterval: s) }
    func kayit(_ ad: String, _ v: [String: Any]) { kayitV(ad, v) }
    func kayitV(_ ad: String, _ v: Any?) {
        var o: [String: Any] = ["adim": ad, "test": name, "sn": Int(Date().timeIntervalSince(Davranis.baslangic))]
        if let v = v { o["v"] = v }
        guard JSONSerialization.isValidJSONObject(o), let d = try? JSONSerialization.data(withJSONObject: o, options: [.sortedKeys]) else { print("KAYIT YAZILAMADI", ad); return }
        let yol = D + "/kayit.jsonl"
        if !FileManager.default.fileExists(atPath: yol) { FileManager.default.createFile(atPath: yol, contents: nil) }
        if let h = FileHandle(forWritingAtPath: yol) { h.seekToEndOfFile(); h.write(d); h.write("\n".data(using: .utf8)!); h.closeFile() }
        print("KAYIT", String(data: d, encoding: .utf8) ?? "")
    }
    @MainActor func resim(_ ad: String) {
        Davranis.no += 1
        let p = XCUIScreen.main.screenshot().pngRepresentation
        let yol = D + "/" + String(format: "%02d-", Davranis.no) + ad + ".png"
        if !FileManager.default.createFile(atPath: yol, contents: p) { print("RESIM YAZILAMADI", yol) }
    }
    @discardableResult func js(_ kod: String, _ sure: Double = 25) -> Any? {
        Davranis.komut += 1
        let ad = String(format: "%05d.json", Davranis.komut)
        let d = try! JSONSerialization.data(withJSONObject: ["k": kip, "kod": kod])
        try? d.write(to: URL(fileURLWithPath: K + "/komut/" + ad), options: .atomic)
        let son = Date().addingTimeInterval(sure)
        while Date() < son {
            if let c = FileManager.default.contents(atPath: K + "/cevap/" + ad) {
                let o = (try? JSONSerialization.jsonObject(with: c)) as? [String: Any]
                if let e = o?["e"] { kayit("JS HATASI", ["kod": String(kod.prefix(120)), "e": "\(e)"]) }
                return o?["v"]
            }
            uyu(0.05)
        }
        try? FileManager.default.removeItem(atPath: K + "/komut/" + ad)
        kayitV("SAYFA YANIT VERMEDI", String(kod.prefix(120)))
        return nil
    }
    @MainActor @discardableResult func durum(_ ad: String, _ ek: [String: Any] = [:]) -> [String: Any] {
        resim(ad)
        var o = (js("return __d.durum()") as? [String: Any]) ?? ["yanit": "yok"]
        for (k, v) in ek { o[k] = v }
        kayit(ad, o); return o
    }
    @MainActor func nokta(_ x: CGFloat, _ y: CGFloat) -> XCUICoordinate { app.coordinate(withNormalizedOffset: CGVector(dx: 0, dy: 0)).withOffset(CGVector(dx: x, dy: y)) }
    @MainActor func boy() -> CGSize { app.windows.firstMatch.exists ? app.windows.firstMatch.frame.size : app.frame.size }
    /// Sayfa pikseli ile ekran noktası arasındaki kaymayı gerçek bir dokunuşla bulur
    @MainActor @discardableResult func ayarla(_ ad: String) -> Bool {
        let b = boy(); let x = b.width * 0.5, y = b.height * 0.55
        js("return __d.perde()"); nokta(x, y).tap(); uyu(0.6)
        let r = js("return __d.perdeKalk()") as? [Double]
        if let r = r, r.count == 2 { ox = x - CGFloat(r[0]); oy = y - CGFloat(r[1]) }
        kayit("ayar " + ad, ["oldu": r != nil, "ox": Double(ox), "oy": Double(oy), "en": Double(b.width), "boy": Double(b.height)])
        return r != nil
    }
    @MainActor func yer(_ sec: String) -> CGRect? {
        guard let o = js("const e=\(sec);return e?__d.yer(e):null") as? [String: Any], let x = o["x"] as? Double, let y = o["y"] as? Double, let w = o["w"] as? Double, let h = o["h"] as? Double else { return nil }
        return CGRect(x: CGFloat(x) + ox, y: CGFloat(y) + oy, width: CGFloat(w), height: CGFloat(h))
    }
    @MainActor @discardableResult func dokun(_ sec: String) -> Bool {
        guard let r = yer(sec) else { kayitV("dokunulacak yer yok", sec); return false }
        nokta(r.midX, r.midY).tap(); return true
    }
    @MainActor func cevir(_ y: UIDeviceOrientation) { XCUIDevice.shared.orientation = y; uyu(3.5) }
    @MainActor func ac(_ k: String, _ y: UIDeviceOrientation) -> Bool {
        kip = k; XCUIDevice.shared.orientation = y; uyu(1)
        app = XCUIApplication(bundleIdentifier: "com.umitgonca.davranisdeneme"); app.terminate()
        app.launchArguments = ["-kip", k]; app.launch(); uyu(2)
        let h = js("return await __d.hazir()", 100); uyu(4)
        kayit("açılış " + k, ["hazir": h ?? "yok"]); return h != nil
    }
    /// Sekmeye gerçek dokunuş: oyun tepki veriyor mu
    @MainActor func sekmeDene(_ ad: String, _ tab: String) {
        js("__d.temiz();return 1"); uyu(0.4)
        dokun("__d.gor('#sidenav button[data-tab=\"\(tab)\"],#tabbar button[data-tab=\"\(tab)\"]')[0]"); uyu(2)
        let s = js("return __t.G.tab") as? String
        kayit("gerçek dokunma: " + ad, ["istenen": tab, "acilan": s ?? "yok", "oldu": s == tab])
    }
    @MainActor func klavyeKutusu() -> CGRect? {
        let k = app.keyboards.firstMatch
        guard k.exists else { return nil }
        return k.frame
    }
    @MainActor func klavyeTanitimiGec() {
        for s in ["Continue", "Devam"] { let b = app.buttons[s]; if b.exists && klavyeKutusu() != nil { b.tap(); uyu(1) } }
    }
    @MainActor func klavye(_ ad: String, _ sec: String) {
        let once = (js("return __d.durum()") as? [String: Any]) ?? [:]
        guard dokun(sec) else { return }
        uyu(2.5); klavyeTanitimiGec()
        let k = klavyeKutusu()
        var o = durum("klavye-" + ad)
        var alan = "bilinmiyor"
        if let r = yer(sec), let k = k {
            alan = r.minY >= -1 && r.maxY <= k.minY + 1 ? "tam" : (r.maxY <= 0 || r.minY >= k.minY ? "yok" : "kısmen")
            o["alanNokta"] = [Double(r.minX), Double(r.minY), Double(r.width), Double(r.height)]
        }
        kayit("klavye sonucu " + ad, ["klavye": k != nil, "klavyeUst": Double(k?.minY ?? -1), "klavyeBoy": Double(k?.height ?? 0), "alanGorunur": alan, "alan": o["alanNokta"] ?? "yok", "olcekOnce": once["olcek"] ?? "yok", "olcekSonra": o["olcek"] ?? "yok", "zoomOnce": once["zoom"] ?? "", "zoomSonra": o["zoom"] ?? ""])
        if k != nil { app.typeText("abc"); uyu(1); durum("yazi-" + ad) }
        // Kapatma: klavyenin Bitti düğmesi varsa gerçek dokunuş, yoksa sayfadan odak bırakılır
        var nasil = "taklit (odak sayfadan bırakıldı)"
        for s in ["Done", "Bitti", "done"] {
            let b = app.toolbars.buttons[s].exists ? app.toolbars.buttons[s] : app.buttons[s]
            if b.exists && b.isHittable { b.tap(); nasil = "gerçek (" + s + ")"; break }
        }
        uyu(0.8)
        if klavyeKutusu() != nil { js("document.activeElement&&document.activeElement.blur();return 1"); nasil = "taklit (odak sayfadan bırakıldı)" }
        uyu(2.2)
        let s = durum("klavye-kapandi-" + ad)
        kayit("klavye kapanışı " + ad, ["nasil": nasil, "klavyeVar": klavyeKutusu() != nil, "olcek": s["olcek"] ?? "yok", "kayma": s["kayma"] ?? "yok", "scrollOnce": once["scroll"] ?? "yok", "scrollSonra": s["scroll"] ?? "yok", "gorunen": s["gorunen"] ?? "yok", "pencere": s["pencere"] ?? "yok"])
        js("document.activeElement&&document.activeElement.blur();return 1")
    }
    @MainActor func yakinlasmayiGeriAl() {
        if let o = js("return visualViewport.scale") as? Double, o > 1.02 { app.pinch(withScale: 0.4, velocity: -2); uyu(1.5); kayitV("iki parmakla küçültme sonrası ölçek", js("return visualViewport.scale")) }
    }
    @MainActor func alanlar() {
        js("__d.temiz();__t.setTab('home');await __d.bekle(800);__d.temiz();__t.moreSheet();await __d.bekle(600);document.querySelector('[data-mi=\"9\"]').click();await __d.bekle(900);return 1")
        klavye("geri-bildirim", "__d.gor('textarea[name=msg]')[0]"); yakinlasmayiGeriAl()
        js("__d.temiz();__t.setTab('guild');await __d.bekle(1500);__d.temiz();return 1")
        klavye("ortaklik-sohbet", "__d.gor('input[name=body]')[0]"); yakinlasmayiGeriAl()
        js("__d.temiz();const G=__t.G;G.profile.cash=5e10;const pl=G.plots.find(x=>x.id==='pl_an_k')||G.plots[0];__t.PF.s=null;__t.pflowStart(pl);await __d.bekle(2500);const b=document.querySelector('#pfGo');if(b)b.click();await __d.bekle(1500);return !!b")
        klavye("proje-adi", "__d.gor('#pfNm')[0]"); yakinlasmayiGeriAl()
        js("__d.temiz();__t.showAuth();await __d.bekle(1000);const e=document.querySelector('#auth [data-amode=login]');if(e)e.click();await __d.bekle(900);return 1")
        klavye("giris-eposta", "__d.gor('#auth input[name=email]')[0]"); yakinlasmayiGeriAl()
    }
    @MainActor func dokunmaIsleri(_ ek: String) {
        js("__d.temiz();__t.setTab('home');await __d.bekle(1200);__d.temiz();scrollTo(0,0);return 1")
        let b = boy()
        // Parmakla kaydırma: sayfa gerçekten iniyor mu
        js("return __d.izle()")
        nokta(b.width * 0.55, b.height * 0.8).press(forDuration: 0.05, thenDragTo: nokta(b.width * 0.55, b.height * 0.25)); uyu(1.5)
        kayitV("parmakla kaydırma " + ek, js("const o=__d.izBitir();o.son=scrollY;o.boy=document.scrollingElement.scrollHeight;o.pencere=innerHeight;return o"))
        durum("kaydirma-" + ek)
        js("scrollTo(0,0);await __d.bekle(500);return __d.izle()")
        // Lastik etkisi: en üstteyken aşağı çekme
        nokta(b.width * 0.55, b.height * 0.3).press(forDuration: 0.05, thenDragTo: nokta(b.width * 0.55, b.height * 0.9)); uyu(1.5)
        kayitV("üstte aşağı çekme (lastik) " + ek, js("const o=__d.izBitir();o.son=scrollY;return o"))
        durum("lastik-" + ek)
        // Çift dokunma: düğme olmayan yerlerde
        for (ad, sec) in [("üst çubuk", "document.querySelector('.topbar')"), ("başlık yazısı", "__d.gor('#view h2,#view h3,#view b,#view p')[0]"), ("kart", "__d.gor('#view .card,#view .banner')[0]")] {
            js("return __d.izle()")
            if let r = yer(sec) { nokta(min(max(r.midX, 5), b.width - 5), min(max(r.midY, 5), b.height - 5)).doubleTap() }
            uyu(1.2)
            kayitV("çift dokunma " + ad + " " + ek, js("const o=__d.izBitir();return {olcekEnCok:o.olcek,olcekSon:visualViewport.scale,sekme:__t.G.tab}"))
            js("__d.temiz();if(__t.G.tab!=='home')__t.setTab('home');await __d.bekle(500);return 1")
        }
        js("return __d.izle()"); app.pinch(withScale: 2.2, velocity: 2); uyu(1.5)
        kayitV("iki parmakla büyütme " + ek, js("const o=__d.izBitir();return {olcekEnCok:o.olcek,olcekSon:visualViewport.scale}"))
        durum("buyutme-" + ek)
        yakinlasmayiGeriAl(); durum("kucultme-" + ek)
    }
    @MainActor func arkaya(_ ek: String) {
        js("__d.temiz();__t.setTab('land');await __d.bekle(1500);__d.temiz();return 1")
        let once = durum("arka-once-" + ek)
        let saat = js("return __d.ornek()")
        XCUIDevice.shared.press(.home); uyu(2)
        let a = XCUIApplication(bundleIdentifier: "com.apple.Preferences"); a.launch(); uyu(12); resim("arkada-" + ek)
        app.activate(); uyu(4)
        let s = durum("arka-sonra-" + ek)
        uyu(6)
        kayit("arkadan dönüş " + ek, ["yenidenYuklendi": "\(once["sid"] ?? "a")" != "\(s["sid"] ?? "b")", "sekmeOnce": once["sekme"] ?? "yok", "sekmeSonra": s["sekme"] ?? "yok", "saatOnce": saat ?? "yok", "saatSonra": js("return __d.ornek()") ?? "yok", "kare": js("let n=0,b=performance.now();await new Promise(r=>{const f=()=>{n++;performance.now()-b<1000?requestAnimationFrame(f):r()};requestAnimationFrame(f)});return n") ?? "yok", "olaylar": js("return __d.olay.filter(o=>/visib|page/.test(o.n)).slice(-6)") ?? "yok"])
        ayarla("arkadan sonra"); sekmeDene("arkadan dönünce", "projects")
    }

    // MARK: denemeler
    @MainActor func test1Safari() {
        kip = "safari"
        app = XCUIApplication(bundleIdentifier: "com.apple.mobilesafari")
        XCUIDevice.shared.orientation = .portrait; uyu(1)
        app.terminate(); app.launch(); uyu(4); resim("safari-ilk")
        let d = try! JSONSerialization.data(withJSONObject: ["ac": "http://localhost:8791/oyun.html?k=safari"])
        try? d.write(to: URL(fileURLWithPath: K + "/makine/1.json"), options: .atomic); uyu(6)
        _ = app.wait(for: .runningForeground, timeout: 20)
        for s in ["Open", "Aç", "Continue", "Not Now"] { let b = app.buttons[s]; if b.exists { b.tap(); uyu(1) } }
        let h = js("return await __d.hazir()", 110); uyu(4); kayit("safari açılış", ["hazir": h ?? "yok"])
        durum("safari-dik")
        ayarla("safari dik")
        dokun("document.querySelector('#rotateGo')"); uyu(1.5); durum("safari-dik-dugme", ["yazi": js("return document.querySelector('#rotateGate').innerText") ?? "yok"])
        cevir(.landscapeLeft); durum("safari-yatay-dogal")
        js("__d.temiz();return 1"); uyu(0.5); durum("safari-yatay-temiz")
        kayitV("safari tam ekran çubuğu", js("const b=document.querySelector('.iosbar');return {cubuk:b?__d.yer(b):null,ortulen:__d.ortulen(),menu:__d.gor('#sidenav button').map(e=>{const r=e.getBoundingClientRect();return [e.dataset.tab||'daha-fazla',Math.round(r.top),Math.round(r.bottom)]})}"))
        ayarla("safari yatay"); sekmeDene("safari, çubuk açıkken sıralama", "rank"); durum("safari-cubuk-siralama")
        js("const b=document.querySelector('.iosbar [data-ib=x]');return !!b"); dokun("document.querySelector('.iosbar [data-ib=x]')"); uyu(1); durum("safari-cubuk-kapandi")
        sekmeDene("safari", "projects"); durum("safari-projeler")
        sekmeDene("safari", "land"); durum("safari-arsa")
        dokunmaIsleri("safari")
        cevir(.portrait); durum("safari-yeniden-dik")
        cevir(.landscapeRight); js("__d.temiz();return 1"); uyu(0.5); durum("safari-ters-yatay")
        ayarla("safari ters yatay"); sekmeDene("safari ters yatay", "land")
        arkaya("safari")
        alanlar()
    }
    @MainActor func test2Web() {
        guard ac("web", .landscapeLeft) else { resim("web-acilmadi"); return }
        js("__d.temiz();return 1"); durum("web-yatay-1")
        cevir(.portrait); durum("web-dik")
        cevir(.landscapeLeft); durum("web-yatay-2")
        cevir(.portrait); cevir(.landscapeRight); js("__d.temiz();return 1"); durum("web-yatay-3-ters")
        ayarla("web"); sekmeDene("dönüş sonrası", "land"); durum("web-donus-arsa")
        dokunmaIsleri("web")
        arkaya("web")
        alanlar()
    }
    @MainActor func test3Gercek() {
        guard ac("gercek", .landscapeLeft) else { resim("gercek-acilmadi"); return }
        js("__d.temiz();return 1"); durum("gercek-yatay-1")
        cevir(.portrait); durum("gercek-dik-tutunca")
        cevir(.landscapeRight); durum("gercek-ters-yatay")
        ayarla("gercek"); sekmeDene("gercek", "land")
        dokunmaIsleri("gercek")
        arkaya("gercek")
        alanlar()
    }
    @MainActor func test4AnaEkran() {
        guard ac("ana", .portrait) else { resim("ana-acilmadi"); return }
        js("__d.temiz();return 1"); durum("ana-dik")
        ayarla("ana dik"); sekmeDene("ana dik", "land"); durum("ana-dik-arsa")
        cevir(.landscapeLeft); js("__d.temiz();return 1"); durum("ana-yatay")
        ayarla("ana yatay"); sekmeDene("ana yatay", "projects")
        cevir(.portrait); durum("ana-yeniden-dik")
        ayarla("ana yeniden dik")
        js("__d.temiz();__t.moreSheet();await __d.bekle(600);document.querySelector('[data-mi=\"9\"]').click();await __d.bekle(900);return 1")
        klavye("ana-dik", "__d.gor('textarea[name=msg]')[0]")
        // Uygulama yatayda açılıp ilk kez dike dönünce
        if ac("ana", .landscapeLeft) { js("__d.temiz();return 1"); durum("ana-yatay-acilis"); cevir(.portrait); js("__d.temiz();return 1"); durum("ana-ilk-dik"); kayitV("ana ilk dik gövde", js("const b=document.body.getBoundingClientRect();return [b.left,b.top,b.width,b.height]")) }
    }
}

import SwiftUI
import Capacitor

@main
struct CapacitorApp: App {
    @UIApplicationDelegateAdaptor(AppDelegate.self) var appDelegate

    var body: some Scene {
        WindowGroup {
            CapacitorView()
                // Oyun hazır olana kadar siyah boşluk yerine koyu zemin ve logo görünür
                .background {
                    ZStack {
                        Color(red: 15 / 255, green: 28 / 255, blue: 34 / 255)
                        // Boyut LaunchScreen.storyboard ile aynı: açılıştan oyuna geçerken logo büyüyüp küçülmez
                        Image("LaunchLogo").resizable().scaledToFit().frame(width: 154, height: 154)
                    }
                    .ignoresSafeArea()
                }
                .ignoresSafeArea()
                .onOpenURL { url in
                    SceneDelegateProxy.shared.handle(openURL: url)
                }
                .onContinueUserActivity(NSUserActivityTypeBrowsingWeb) { activity in
                    SceneDelegateProxy.shared.handle(userActivity: activity)
                }
        }
    }
}

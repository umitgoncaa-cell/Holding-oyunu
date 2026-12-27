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
                        Image("Splash").resizable().scaledToFill()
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

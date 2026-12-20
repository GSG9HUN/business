import SwiftUI
import Shared

@main
struct iOSApp: App {

    @MainActor
    init() {
        let keychain = KeychainStorage()
        //let playbackDisplay = PlaybackLiveActivityManager()

        MainViewControllerKt.initializeIos(
            keychain: keychain,
            playbackDisplay: "playbackDisplay"
        )

        PlaybackIntentHandler.execute = { guildId, action in
            try await MainViewControllerKt.performPlaybackAction(guildId: guildId, action: action)
        }
    }

    var body: some Scene {
        WindowGroup {
            ContentView().onOpenURL { url in handleDeepLink(url) }
        }
    }

    private func handleDeepLink(_ url: URL) {
        guard url.scheme == "myapp",
              url.host == "auth",
              let components = URLComponents(url: url, resolvingAgainstBaseURL: false),
              let ticket = components.queryItems?
                  .first(where: { $0.name == "ticket" })?
                  .value,
              !ticket.isEmpty
        else {
            return
        }

        MainViewControllerKt.handleAuthTicket(
            ticket: ticket
        )
    }
}
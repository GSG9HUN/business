import SwiftUI
import Shared

@main
struct iOSApp: App {
    var body: some Scene {
        WindowGroup {
            ContentView()
                .onOpenURL { url in
                    guard url.scheme == "myapp",
                          url.host == "auth",
                          let components = URLComponents(
                              url: url,
                              resolvingAgainstBaseURL: false
                          ),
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
    }
}
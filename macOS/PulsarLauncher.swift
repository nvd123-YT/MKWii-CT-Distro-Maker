import AppKit
import Foundation

@main
struct PulsarLauncher {
    static func main() {
        let application = NSApplication.shared
        application.setActivationPolicy(.accessory)

        let scriptURL = Bundle.main.bundleURL
            .appendingPathComponent("Contents/MacOS/launch-pulsar.sh")
        let process = Process()
        process.executableURL = URL(fileURLWithPath: "/bin/bash")
        process.arguments = [scriptURL.path]

        do {
            try process.run()
            process.waitUntilExit()
            exit(process.terminationStatus)
        } catch {
            let alert = NSAlert()
            alert.messageText = "Pulsar Pack Creator could not start"
            alert.informativeText = error.localizedDescription
            alert.alertStyle = .critical
            alert.runModal()
            exit(1)
        }
    }
}

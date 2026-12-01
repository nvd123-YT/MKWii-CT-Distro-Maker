# Pulsar Pack Creator for macOS (Wine compatibility build)

This packaging path keeps the existing Windows/WPF Pulsar Pack Creator intact and places it inside a self-contained macOS `.app` with Wine Staging. It is a compatibility build, not a native WPF port.

## What the DMG bundles

- The fork's published `Pulsar Pack Creator.exe` (currently 2.0.1).
- Wine Staging 11.21 for macOS (Intel x86_64 build).
- The Microsoft Windows Desktop Runtime 7.0.20 installer required by this framework-dependent `.NET 7.0-windows` application.
- Pulsar's Wiimm tools and Cygwin dependencies, already embedded by the Windows creator as resources. The application extracts and launches those Windows tools inside the same Wine prefix.

No Homebrew, separate Wine installation, or terminal setup is intended.

## Apple Silicon

The bundled Wine package is x86_64. On Apple Silicon it runs through Apple's Rosetta 2 translation. Rosetta is an Apple system component and cannot be included in this DMG; it must already be available on the Mac. Intel Macs run the same Wine build natively.

## First launch and files

On first launch, the app creates a private 64-bit Wine prefix under:

`~/Library/Application Support/Pulsar Pack Creator/WinePrefix`

It silently installs the bundled Windows Desktop Runtime into that prefix, then starts Pulsar. The writable Pulsar workspace is:

`~/Documents/Pulsar Pack Creator`

Put custom `.szs` tracks and other input files in that workspace's `input` folders. The creator writes its `output` and temporary files there. Your input/output data is not stored inside the read-only application bundle.

Launcher diagnostics are written to:

`~/Library/Logs/Pulsar Pack Creator/launcher.log`

The built-in Pulsar auto-updater uses Windows PowerShell to replace the running EXE, so leave Auto Update disabled and install newer Mac builds from a newer DMG instead.

## Current limitations and validation

Wine is not Windows, and the original WPF application has not been rewritten. This build must be validated against the creator's main workflows on real macOS hardware, especially WPF rendering, drag-and-drop, file dialogs, custom cup image conversion, and full-pack creation. The CI job validates the bundled Wine runtime, initializes a clean prefix, installs the required Windows Desktop Runtime, and creates/verifies the DMG; that is not a substitute for end-to-end testing of every Pulsar feature.

The first public build is unsigned and not notarized because this repository has no Apple Developer ID credentials. macOS may require Control-click > Open on the app the first time, or approval in Privacy & Security.

## Third-party components

- Wine Staging 11.21: https://github.com/Gcenx/macOS_Wine_builds/releases/tag/11.21
- Wine source and licensing: https://www.winehq.org/
- Microsoft Windows Desktop Runtime 7.0.20: https://dotnet.microsoft.com/en-us/download/dotnet/7.0
- Wiimm SZS tools (embedded Windows binaries): https://szs.wiimm.de/

Keep the upstream license and copyright notices shipped inside the Wine bundle and retain this attribution when redistributing the DMG.

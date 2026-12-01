# Pulsar Pack Creator — native macOS port

This branch is the native rewrite of the original Windows/WPF creator. It does not use Wine, Windows executables, or Rosetta.

## Architecture

- Avalonia 12 desktop UI using its native Objective-C++ macOS backend.
- .NET 10, self-contained osx-arm64 application.
- Wiimm SZS tools (wszst, wimgt, wbmgt) compiled from source for ARM64 and bundled in the app.
- Pulsar's original binary structures, big-endian IO, resource files and config importer are reused.
- The original pack builder is ported to use native Wiimm tools and SkiaSharp for image resizing.
- User data stays outside the read-only app bundle at ~/Documents/Pulsar Pack Creator.

## Build

The GitHub Actions workflow builds the app and DMG on an Apple Silicon macos-26 runner. It installs libpng, compiles Wiimm SZS Tools from source, publishes the .NET application self-contained, then assembles and verifies the DMG.

For local builds on Apple Silicon:

1. Install .NET 10 and Xcode Command Line Tools.
2. Install Homebrew libpng (or provide compatible libpng headers and library paths).
3. Clone https://github.com/Wiimm/wiimms-szs-tools.
4. Build wszst, wimgt, and wbmgt from its project directory.
5. Run macOS-native/build-dmg.sh with SZS_PROJECT_DIR pointing at that directory.

## Compatibility status

This is an active native port, not yet feature-complete. The first UI pass includes cup/track editing, main track slots, music slots, core distribution options, ghost filename fields, config importing, and build action wiring. Variants, all-track ghost editing, mass import, crash-file analysis, and the remaining original utility windows still need to be ported. The pack builder and config importer are reused, but full end-to-end build tests against a real set of tracks and custom icons are still required before a release should be considered ready.

## Third-party licensing

Wiimm SZS Tools is distributed under GPL-2.0; its source and license are available at https://github.com/Wiimm/wiimms-szs-tools. The app bundle includes the license text. Avalonia and SkiaSharp are distributed under their respective upstream licenses.

# Orbit Deck · identity 1.0
Approved monogram traced as shared geometry; optical gradient app icon and monochrome menu PDF (18 pt). The menu icon uses AppKit template rendering and falls back to the old SF Symbol if the resource is absent. Android uses native adaptive icon masking; Mac generates the ICNS at build time.

Visible brand changes only. Preserve net.oxog.phonebox.deskpanel, net.oxog.phonebox.agent, PhoneBoxAgent, PhoneBox.app physical path, signing identity, config directory, updater filenames and protocol. Existing Liquid Glass PR is independent; do not change its head or release gate.

Proof: SVGs rendered locally and monochrome checked at 16/18/22/32 px. Native Android and macOS package builds and physical menu rendering remain required before release. Upstream name remains in technical identifiers and some legacy help/translation strings.


Adaptive icon revision: approved geometry unchanged. The app-icon SVG and compatibility ICNS have alpha; the Apple .icon source separates the foreground from system-rendered backgrounds and is compiled before signing when actool supports it. The favicon is a transparent SVG with light/dark contrast. Android 13+ adds a monochrome layer; older adaptive launchers retain their existing background for compatibility. Physical appearance and catalog compilation require Mac CI/device proof.

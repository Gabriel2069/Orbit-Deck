# Orbit Desk 0.3 · Mac profiles and visual system

## Live profiles
- Desk: upstream 1 s system and 2 s process cadence, GPU and temperatures as upstream.
- Eco: 5 s system sampling, 10 s process sampling on demand, 1 s process idle wake check, GPU sampling disabled, SMC sampling suspended unless a CPU temperature rule is enabled. Enabled CPU load rules retain 1 s readings. Other integrations, the network listener, media, charging and security behavior remain intact. Missing GPU/temperature readings are not fabricated. A restart is required and performed by the Mac menu on switching.
- Gaming: a graceful Quit from the Mac menu, not a resident background service or a device-wide macOS gaming switch. Reopen PhoneBox.app to resume the last Desk/Eco choice. When the agent is off the Galaxy may use offline widgets (select its standalone clock page before quitting). A separately installed launchd-managed agent is not covered by the menu behavior; verify it is not present. No remote shutdown route added.

Preferences live next to config.json in orbit-power-mode; missing or invalid contents select Desk. No migration of existing settings. Mac agent and Android APK require separate builds for this revision.

## Visual direction
Scope refinements to Orbit pages in the default theme. Weather blue, media graphite, Bambu mineral green, copper rest and ivory analog dial. Keep explicit tile options and upstream theme contracts; retain localized title casing, clock-colon timing, offline overlays, layout, touch semantics, reduced-motion and e-ink behavior. Use CSS gradients rather than animated live blur on tiles.

## Acceptance gates (not yet verified)
- All CI checks, including browser suite and macOS arm64 build; no bypass.
- Test on actual Mac: menu Desk > Eco > Desk, automatic restart, retained settings and paired reconnect. Confirm sampling cadence and temperature-rule override; check Activity Monitor CPU and memory under same workload in both modes. Gaming: verify process and listening sockets disappear; open app again and verify reconnection.
- Test A10s in landscape: 7 pages, clear text, widget controls, no overflow; offline clock while Mac is off; preferences/shadow overrides, e-ink/reduced motion.
- No signed release or user installation before gates pass. The existing local activator pins an earlier PR SHA and is intentionally obsolete for this revision. Reissue after validation; do not bypass it.

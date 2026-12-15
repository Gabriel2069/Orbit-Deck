# Orbit Link · experimental panel-only preview
Base: a511f45e830699b0722a4ca19298475097f0e12b. Separate branch pending real macOS and Galaxy validation.
- Phone explicitly starts a request from All pages. Local settings approves the matching code and left/right position. Default off; no persistence. Session expires after 30 minutes and a five-second missed lease. Escape, Mac modifier shortcuts, phone pause/resize, local stop or session lock end control. One receiver, TLS paired route plus random session secret in dedicated header; no keystroke logs, storage, or shared push stream.
- Only panel clicks, vertical scroll and eligible text fields. No OS-wide Android input, clipboard change, dragging, or shortcut forwarding. No streaming video. Cursor uses static SVG. Bounded 128-frame queue, adjacent motion coalesced, at most ~30 batches/s active, ~1 poll/s idle after consent. No input tap or polling when off.
- Required proof: compile / unit and browser checks; real Mac permissions, multi-display edge, lock, reconnect, network loss, keyboard focus and Portuguese input, hit testing, idle/active CPU and memory on Galaxy and Mac. Do not release to stable until tested.

## Central controls
The existing Galaxy All pages overview contains a full-width Orbit Link switch with off, connecting, pending, ready and active states. The status pill and the switch stop the same session. The native Orbit Deck menu bar shows the matching approval code, left/right approval choices, state and a stop action. No settings browser is needed for ordinary operation. A session still starts with a deliberate Galaxy request; the Mac menu never enables capture without that request. No new native helper, service or recurring polling while disabled. Browser tests and native device verification remain pending.

## Final integration corrections
Run 49072565574: Android and macOS passed; 2003 browser tests passed, two failed (settings translations and browser-only native stub). Removed redundant browser settings controls and local HTTP approval endpoints; native Mac menu is the only approval route. Gate actual Android asset origin, not just the presence of a stub bridge. Retest required; no physical sign-off yet.

## Integration 0.11.7
Integrated as an explicitly opt-in experimental preview at the user's request; not a validated Universal Control replacement. Preserve 0.11.6 UI and adaptive icon. Prior preview browser and Android jobs succeeded; Mac job was cancelled. Focused browser/edge checks, signed packaging and real device review remain distinct.

## 0.11.17 · Native approval dialog
Explicit menu action `Orbit Link…` opens a local AppKit confirmation after menu tracking. The displayed request code is captured and must still match on approval; Cancel is first and no side is selected by default. Shows concrete rejection/startup diagnostics; state is starting until the tap is confirmed enabled and safety checks pass. No HTTP approval route, automatic approval, new permissions, wider input scope, or persistent secret. Old 0.11.16 Android remains protocol compatible (brief starting state); new APK labels it. Native signing and physical validation remain required. Prior 0.11.16 was Android-only because Mac runners cancelled before starting; avoid paid runner.

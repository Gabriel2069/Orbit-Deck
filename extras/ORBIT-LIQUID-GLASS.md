# Orbit Midnight · Liquid Glass
Base: 1f216688db9e26e085c9988d071e6c7522682b5b. Explicit theme under Display > Theme. No preset import or forced migration. Existing page IDs, widgets, grid, wallpapers and settings preserved. Legacy theme retained. Panel draws glass and local motion, with native scrolling, depth, overview entrance, hover, press and a transient toast blur. Respect reduced motion/e-ink, explicit appearance overrides. Avoid full-card live blur: upstream recorded 93 ms/frame with blur vs 15 ms without on Helio P35. Eco: 5 s while read, 15 s when idle, 1 s with enabled CPU or temperature rules; clear idle process caches. Reconnection may show a stale sample until the next interval. Actual savings and fluidity require hardware measurement. Tests added but no signed release until checks pass. No paid services.

Optical feedback uses a delegated, passive pointer listener and one requestAnimationFrame per active pointer update, with no network traffic or idle animation. Eco rechecks demand and enabled rules at one-second intervals without taking a sample until due; reconnecting can shorten the idle wait. A real device test is still required.

## Visual refinement v0.6
- Global wallpaper is sampled once on the Galaxy (12×8 canvas); only a bounded local colour variable is derived, no upload or additional requests.
- Display controls: reflection intensity (0–100), optical/focused live blur, fluid/subtle/off motion. Default optical; optional live blur limited to the interacting card. Existing widget fill and font override remain.
- New smoked-glass process sheet, navigation capsule, depth entrance, sliders and gauge timing; no delayed security decisions or background animation. Reduced motion/e-ink retained.
- Mac state frame reuses config, audio and effective media lookup within one frame. Stream timing, keepalive, security and action delivery unchanged. Savings not measured.
- Config and browser regression tests added. Real hardware performance/appearance and signed update remain acceptance gates.

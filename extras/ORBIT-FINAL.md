# Orbit Deck · final optical finish

Base: a511f45e830699b0722a4ca19298475097f0e12b. Preserve page grids, saved settings, signing identity, native controls and power modes. Final surface consistency across Settings light/dark, notification and session panels, page navigation overlays and overview buttons. Static gradient and opaque surfaces; no new polling, animation loop, packages or live blur; reduced motion preserved. No claims of visual inspection or physical validation on this revision.

Prior main build 49070485623 passed all jobs. Release 49070611548 failed only Android dependency fetch (5 Robolectric tests, not application assertion failures); applied the same canonical Maven endpoint and bounded fetch retry to full CI. No tests removed or skipped. GitHub Pages deploy 404: external repo configuration, irrelevant to signed desktop/phone release, left unchanged.

Orbit Link remains a separate draft pending complete CI and physical validation. Stable release must use a green run for identical source. Version 0.11.5 / 80 reserved for this final polish unless already published; check release metadata before packaging.

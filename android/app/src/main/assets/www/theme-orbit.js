// Event-driven optical feedback. No network calls, idle frame loop, global pointer capture, or widget mutations.
let enabled = false, lit = null, pending = null, raf = 0;
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
const cardSelector = '.page .w.card:is([data-widget-surface="glass"],:not([data-widget-surface])):not(.w-shortcuts,.w-processes,.w-quotas,.w-note,.w-image,.w-discord-bar,.bare-html)';
function clear() {
  if (raf) cancelAnimationFrame(raf);
  raf = 0; pending = null;
  if (lit) {
    lit.classList.remove('orbit-lit');
    lit = null;
  }
}
function allowed() { return enabled && !reduce.matches && !document.body.classList.contains('e-ink') && !document.hidden; }
function point(event) {
  if (!allowed()) return clear();
  const card = event.target instanceof Element ? event.target.closest(cardSelector) : null;
  if (!card) return clear();
  pending = { card, x: event.clientX, y: event.clientY };
  if (!raf) raf = requestAnimationFrame(draw);
}
function draw() {
  raf = 0;
  const p = pending; pending = null;
  if (!p || !allowed() || !p.card.isConnected) return clear();
  if (lit && lit !== p.card) lit.classList.remove('orbit-lit');
  lit = p.card;
  const r = lit.getBoundingClientRect();
  if (!r.width || !r.height) return clear();
  const pct = (v, origin, span) => Math.max(0, Math.min(100, (v-origin)/span*100)).toFixed(1) + '%';
  lit.style.setProperty('--orbit-light-x', pct(p.x, r.left, r.width));
  lit.style.setProperty('--orbit-light-y', pct(p.y, r.top, r.height));
  lit.classList.add('orbit-lit');
}
function hover(e) { if (e.pointerType === 'mouse' && e.buttons === 0) point(e); }
function end(e) { if (e.pointerType !== 'mouse' || e.type === 'pointercancel') clear(); }
function leave(e) { if (!e.relatedTarget) clear(); }
const bindings = [['pointerdown',point],['pointermove',hover],['pointerup',end],['pointercancel',end],['pointerout',leave],['visibilitychange',clear]];
export function orbitMotion(on) {
  if (enabled === on) return;
  enabled = on;
  for (const [name,fn] of bindings) {
    if (on) document.addEventListener(name,fn,{passive:true});
    else document.removeEventListener(name,fn);
  }
  if (!on) clear();
}

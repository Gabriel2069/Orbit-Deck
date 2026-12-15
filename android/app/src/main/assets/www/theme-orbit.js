// Event-driven optical feedback. No network calls, idle frame loop, global pointer capture, or widget mutations.
let enabled = false, lit = null, pending = null, raf = 0;
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
const cardSelector = '.page .w.card:is([data-widget-surface="glass"],:not([data-widget-surface])):not(.w-shortcuts,.w-processes,.w-quotas,.w-note,.w-image,.w-discord-bar,.bare-html)';
function clear() {
  if (raf) cancelAnimationFrame(raf);
  raf = 0; pending = null;
  if (lit) {
    lit.classList.remove('orbit-lit', 'orbit-pointer-mouse');
    lit = null;
  }
}
function allowed() { return enabled && !reduce.matches && !document.body.classList.contains('e-ink') && !document.hidden; }
function point(event) {
  // Finger and pen input must never pay for optical hit testing or layout reads.
  // Keep the static glass surface and the controls' existing CSS press feedback.
  if (event.pointerType !== 'mouse') return clear();
  if (!allowed()) return clear();
  const card = event.target instanceof Element ? event.target.closest(cardSelector) : null;
  if (!card) return clear();
  // Only a real mouse drives the moving optical layer; touch stays on the static surface.
  pending = { card, x: event.clientX, y: event.clientY, mouse: event.pointerType === 'mouse' };
  if (!raf) raf = requestAnimationFrame(draw);
}
function draw() {
  raf = 0;
  const p = pending; pending = null;
  if (!p || !allowed() || !p.card.isConnected) return clear();
  if (lit && lit !== p.card) lit.classList.remove('orbit-lit', 'orbit-pointer-mouse');
  lit = p.card;
  lit.classList.toggle('orbit-pointer-mouse', p.mouse);
  const r = lit.getBoundingClientRect();
  if (!r.width || !r.height) return clear();
  const pct = (v, origin, span) => Math.max(0, Math.min(100, (v-origin)/span*100)).toFixed(1) + '%';
  lit.style.setProperty('--orbit-light-x', pct(p.x, r.left, r.width));
  lit.style.setProperty('--orbit-light-y', pct(p.y, r.top, r.height));
  lit.classList.add('orbit-lit');
}
function hover(e) { if (e.pointerType === 'mouse' && e.buttons === 0) point(e); }
function end(e) { if (e.pointerType !== 'mouse' || e.type === 'pointercancel') clear(); }
function leave(e) {
  if (lit && (!(e.relatedTarget instanceof Node) || !lit.contains(e.relatedTarget))) clear();
}
const bindings = [['pointerdown',point],['pointermove',hover],['pointerup',end],['pointercancel',end],['pointerout',leave],['visibilitychange',clear],['scroll',clear]];
export function orbitMotion(on) {
  if (enabled === on) return;
  enabled = on;
  for (const [name,fn] of bindings) {
    if (on) document.addEventListener(name,fn,{passive:true,capture:name==='scroll'});
    else document.removeEventListener(name,fn,name==='scroll');
  }
  if (!on) clear();
}

/** Sample an already decoded wallpaper once. Never sends image pixels or a derived colour to the computer.
 * Bounded saturation/luminance keeps the Midnight identity and text contrast even with a bright wallpaper. */
export function orbitTintFromPixels(data) {
  let r=0,g=0,b=0,weight=0;
  for(let i=0;i+3<data.length;i+=4){
    if(data[i+3]<128) continue;
    const max=Math.max(data[i],data[i+1],data[i+2]),min=Math.min(data[i],data[i+1],data[i+2]);
    const w=(.25+(max-min)/255)*(.25+max/255);
    r+=data[i]*w;g+=data[i+1]*w;b+=data[i+2]*w;weight+=w;
  }
  if(!weight) return null;
  return [r/weight,g/weight,b/weight].map((v,i)=>Math.round([92,126,180][i]*.65+v*.35)).join(', ');
}
export function orbitWallpaperTint(img) {
  const root=document.documentElement;
  if(!img){root.style.removeProperty('--orbit-wallpaper-rgb');return;}
  try{
    const c=document.createElement('canvas'); c.width=12;c.height=8;
    const ctx=c.getContext('2d',{willReadFrequently:true});
    ctx.drawImage(img,0,0,12,8);
    const color=orbitTintFromPixels(ctx.getImageData(0,0,12,8).data);
    if(color) root.style.setProperty('--orbit-wallpaper-rgb',color);
    else root.style.removeProperty('--orbit-wallpaper-rgb');
  }catch(_){root.style.removeProperty('--orbit-wallpaper-rgb');}
}

// One explicit phone-side session; no storage, global key listeners, animation loop or requests when off.
export function installOrbitLink({native, headers, icon, toast, idle}) {
  if (!native || window.top !== window) return {stop() {}};
  let secret = null, generation = 0, down = null, controller = null;
  const button = document.createElement('button');
  button.id = 'orbitLinkToggle'; button.className = 'ov-pc orbit-link-control'; button.type = 'button';
  button.setAttribute('role','switch'); button.setAttribute('aria-checked','false');
  const symbol = document.createElement('span'); symbol.className = 'ol-symbol'; symbol.setAttribute('aria-hidden','true');
  symbol.innerHTML = '<svg viewBox="0 0 100 100" aria-hidden="true"><g transform="rotate(180 50 50)"><g transform="translate(2 2) scale(4)" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0 .9-5.8 M17.47 2.93a5 5 0 0 0-4 .54l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></g></g></svg>';
  const copy = document.createElement('span'); copy.className='ol-copy';
  const name = document.createElement('b'); name.textContent='Orbit Link';
  const status = document.createElement('small'); status.setAttribute('aria-live','polite');
  copy.append(name,status);
  const toggle = document.createElement('span'); toggle.className='ol-switch'; toggle.setAttribute('aria-hidden','true');
  button.append(symbol,copy,toggle);
  document.querySelector('.ov-head')?.after(button);
  const badge = document.createElement('div'); badge.id = 'orbitLinkIndicator'; badge.hidden = true;
  const label = document.createElement('span'); label.setAttribute('role','status');
  const end = document.createElement('button'); end.type = 'button'; end.textContent = 'End';
  badge.append(label,end); document.body.append(badge);
  const cursor = document.createElement('div'); cursor.id = 'orbitLinkCursor'; cursor.hidden = true;
  cursor.setAttribute('aria-hidden','true');
  cursor.innerHTML = '<svg viewBox="0 0 20 24" xmlns="http://www.w3.org/2000/svg"><path d="M2 1 18 15 11 16 14 22 10 24 7 17 2 21Z" fill="white" stroke="#101925" stroke-width="1.3" stroke-linejoin="round"/></svg>';
  document.body.append(cursor);
  async function request(path,method='GET',key=null,signal=undefined) {
    const h = {...headers,'X-PhoneBox-Timeout':'5000'};
    if (key) h['X-Orbit-Link'] = key;
    const response = await fetch('/agent/api/orbit-link/'+path,{method,headers:h,cache:'no-store',signal});
    if (!response.ok) throw new Error('Orbit Link unavailable');
    return path === 'end' ? null : response.json();
  }
  function setState(state, code) {
    const info = orbitLinkState(state,code);
    button.dataset.state=state;
    button.setAttribute('aria-checked', String(info.on));
    status.textContent=info.detail;
    badge.hidden=!info.on || state==='connecting';
    label.textContent=info.indicator;
  }
  setState('off');
  function resetPointer() { cursor.hidden = true; down = null; }
  function stop() {
    generation++; controller?.abort(); controller = null;
    const key = secret; secret = null; resetPointer(); badge.hidden = true;
    setState('off');
    if (key) request('end','POST',key).catch(()=>{});
  }
  end.onclick = stop;
  document.addEventListener('visibilitychange',()=>{ if(document.hidden) stop(); });
  window.addEventListener('pagehide',stop);
  window.addEventListener('resize',stop);
  button.onclick = async e => {
    e.stopPropagation(); if(secret || controller) { stop(); return; }
    const id = ++generation;
    setState('connecting');
    controller = new AbortController();
    const signal = controller.signal;
    try {
      const r = await request('request?width='+Math.round(innerWidth)+'&height='+Math.round(innerHeight),'POST',null,signal);
      if(id!==generation) return;
      secret = r.secret;
      setState('pending',r.code);
      while(id===generation && !idle()) {
        const packet = await request('poll','GET',secret,signal);
        if(id!==generation) return;
        if(packet.state==='off') break;
        setState(packet.state,r.code);
        if(packet.state!=='active') resetPointer();
        for(const ev of packet.events || []) handle(ev);
      }
    } catch (_) { if(id===generation) toast('Orbit Link disconnected','warn'); }
    finally { if(id===generation) stop(); }
  };
  function handle(ev) {
    if(ev.kind==='leave') { resetPointer(); return; }
    if(ev.kind==='key') { applyOrbitKey(document.activeElement,ev.text,ev.key); return; }
    const x = Math.max(0,Math.min(innerWidth-1,ev.x)), y=Math.max(0,Math.min(innerHeight-1,ev.y));
    if(!Number.isFinite(x)||!Number.isFinite(y)) return;
    cursor.hidden=false; cursor.style.transform='translate3d('+x+'px,'+y+'px,0)';
    const target = document.elementFromPoint(x,y);
    if(!target || target.tagName==='IFRAME') return;
    if(ev.kind==='down') { down=target; }
    if(ev.kind==='up') {
      const start=down; down=null;
      if(start && (start===target || start.contains(target) || target.contains(start))) {
        const el=target.closest('input,textarea,select,button,a,[role="button"]') || target;
        if(el.matches('input[type="password"],input[autocomplete*="password"]')) return;
        if(el.matches('input,textarea,select,button,a,[tabindex]')) el.focus({preventScroll:true});
        el.click();
      }
    }
    if(ev.kind==='scroll') {
      let el=target;
      while(el && el!==document.body) {
        if(el.scrollHeight>el.clientHeight+1 && /auto|scroll/.test(getComputedStyle(el).overflowY)) { el.scrollTop+=ev.dy; return; }
        el=el.parentElement;
      }
    }
  }
  return {stop};
}
// The same state text drives both the Control Center switch and its compact indicator.
export function orbitLinkState(state,code='') {
  switch(state) {
    case 'connecting': return {on:true, detail:'Connecting…', indicator:'Orbit Link · Connecting'};
    case 'pending': return {on:true, detail:'Abra Orbit Link… no Mac · '+code, indicator:'Confirme '+code+' no Mac'};
    case 'starting': return {on:true, detail:'Iniciando no Mac…', indicator:'Orbit Link · Iniciando'};
    case 'armed': return {on:true, detail:'Ready · move across edge', indicator:'Orbit Link · Ready'};
    case 'active': return {on:true, detail:'Controlling this panel', indicator:'Orbit Link · Active'};
    default: return {on:false, detail:'Off · share mouse & keyboard', indicator:''};
  }
}
// Input only in focused, non-password panel fields. No key injection into other apps or frames.
export function applyOrbitKey(el,text,key) {
  if(!el || el.disabled || el.readOnly || !el.matches('input:not([type]),input[type="text"],input[type="search"],input[type="number"],textarea') || /password|one-time-code/i.test(el.autocomplete || '')) return false;
  if(key===36) { el.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',bubbles:true,cancelable:true})); return true; }
  if(key===48) { el.blur(); return true; }
  let start=el.selectionStart, end=el.selectionEnd;
  if(start===null || end===null) { if(key===51) el.value=el.value.slice(0,-1); else if(text) el.value+=text; else return false; }
  else {
    if(key===123 || key===124) { const at=Math.max(0,Math.min(el.value.length,key===123?start-1:end+1)); el.setSelectionRange(at,at); return true; }
    if(key===51) { if(start===end) start=Math.max(0,start-1); text=''; }
    else if(!text || /[\u0000-\u001f\u007f]/.test(text)) return false;
    el.setRangeText(text,start,end,'end');
  }
  el.dispatchEvent(new Event('input',{bubbles:true})); return true;
}

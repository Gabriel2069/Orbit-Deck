const { test, expect } = require('@playwright/test');
const pages=[{id:'user-custom',title:'Personal',widgets:[{id:'user-cpu',type:'stat',x:0,y:0,w:4,h:3,options:{metric:'cpu'}},{id:'user-flat',type:'stat',x:4,y:0,w:4,h:3,options:{metric:'ram'},appearance:{style:'flat',radius:7}}]},{id:'other',title:'Clock',widgets:[{id:'my-clock',type:'clock',x:0,y:0,w:6,h:3}]}];
async function show(page,display){await page.goto('/panel/style.css');await page.evaluate(({pages,display})=>{localStorage.clear();localStorage.setItem('pb-demo-config',JSON.stringify({night:{enabled:false},display:{idleReturnSec:0,...display},pages}));},{pages,display});await page.goto('/panel/');await expect(page.locator('.w').first()).toBeVisible();}
test('Orbit applies to arbitrary pages and preserves geometry and flat overrides',async({page})=>{await show(page,{theme:'default'});const geometry=()=>page.locator('#pager .grid > .w').evaluateAll(ws=>ws.map(w=>[w.style.gridColumn,w.style.gridRow]));const before=await geometry();await show(page,{theme:'orbit-midnight'});await expect(page.locator('html')).toHaveAttribute('data-theme','orbit-midnight');expect(await geometry()).toEqual(before);await expect(page.locator('#pager .page')).toHaveCount(2);expect(await page.locator('.w-stat').first().evaluate(w=>getComputedStyle(w).backgroundImage)).toContain('radial-gradient');const flat=page.locator('[data-widget-surface="flat"]');await expect(flat).toHaveCSS('border-radius','7px');await expect(flat).toHaveCSS('background-image','none');});
test('Orbit respects reduced motion and e-ink',async({page})=>{await page.emulateMedia({reducedMotion:'reduce'});await show(page,{theme:'orbit-midnight'});await expect(page.locator('#pager .grid').first()).toHaveCSS('transform','none');await show(page,{theme:'orbit-midnight',eInk:true});await expect(page.locator('body')).toHaveClass(/e-ink/);expect(await page.locator('.w-stat').first().evaluate(w=>getComputedStyle(w).backgroundImage)).not.toContain('radial-gradient');});

test('Orbit light responds to a mouse and clears on cancellation',async({page})=>{
  await show(page,{theme:'orbit-midnight'});
  const card=page.locator('.w-stat').first();
  const rect=await card.boundingBox();
  await card.dispatchEvent('pointerdown',{pointerType:'mouse',clientX:rect.x+rect.width*.3,clientY:rect.y+rect.height*.4,bubbles:true});
  await expect(card).toHaveClass(/orbit-lit/);
  expect(await card.evaluate(el=>parseFloat(el.style.getPropertyValue('--orbit-light-x')))).toBeCloseTo(30,0);
  await card.dispatchEvent('pointercancel',{pointerType:'mouse',bubbles:true});
  await expect(card).not.toHaveClass(/orbit-lit/);
});

test('Orbit local controls preserve geometry and disable specular motion',async({page})=>{
  await show(page,{theme:'orbit-midnight',orbitGlassStrength:25,orbitMotion:'off',orbitRefraction:'focus'});
  await expect(page.locator('body')).toHaveClass(/orbit-motion-off/);
  await expect(page.locator('body')).toHaveClass(/orbit-refraction-focus/);
  expect(await page.locator('body').evaluate(b=>b.style.getPropertyValue('--orbit-strength'))).toBe('0.25');
  const card=page.locator('.w-stat').first();
  await card.dispatchEvent('pointerdown',{pointerType:'touch',clientX:25,clientY:25,bubbles:true});
  await expect(card).not.toHaveClass(/orbit-lit/);
});
test('Orbit samples a bounded wallpaper palette locally',async({page})=>{
  await show(page,{theme:'orbit-midnight'});
  const result=await page.evaluate(async()=>{const {orbitTintFromPixels}=await import('/panel/theme-orbit.js');return [orbitTintFromPixels(new Uint8ClampedArray([255,0,0,255])),orbitTintFromPixels(new Uint8ClampedArray([0,0,0,0]))];});
  expect(result).toEqual(['149, 82, 117',null]);
});

test('Orbit keeps grids still during swipes and reserves safe navigation margins',async({page})=>{
  await show(page,{theme:'orbit-midnight',orbitMotion:'fluid'});
  const pager=page.locator('#pager');
  await pager.evaluate(el=>{el.style.scrollSnapType='none';el.scrollLeft=el.clientWidth*.4;});
  await page.waitForTimeout(100);
  expect(await page.locator('#pager .grid').evaluateAll(gs=>gs.map(g=>getComputedStyle(g).transform))).toEqual(['none','none']);
  expect(await page.locator('#pager .page').first().evaluate(el=>parseFloat(getComputedStyle(el).paddingLeft))).toBeGreaterThanOrEqual(20);
  expect(await page.locator('#pager .page').first().evaluate(el=>parseFloat(getComputedStyle(el).paddingBottom))).toBeGreaterThanOrEqual(18);
});
test('Orbit uses a neutral symbol for unmapped pictographs, never a color emoji',async({page})=>{
  await show(page,{theme:'orbit-midnight'});
  const v=await page.evaluate(async()=>{const {rich}=await import('/panel/main.js');const d=document.createElement('div');d.append(rich('🦄 Test 👨‍👩‍👧'));return {icons:d.querySelectorAll('svg').length,text:d.textContent};});
  expect(v).toEqual({icons:2,text:' Test '});
});
test('Orbit favicon is the new SVG brand',async({page})=>{
  await page.goto('/settings/');
  const href=await page.locator('link[rel="icon"]').getAttribute('href');
  expect(href).toContain('/orbit-icon.svg');
});

test('Orbit notifications stay within compact screens, keep semantic actions and use no backdrop blur', async ({page}) => {
  await page.setViewportSize({width:640,height:300});
  await show(page,{theme:'orbit-midnight'});
  await page.evaluate(async()=> {
    const {toast}=await import('/panel/main.js');
    toast('A long notification '.repeat(30),'warn','Orbit notice',Infinity);
  });
  const toast=page.locator('#toast');
  await expect(toast).toHaveClass(/on.*warn.*tap/);
  await expect(toast).toHaveCSS('backdrop-filter','none');
  await expect(toast).toHaveCSS('border-radius','20px');
  await expect(toast).toHaveAttribute('role','button');
  const rect=await toast.boundingBox();
  expect(rect.x).toBeGreaterThanOrEqual(16);
  expect(rect.x+rect.width).toBeLessThanOrEqual(624);
  expect(rect.y+rect.height).toBeLessThanOrEqual(274);
  await toast.focus();
  await toast.press('Enter');
  await expect(toast).not.toHaveClass(/\bon\b/);
  await page.emulateMedia({reducedMotion:'reduce'});
  await page.evaluate(async()=> (await import('/panel/main.js')).toast('Reduced motion','ok'));
  await expect(toast).toHaveCSS('transition-duration','0s');
  await expect(toast).toHaveCSS('pointer-events','none');
});

 test('Orbit final settings chrome uses static surfaces in light and dark modes',async({page})=>{
  await page.goto('/settings/');
  for(const theme of ['light','dark']){
    await page.evaluate(theme=>document.documentElement.dataset.theme=theme,theme);
    await expect(page.locator('header').first()).toHaveCSS('backdrop-filter','none');
    await expect(page.locator('header').first()).toHaveCSS('background-color','rgba(0, 0, 0, 0)');
    await expect(page.locator('html')).toHaveCSS('background-color',theme==='light'?'rgb(240, 245, 250)':'rgb(12, 16, 27)');
  }
  await page.emulateMedia({reducedMotion:'reduce'});
  await expect(page.locator('.toast').first()).toHaveCSS('transition-duration','0s');
});

 test('Orbit Preferences has optical surfaces and a responsive existing settings index', async ({page})=>{
  await page.setViewportSize({width:1280,height:800});
  await page.emulateMedia({colorScheme:'dark',reducedMotion:'reduce'});
  await page.goto('/settings/#s/device/display');
  await expect(page.locator('#nav')).toBeVisible();
  await expect(page.locator('#nav')).toHaveCSS('border-radius','22px');
  await expect(page.locator('#nav')).toHaveCSS('background-image',/linear-gradient/);
  await expect(page.locator('#general .card:visible')).toHaveCount(1);
  await expect(page.locator('#general .card:visible')).toHaveCSS('background-image',/linear-gradient/);
  await expect(page.locator('#hdr')).toHaveCSS('backdrop-filter','none');
  await page.setViewportSize({width:390,height:844});
  await expect(page.locator('#nav')).toHaveCSS('border-radius','18px');
  await expect(page.locator('#idxFilter')).toBeVisible();
  await expect(page.locator('#general .card:visible')).toBeVisible();
 });

 test('Orbit favicon contains only the approved mark and follows color scheme',async({page})=>{
  await page.goto('/settings/');
  const href=await page.locator('link[rel="icon"]').getAttribute('href');
  const res=await page.request.get(href);
  expect(res.ok()).toBeTruthy();
  const svg=await res.text();
  expect(svg).toContain('prefers-color-scheme:dark');
  expect(svg).not.toMatch(/<rect\b|<image\b/);
  expect(svg).toContain('M125 211 V131');
 });

test('Midnight Finish uses optical device art and vector navigation without moving the editor',async({page})=>{
  await page.setViewportSize({width:1440,height:900});
  await page.emulateMedia({colorScheme:'dark',reducedMotion:'reduce'});
  await page.goto('/settings/#pages');
  await expect(page.locator('#pages > .orbit-device-art')).toBeVisible();
  await expect(page.locator('#nav a .orbit-index-symbol').first()).toBeVisible();
  await expect(page.locator('#nav a.on')).toHaveCount(1);
  await expect(page.locator('#pages')).toHaveCSS('animation-name','none');
  await page.setViewportSize({width:390,height:844});
  await expect(page.locator('#pages > .orbit-device-art')).toBeHidden();
  await expect(page.locator('#idxFilter')).toBeVisible();
});

test('Orbit settings PT-BR finishes local labels and keeps other language choices',async({page})=>{
  await page.goto('/settings/#pages');
  await expect(page.locator('#langSel option[value="pt-BR"]')).toHaveCount(1);
  const result=await page.evaluate(()=>{
    const i18n=window.PhoneBoxI18n;
    const previous=i18n.getPref();
    i18n.setLang('pt-BR');
    const br=[tc('Move up'),tc('Could not install it'),tc('Live appearance preview'),tc('Invalid settings JSON.')];
    i18n.setLang('en');
    const en=tc('Move up');
    i18n.setLang(previous);
    return {br,en};
  });
  expect(result.br).toEqual(['Mover para cima','Não foi possível instalar','Prévia da aparência em tempo real','JSON de configurações inválido.']);
  expect(result.en).toBe('Move up');
});

test('Click composition places the brand inside the floating sidebar and actions in the content column',async({page})=>{
  await page.setViewportSize({width:1280,height:800});
  await page.emulateMedia({colorScheme:'dark',reducedMotion:'reduce'});
  await page.goto('/settings/#pages');
  await expect(page.locator('#nav .om-brand')).toBeVisible();
  await expect(page.locator('main > #hdr .om-heading')).toBeVisible();
  await expect(page.locator('main > #hdr #save')).toBeVisible();
  await expect(page.locator('#nav #ver')).toBeVisible();
  await expect(page.locator('#nav')).toHaveCSS('top','12px');
  const nav=await page.locator('#nav').boundingBox(), main=await page.locator('main').boundingBox();
  expect(main.x).toBeGreaterThanOrEqual(nav.x+nav.width-1);
  await page.goto('/settings/#s/device/display');
  await expect(page.locator('#general .card:visible')).toHaveCount(1);
  await expect(page.locator('.om-page-name')).not.toHaveText('');
  await expect(page.locator('#hdr #phone')).toBeVisible();
  await page.setViewportSize({width:390,height:844});
  await expect(page.locator('#nav')).toHaveCSS('position','static');
  await expect(page.locator('#hdr #save')).toBeVisible();
});

test('Midnight surface repair keeps one canvas and panels inside the content column',async({page})=>{
  await page.emulateMedia({colorScheme:'dark',reducedMotion:'reduce'});
  await page.setViewportSize({width:1280,height:800});
  await page.goto('/settings/#s/device/display');
  await expect(page.locator('html')).toHaveCSS('background-attachment','fixed');
  await expect(page.locator('body')).toHaveCSS('background-color','rgba(0, 0, 0, 0)');
  await expect(page.locator('#hdr')).toHaveCSS('background-color','rgba(0, 0, 0, 0)');
  await expect(page.locator('#general > .card:visible')).toHaveCount(1);
  const card=page.locator('#general > .card:visible');
  await expect(card).toHaveCSS('border-radius','19px');
  for (const width of [1280,1024,390]) {
    await page.setViewportSize({width,height:800});
    const panel=await card.boundingBox(), main=await page.locator('main').boundingBox();
    expect(panel.x).toBeGreaterThanOrEqual(main.x-1);
    expect(panel.x+panel.width).toBeLessThanOrEqual(main.x+main.width+1);
  }
  await page.setViewportSize({width:1280,height:800});
  await page.goto('/settings/#pages');
  await expect(page.locator('#stage')).toBeVisible();
  const stage=await page.locator('#stage').boundingBox(), art=await page.locator('#pages > .orbit-device-art').boundingBox();
  if(art) expect(stage.y).toBeGreaterThanOrEqual(art.y+art.height-1);
  const editor=await page.locator('#pageEditor').boundingBox();
  expect(stage.x+stage.width).toBeLessThanOrEqual(editor.x+editor.width+1);
});

test('Orbit touch performance avoids optical layout reads and preserves click delivery',async({page})=>{
  await show(page,{theme:'orbit-midnight',orbitMotion:'fluid',orbitRefraction:'focus'});
  const card=page.locator('.w-stat').first();
  const result=await card.evaluate(async el=>{
    let reads=0, clicks=0;
    const original=el.getBoundingClientRect;
    const onClick=()=>clicks++;
    el.addEventListener('click',onClick);
    el.getBoundingClientRect=function(){reads++;return original.call(this);};
    try {
      el.dispatchEvent(new PointerEvent('pointerdown',{pointerType:'touch',clientX:25,clientY:25,bubbles:true}));
      await new Promise(requestAnimationFrame);
      const lit=el.classList.contains('orbit-lit');
      el.dispatchEvent(new PointerEvent('pointerup',{pointerType:'touch',bubbles:true}));
      el.dispatchEvent(new MouseEvent('click',{bubbles:true}));
      return {lit,clicks,reads};
    } finally { el.getBoundingClientRect=original;el.removeEventListener('click',onClick); }
  });
  expect(result.lit).toBe(false);
  expect(result.clicks).toBe(1);
  expect(result.reads).toBe(0);
  await expect(card).not.toHaveClass(/orbit-lit/);
});

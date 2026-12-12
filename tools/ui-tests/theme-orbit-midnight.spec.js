const { test, expect } = require('@playwright/test');
const pages=[{id:'user-custom',title:'Personal',widgets:[{id:'user-cpu',type:'stat',x:0,y:0,w:4,h:3,options:{metric:'cpu'}},{id:'user-flat',type:'stat',x:4,y:0,w:4,h:3,options:{metric:'ram'},appearance:{style:'flat',radius:7}}]},{id:'other',title:'Clock',widgets:[{id:'my-clock',type:'clock',x:0,y:0,w:6,h:3}]}];
async function show(page,display){await page.goto('/panel/style.css');await page.evaluate(({pages,display})=>{localStorage.clear();localStorage.setItem('pb-demo-config',JSON.stringify({night:{enabled:false},display:{idleReturnSec:0,...display},pages}));},{pages,display});await page.goto('/panel/');await expect(page.locator('.w').first()).toBeVisible();}
test('Orbit applies to arbitrary pages and preserves geometry and flat overrides',async({page})=>{await show(page,{theme:'default'});const geometry=()=>page.locator('#pager .grid > .w').evaluateAll(ws=>ws.map(w=>[w.style.gridColumn,w.style.gridRow]));const before=await geometry();await show(page,{theme:'orbit-midnight'});await expect(page.locator('html')).toHaveAttribute('data-theme','orbit-midnight');expect(await geometry()).toEqual(before);await expect(page.locator('#pager .page')).toHaveCount(2);expect(await page.locator('.w-stat').first().evaluate(w=>getComputedStyle(w).backgroundImage)).toContain('radial-gradient');const flat=page.locator('[data-widget-surface="flat"]');await expect(flat).toHaveCSS('border-radius','7px');await expect(flat).toHaveCSS('background-image','none');});
test('Orbit respects reduced motion and e-ink',async({page})=>{await page.emulateMedia({reducedMotion:'reduce'});await show(page,{theme:'orbit-midnight'});await expect(page.locator('#pager .grid').first()).toHaveCSS('transform','none');await show(page,{theme:'orbit-midnight',eInk:true});await expect(page.locator('body')).toHaveClass(/e-ink/);expect(await page.locator('.w-stat').first().evaluate(w=>getComputedStyle(w).backgroundImage)).not.toContain('radial-gradient');});

test('Orbit light responds to a pointer and clears on cancellation',async({page})=>{
  await show(page,{theme:'orbit-midnight'});
  const card=page.locator('.w-stat').first();
  const rect=await card.boundingBox();
  await card.dispatchEvent('pointerdown',{pointerType:'touch',clientX:rect.x+rect.width*.3,clientY:rect.y+rect.height*.4,bubbles:true});
  await expect(card).toHaveClass(/orbit-lit/);
  expect(await card.evaluate(el=>parseFloat(el.style.getPropertyValue('--orbit-light-x')))).toBeCloseTo(30,0);
  await card.dispatchEvent('pointercancel',{pointerType:'touch',bubbles:true});
  await expect(card).not.toHaveClass(/orbit-lit/);
});

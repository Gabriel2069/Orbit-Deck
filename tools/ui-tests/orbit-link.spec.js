const {test,expect}=require('@playwright/test');
test('Orbit Link types only in eligible focused panel fields and does not appear in browser preview',async({page})=>{
  await page.goto('/panel/');
  await expect(page.locator('#orbitLinkIndicator')).toHaveCount(0);
  const result=await page.evaluate(async()=>{
    const {applyOrbitKey}=await import('/panel/orbit-link.js');
    const field=document.createElement('input'); field.type='text'; document.body.append(field); field.focus();
    let count=0; field.addEventListener('input',()=>count++);
    applyOrbitKey(field,'Olá',0); applyOrbitKey(field,'',51);
    const password=document.createElement('input'); password.type='password'; document.body.append(password); password.focus();
    const allowed=applyOrbitKey(password,'secret',0);
    return {value:field.value,count,allowed,password:password.value};
  });
  expect(result).toEqual({value:'Ol',count:2,allowed:false,password:''});
});

test('Orbit Link central switch labels stay consistent through the session states',async({page})=>{
  await page.goto('/panel/');
  const states=await page.evaluate(async()=>{
    const {orbitLinkState}=await import('/panel/orbit-link.js');
    return ['off','connecting','pending','starting','armed','active'].map(s=>orbitLinkState(s,'123456'));
  });
  expect(states.map(s=>s.on)).toEqual([false,true,true,true,true,true]);
  expect(states[2].detail).toContain('123456');
  expect(states[3].detail).toContain('Iniciando');
  expect(states[4].detail).toContain('Ready');
  expect(states[5].detail).toContain('Controlling');
});

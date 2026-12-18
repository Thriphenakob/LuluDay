'use strict';
// Optional development smoke test. Requires Playwright and a local Chromium browser.
const {chromium}=require('playwright');
const path=require('node:path'),fs=require('node:fs'),assert=require('node:assert/strict');
const {pathToFileURL}=require('node:url');
require('./engine.js');
async function run(){
  const folder=path.resolve('build/mac/Resources'),lib=JSON.parse(fs.readFileSync(path.join(folder,'library.json')));
  fs.cpSync(path.join(__dirname,'ui'),folder,{recursive:true});
  const t=+new Date(2026,2,3,10,0)/1000;
  let life=new global.LuluLife(lib,'',t);
  const browser=await chromium.launch({headless:true,executablePath:process.env.BROWSER_PATH||undefined});
  try {
    const page=await browser.newPage({viewport:{width:402,height:680}});
    const errors=[];
    page.on('pageerror',e=>errors.push(e.message));
    const send=async(model,section=-1)=>page.evaluate(([m,p,lib])=>window.receive(m,p,lib,'MIT License'),[model,section,lib]);
    await page.exposeFunction('command',async ({cmd,value})=>{
      if(cmd==='ready')return;
      life.act(cmd,value,t);
      await send(life.snapshot());
    });
    await page.addInitScript(()=>{window.webkit={messageHandlers:{lulu:{postMessage:x=>window.command(x)}}}});
    await page.goto(pathToFileURL(path.join(folder,'home.html')).href);
    await send(life.snapshot(),0);
    const wait=async()=>page.waitForFunction(()=>document.getElementById('face').complete);
    async function shot(name){
      await wait();
      const info=await page.evaluate(async()=>{
        await Promise.all([...document.images].map(i=>i.decode()));
        return [document.querySelector('main').scrollWidth-document.querySelector('main').clientWidth,
          [...document.images].filter(i=>!i.naturalWidth).length];
      });
      assert.deepEqual(info,[0,0]);
      await page.screenshot({path:path.join('build/mac',name+'.png')});
    }
    await shot('start');
    await page.fill('#task','把今天的结果整理成一页');
    await page.click('[data-act=focus]');
    await page.waitForSelector('[data-act=pause]');
    await shot('focus');
    await page.click('[data-act=pause]');
    await page.waitForFunction(()=>document.getElementById('status').textContent.includes('已暂停'));
    await page.click('[data-act=stop]');
    await page.waitForSelector('#task');
    await page.click('nav button:nth-child(2)');
    await shot('notes');
    await page.fill('#memo','<img src=broken> & 一杯茶');
    await page.press('#memo','Enter');
    await page.waitForSelector('.note:nth-of-type(2)');
    assert.equal(await page.locator('.note img').count(),0);
    await page.click('nav button:nth-child(3)');
    let count=0;
    for(let i=0;i<4;i++){
      await page.click('[data-act=group][data-value="'+i+'"]');
      count+=await page.locator('.actions button').count();await shot('play'+i);
    }
    assert.equal(count,111);
    for (const height of [680,640,604]) {
      await page.setViewportSize({width:402,height});
      for(let i=0;i<4;i++){
        await page.click('[data-act=group][data-value="'+i+'"]');
        const fits=await page.evaluate(()=>{
          const content=document.querySelector('main').getBoundingClientRect();
          const cta=document.querySelector('[data-act=random]').getBoundingClientRect();
          return cta.bottom<=content.bottom+1 && [...document.querySelectorAll('.actions img')].every(im=>im.height>20);
        });
        assert.ok(fits,'action list and CTA at '+height+' tab '+i);
      }
    }
    await page.click('[data-value=peek]');
    await page.waitForTimeout(75);assert.equal(life.pose,'peek');
    await page.click('nav button:nth-child(4)');await shot('diary');
    await page.click('nav button:nth-child(5)');await shot('settings');
    await page.click('[data-value=quiet]');await page.waitForSelector('[data-value=quiet].on');
    await page.setViewportSize({width:360,height:505});await shot('compact');
    assert.equal(life.s.quiet,true);
    await page.setViewportSize({width:402,height:680});
    const snapshot=JSON.stringify(life.s);
    await page.click('header .book');
    for(let i=0;i<12;i++){
      await page.waitForFunction(()=>window.guideReady&&Number(document.querySelector('#demo').dataset.frame)>=1,null,{timeout:2500}).catch(async e=>{
        console.error('lesson',i,errors,await page.locator('main').innerText());throw e;
      });
      assert.equal(await page.locator('.topics .selected').count(),1);
      const size=await page.locator('main').evaluate(x=>[x.scrollWidth-x.clientWidth,x.scrollHeight-x.clientHeight]);
      assert.deepEqual(size,[0,0],'manual fits '+i);
      if(i===1){
        await page.waitForTimeout(1760);await shot('manual');
        await page.click('[data-value=pause]');
        const n=await page.locator('#demo').getAttribute('data-frame');await page.waitForTimeout(125);
        assert.equal(n,await page.locator('#demo').getAttribute('data-frame'));
        await page.click('[data-value=restart]');
        await page.waitForFunction(()=>Number(document.querySelector('#demo').dataset.frame)>0);
      }
      await page.click('[data-value=next]');
    }
    assert.equal(JSON.stringify(life.s),snapshot,'guide never affects the pet');
    await page.click('.bookbar button:first-child');
    await page.click('[data-value="6"][data-act=page]');await shot('updates');
    await page.click('[data-value=autoUpdate]');await page.waitForSelector('[data-value=autoUpdate]:not(.on)');
    assert.equal(life.s.autoUpdate,false);
    life.act('checked','1.3.0',t);await send(life.snapshot(),6);
    await page.waitForSelector('[data-act=skipVersion]');await shot('available');
    await page.click('[data-act=skipVersion]');await page.waitForFunction(()=>document.body.innerText.includes('已跳过'));
    assert.deepEqual(errors,[]);
    console.log('PASS: five pages, manual with 12 animations, Mac updates, all 111 thumbnails, escaped text, focus/pause/stop, quiet, compact screen');
  }finally{await browser.close()}
}
run().catch(e=>{console.error(e);process.exitCode=1});

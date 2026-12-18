'use strict';
const strict = require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib'),crypto=require('node:crypto');
require('./engine.js');
const resource=path.resolve(process.argv[2]||'build/mac/Resources');
const data=fs.readFileSync(path.join(resource,'video.pack'));
const clips=JSON.parse(fs.readFileSync(path.join(resource,'library.json'),'utf8'));
let n=0,at=0,total=0;
const ok=(cond,why)=>{strict.ok(cond,why);n++};
const u32=()=>{at+=4;return data.readUInt32LE(at-4)};
function str(){let length=0,v=0,x;do{x=data[at++];length+=(x&127)*2**v;v+=7}while(x>=128);at+=length;return data.toString('utf8',at-length,at)}
ok(str()==='LULU-VIDEO-4','version');
const count=u32();
ok(count===Object.keys(clips).length,'size');
const sha=crypto.createHash('sha256');
for(let i=0;i<count;i++){
  const [id,label,category]=str().split('|'),clip=clips[id];
  const length=u32();
  ok(clip.label===label&&clip.kind===category&&length===clip.count,'clip consistency '+id);
  ok(fs.statSync(path.join(resource,'thumbs',id+'.png')).size>200,'thumbnail');
  for(let j=0;j<length;j++){
    const size=u32(),pixels=zlib.inflateRawSync(data.subarray(at,at+size));at+=size;
    ok(pixels.length===192*208*4,'decoded bytes');
    let area=0;
    for(let k=0;k<pixels.length;k++){
      if(k%768>=4)pixels[k]+=pixels[k-4];
      if(k%4===3&&pixels[k]>90)area++;
    }
    ok(area>=1400&&area<30000,'alpha '+id+' '+j);
    sha.update(pixels);total++;
  }
}
ok(at===data.length,'pack end');
const digest=sha.digest('hex');
console.log(count,'clips',total,'frames',digest);
ok(count===111 && total===11566,'full motion catalog');
ok(digest===fs.readFileSync(path.join(resource,'frames.sha256'),'utf8'),'frame hash');
for(const id of ['blink','soft','arms','lift','jump','wave','peek','boat','melon','leaf','offer','desk','paper','tea','pillow','card']){
  const png=fs.readFileSync(path.join(resource,'guide',id+'.png'));
  ok(png.readUInt32BE(16)===1320&&png.readUInt32BE(20)===143*Math.ceil(clips[id].count/10),'manual atlas '+id);
}
const t=+new Date(2026,1,16,12)/1000;
const fresh=(saved='',when=t)=>new global.LuluLife(clips,saved,when);
let life=fresh();
for(const c of Object.values(clips)){
  life=fresh();life.act('play',c.id,t);
  ok(life.pose===c.id,'launch '+c.id);
  for(let i=0;i<c.count;i++){
    const f=life.frame(t+i/24,-1);
    ok(f.id===c.id&&Math.abs(f.index-i)<=1,'timing');
  }
  if(c.cue){
    life.step(t+c.cue/24+.1,0,false);
    ok(life.held&&life.offer==='scene','cue '+c.id);
    life.act('tap','body',t+c.cue/24+.3);ok(!life.held,'answer '+c.id);
    life=fresh();life.launch(c.id);life.step(t+c.cue/24+.1,0,false);
    life.step(t+c.cue/24+7,0,false);ok(!life.held&&!life.offer,'timeout');
  }
  life=fresh();life.play(c.id,45);
  for(let i=0;i<350;i++){
    const f=life.frame(t+i*.14,-1);
    ok(f.index>=0&&f.index<c.count,'loop limit');
  }
}
life=fresh();life.act('tap','long',t);ok(life.pose==='arms','hug');
life.act('tap','head',t+1);ok(life.pose==='grin','grin');
life.act('focus','整理笔记',t);life.step(t+60,0,false);
ok(life.left()===1440&&life.s.mode==='work','focus');
life.act('pause','',t+60);life.act('add','第二件事',t+61);
life=fresh(life.save(),t+300);
ok(life.s.paused&&life.left()===1440&&life.active().name==='整理笔记','restore pause and selection');
life.act('pause','',t+300);life.step(t+1741,0,false);
ok(life.s.today===1&&life.offer==='rest'&&!life.active().done,'time up');
life.act('tap','head',t+1742);ok(life.s.mode==='break'&&life.left()===300,'break');
life.step(t+2043,0,false);life.act('tap','head',t+2044);ok(life.s.mode==='work','resume');
life=fresh(life.save(),t+3546);ok(life.s.cranes===1&&life.s.today===2,'offline end, paper crane');
life.act('done',1,t+3547);ok(life.s.done===1&&life.s.pocket[6]===1,'flower');
life.act('done',1,t+3548);ok(life.s.done===0,'undo');
life=fresh();life.act('add','走一走',t);life.act('remind','1',t);life.act('toggle','quiet',t);
life.step(t+800,0,false);ok(!life.offer&&life.s.notes[0].due>0,'quiet');
life.act('toggle','quiet',t+801);life.step(t+803,0,false);ok(life.offer==='due','deferred reminder');
life.act('tap','head',t+804);ok(life.timed()&&!life.active().due,'start reminder');
life=fresh();life.step(t+210,210,false);ok(life.away&&life.pose==='sleep','away');
life.step(t+400,1,false);ok(!life.away&&life.pose==='wave','welcome');
life.act('plant','',t+401);life.step(t+762,0,false);life.act('plant','',t+763);ok(life.s.pocket[6]===1,'plant');
life=fresh();life.act('stuck','',t);life.act('tap','body',t+1);ok(life.left()===300&&life.s.duration===25,'five');
life=fresh();life.act('sleep','',t);life=fresh(life.save(),t+60);ok(life.pose==='sleep','sleep restore');
life.act('tap','head',t+62);ok(!life.s.sleep,'wake');
for(let i=0;i<500;i++){life.act('random','',t+i*23+90);ok(!!clips[life.pose],'random')}
life=fresh();
ok(life.frame(t,-1).checkDue,'check due after install');
life.act('checking','auto',t);
ok(!life.frame(t+86399,-1).checkDue&&life.frame(t+86400,-1).checkDue,'daily rate');
life.act('checked','1.2.0',t);ok(!life.snapshot().upgrade,'no downgrade on delayed mirror');
life.act('checked','1.2.1',t);
ok(!life.snapshot().upgrade,'same version');
life.act('checked','1.3.0',t+1);
life.step(t+10,0,true);ok(!life.offer,'no notification with panel open');
life.step(t+11,0,false);ok(life.offer==='update','upgrade bubble');
life.act('tap','body',t+12);ok(life.page===6,'opens Mac update page');
life.step(t+20,0,false);ok(!life.offer,'no nag');
life.act('later','',t+23);life.step(t+200,0,false);ok(life.offer!=='update','postponed');
life.clear();life.step(t+86500,0,false);ok(life.offer==='update','tomorrow');
life.act('skipVersion','',t+86501);life=fresh(life.save(),t+86600);
life.step(t+86610,0,false);ok(life.offer!=='update','skipped release persists');
life.act('toggle','autoUpdate',t+86611);
ok(!life.frame(t+200000,-1).checkDue,'automatic lookups off');
for(const what of ['quiet','sleep','focus']){
  life=fresh();life.act('checked','1.10.0',t);
  life.act(what==='quiet'?'toggle':what,what==='quiet'?'quiet':'',t);
  life.step(t+8,0,false);ok(life.offer!=='update','quiet on '+what);
}
life=fresh();life.act('checking','manual',t);life.act('checked','1.10.0',t+1);life.step(t+9,0,false);
ok(life.snapshot().upgrade&&life.offer!=='update','numeric version, manual check without nag');
life.act('checked','',t+10);ok(life.snapshot().updateState==='failed'&&life.snapshot().upgrade,'offline retains version');
const migrated=fresh(JSON.stringify({notes:[],diary:['旧手帐'],nick:'小橘',pocket:Array(8).fill(2),friends:50}));
ok(migrated.s.autoUpdate&&migrated.s.nick==='小橘'&&migrated.s.friends===50&&migrated.s.diary[0]==='旧手帐','v1.1 save import');
console.log('PASS',n,'checks');

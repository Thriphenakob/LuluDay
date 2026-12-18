'use strict';
// Turn the original VP9 clips into the same independently addressable 24 Hz frames as Pack.cs.
// Node and FFmpeg are build tools only. Nothing is fetched by the app.
const fs = require('node:fs'), path = require('node:path');
const {spawnSync} = require('node:child_process');
const {inflateRawSync, deflateRawSync} = require('node:zlib');
const {createHash} = require('node:crypto');
const root = path.resolve(__dirname, '..');
const output = path.resolve(process.argv[2] || path.join(root, 'build/mac/Resources'));
const reference = process.argv[3] ? fs.readFileSync(path.resolve(process.argv[3])) : null;
process.chdir(root);
fs.mkdirSync(path.join(output,'thumbs'),{recursive:true});
function ffmpeg(args, input) {
  const r=spawnSync('ffmpeg',['-v','error','-nostdin',...args],{input,maxBuffer:128*1024*1024});
  if(r.error || r.status!==0 || !r.stdout.length) throw r.error || new Error(String(r.stderr));
  return r.stdout;
}
const width=192,height=208,frame=width*height*4;
// Share the exact motion order, cue frames and cropping with Windows.
const lessons=new Set('blink soft arms lift jump wave peek boat melon leaf offer desk paper tea pillow card'.split(' '));
fs.mkdirSync(path.join(output,'guide'),{recursive:true});
const rows=fs.readFileSync('assets/library.txt','utf8').trim().split(/\r?\n/).filter(x=>x && !x.startsWith('#'));
function filter(id, override) {
  const base='scale=224:224:flags=lanczos,crop=192:208:16:0';
  if(override) return override;
  if(id==='pine') return 'crop=288:312:240:200,scale=192:208:flags=lanczos';
  if(id==='peek') return 'scale=216:216:flags=lanczos,crop=192:208:12:0,pad=192:214:0:6:color=black@0,crop=192:208:0:0';
  if(id==='grin') return "select='between(n,9,26)+between(n,35,57)+between(n,104,119)',setpts=N/(24*TB),"+base;
  if(id==='yam') return 'trim=start_frame=3:end_frame=76,setpts=PTS-STARTPTS,'+base;
  return base;
}
function u32(n){const b=Buffer.alloc(4); b.writeUInt32LE(n);return b}
function str(s){const data=Buffer.from(s);let n=data.length;const header=[];while(n>=128){header.push((n&127)|128);n>>>=7}return Buffer.concat([Buffer.from([...header,n]),data])}
const pack=fs.openSync(path.join(output,'video.pack'),'w');
const write=b=>fs.writeFileSync(pack,b);
let pos=0;
function checkBytes(bytes){
  if(!reference)return;
  if(!bytes.equals(reference.subarray(pos,pos+bytes.length)))throw Error('Reference header differs at '+pos);
  pos+=bytes.length;
}
function header(b){checkBytes(b);write(b)}
header(str('LULU-VIDEO-4'));header(u32(rows.length));
const library={},hash=createHash('sha256');
let frames=0;
for(const row of rows){
  const [id,label,kind,thumb,a,b,cue,extra]=row.split('|');
  if(!/^[a-z][a-z0-9_-]*$/.test(id)||Object.hasOwn(library,id))throw Error('Invalid clip '+id);
  const source=id;
  const decoded=ffmpeg(['-vcodec','libvpx-vp9','-i','assets/clips/'+source+'.webm','-an','-vf','format=rgba,'+filter(id,extra),'-fps_mode','passthrough','-f','rawvideo','-pix_fmt','bgra','-']);
  const count=decoded.length/frame;
  if(!Number.isInteger(count)||count<12||[thumb,a,b,cue].some(x=>!/^\d+$/.test(x)||+x>=count)||+a>+b)throw Error(id+' invalid index');
  // Each manual lesson loads only its own offline sheets. The live pet still uses video.pack.
  if(lessons.has(id)){
    const grid='10x'+Math.ceil(count/10);
    const atlas=ffmpeg(['-f','rawvideo','-pix_fmt','bgra','-s','192x208','-i','-','-vf',
      'scale=132:143:flags=lanczos,format=rgba,tile='+grid+':color=black@0','-frames:v','1','-c:v','png','-f','image2pipe','-'],decoded);
    fs.writeFileSync(path.join(output,'guide',id+'.png'),atlas);
  }
  header(str(row));header(u32(count));
  library[id]={id,label,kind,thumb:+thumb,a:+a,b:+b,cue:+cue,count};
  for(let n=0;n<count;n++){
    const pixels=decoded.subarray(n*frame,(n+1)*frame);
    let area=0;
    for(let i=0;i<frame;i+=4){
      if(pixels[i+3]<10)pixels.writeUInt32LE(0,i);
      else if(pixels[i+3]>=80)area++;
    }
    if(area<1400||area>=30000)throw Error(id+' alpha, frame '+n);
    hash.update(pixels);
    if(n===+thumb){
      const png=ffmpeg(['-f','rawvideo','-pix_fmt','bgra','-s','192x208','-i','-','-frames:v','1','-c:v','png','-f','image2pipe','-'],pixels);
      fs.writeFileSync(path.join(output,'thumbs',id+'.png'),png);
    }
    for(let i=frame-1;i>=4;i--)if(i%(width*4)>=4)pixels[i]-=pixels[i-4];
    if(reference){
      const len=reference.readUInt32LE(pos);pos+=4;
      const other=inflateRawSync(reference.subarray(pos,pos+len));pos+=len;
      if(!pixels.equals(other))throw Error('Different from Windows: '+id+' #'+n);
    }
    const compressed=deflateRawSync(pixels,{level:5});
    write(u32(compressed.length));write(compressed);
    frames++;
  }
  console.log(id,count);
}
fs.closeSync(pack);
if(reference && pos!==reference.length)throw Error('Reference not fully consumed');
const digest=hash.digest('hex');
fs.writeFileSync(path.join(output,'frames.sha256'),digest);
console.log('frames:',frames,'SHA256:',digest,'reference checked:',!!reference);
fs.writeFileSync(path.join(output,'library.json'),JSON.stringify(library));
function chunk(type,payload){
  const size=Buffer.alloc(4);size.writeUInt32BE(payload.length+8);
  return Buffer.concat([Buffer.from(type),size,payload]);
}
const chunks=[];
for(const [type,size] of Object.entries({icp4:16,icp5:32,icp6:64,ic07:128,ic08:256,ic09:512,ic10:1024,ic11:32,ic12:64,ic13:256,ic14:512})){
  const png=ffmpeg(['-vcodec','libvpx-vp9','-i','assets/clips/wave.webm','-vf',"select='eq(n,44)',format=rgba,scale="+size+':'+size+':flags=lanczos','-frames:v','1','-c:v','png','-f','image2pipe','-']);
  chunks.push(chunk(type,png));
}
fs.writeFileSync(path.join(output,'LuluDay.icns'),chunk('icns',Buffer.concat(chunks)));
fs.copyFileSync('LICENSE',path.join(output,'LICENSE'));
fs.copyFileSync('docs/ASSETS.md',path.join(output,'ASSETS.md'));

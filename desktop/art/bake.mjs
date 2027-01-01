// Offline asset compiler. A release needs only the resulting embedded resources.
import {createRequire} from 'node:module';
import {writeFileSync,mkdirSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {home,actor,worktable,pet,badge} from './diorama.mjs';
import {guest} from './guests.mjs';
import {snake,lantern} from './growth.mjs';
import {partners,partnerIndex,drawPartner,ledge} from './partners.mjs';
import {drawAward} from './lib/awards.mjs';
import {drawSouvenir} from './lib/keepsakes.mjs';
import {glyph,items} from './lib/catalog.mjs';
const {createCanvas}=createRequire(import.meta.url)('@napi-rs/canvas');
const dir=fileURLToPath(new URL('../assets/',import.meta.url));mkdirSync(dir,{recursive:true});
function grid(name,w,h,cols,rows,draw,x=0,y=0){
 const sheet=createCanvas(w*cols,h*rows),g=sheet.getContext('2d'),cv=createCanvas(w,h),c=cv.getContext('2d');
 c.imageSmoothingEnabled=false;g.imageSmoothingEnabled=false;
 for(let i=0;i<cols*rows;i++){
  c.clearRect(0,0,w,h);c.save();c.translate(-x,-y);
  draw(c,i);c.restore();
  g.drawImage(cv,i%cols*w,Math.floor(i/cols)*h);
 }
 const buf=sheet.toBuffer('image/png');
 writeFileSync(dir+name+'.png',buf);console.log(name,buf.length);return buf;
}
for(const p of partners){
 if(p.id!=='idle'&&!items.some(item=>item.id===p.id))throw Error('Unknown partner '+p.id);
}
grid('Partners',36,34,24,partners.length*3,drawPartner);
grid('Ledge',37,18,1,1,ledge);
writeFileSync(dir+'Partners.txt',partnerIndex);
for(const pose of ['Sleep','Trick','Wear','Party','Rare','RareParty'])
 grid('Award'+pose,36,34,24,partners.length,(c,i)=>drawAward(c,partners[Math.floor(i/24)],pose,i%24));
for(const name of ['Relic','Year'])
 grid('Award'+name,16,16,partners.length,1,(c,i)=>drawSouvenir(c,partners[i].id,name));
grid('AwardLamp',20,44,1,1,c=>lantern(c,12,false),64,79);
if(process.argv.includes('--partners'))process.exit(0);
const phases=['idle','start','model','tool','wait','end','error'];
for(const night of [false,true])grid(night?'Night':'Day',256,164,8,6,(c,i)=>home(c,i/4,night));
for(const phase of phases)grid(phase,144,144,8,6,(c,i)=>actor(c,i/8,phase),56,8);
grid('stretch',144,144,8,3,(c,i)=>actor(c,i/8,'stretch'),56,8);
for(const night of [false,true])grid(night?'pairNight':'pairDay',256,164,8,6,(c,i)=>home(c,i/4,night,true));
grid('worktable',144,144,4,1,(c,i)=>worktable(c,i),56,8);
// Independent eye-line anchors keep the artwork integer aligned at any
// place, without needing additional sprites for seating permutations.
for(const id of ['codex','dsh','gemini']){
 for(const phase of ['idle','start','tool','wait','end','error','stretch']){
   grid(id+'_'+phase,72,108,8,phase==='stretch'?3:6,(c,i)=>guest(c,i,phase,id),-36,-68);
 }
 grid(id+'_compact',72,108,8,3,(c,i)=>guest(c,i,'stretch',id,true),-36,-68);
}
for(const pose of ['Egg','EggSleep','Stack','Ribbon','Give','Sleep']){
 for(const lamp of pose.startsWith('Egg')?[false]:[false,true]){
  grid('snake'+pose+(lamp?'Lamp':''),48,52,8,pose==='Give'?3:6,(c,i)=>snake(c,i,pose,lamp),63,78);
 }
}
for(const [name,w,h,x,y] of [['rust',40,20,18,86],['python',32,28,70,92],['java',28,28,154,96]])
 grid(name,w,h,8,6,(c,i)=>pet(c,i/8,name),x,y);
grid('Icons',16,16,10,8,(c,i)=>{if(items[i])glyph(c,items[i].id,0,0,1,0)});
writeFileSync(dir+'Items.txt',items.map(a=>a.id+' '+a.label).join('\n'));
const icon=grid('Lamp',32,32,1,1,badge);
const header=Buffer.from([0,0,1,0,1,0,32,32,0,0,1,0,32,0,0,0,0,0,22,0,0,0]);
header.writeUInt32LE(icon.length,14);
writeFileSync(dir+'Lighthouse.ico',Buffer.concat([header,icon]));

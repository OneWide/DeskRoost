import {pen} from './pixel.mjs';
// The little port is drawn at native resolution. The weather is a separate view setting.
export function port(c,t,night,framed=true){
 const {rect:r,oval:o,path:p,poly:f,sparkle:star}=pen(c),k='#301e41';
 let n=24;const rnd=()=>((n=Math.imul(1664525,n)+1013904223>>>0)/4294967296);
 const choose=(a,b)=>night?b:a;
 r(choose('#77b8fa','#2b2563'),0,0,384,135);
 const sky=night?['#313274','#363f88','#484f9f','#605cae','#8663ac','#ac77ac']:['#8acafa','#acdaff','#f6c0c5','#ffb096','#ffc07d','#ffe098'];
 for(let i=0;i<sky.length;i++)r(sky[i],62,10+10*i,260,12);
 if(night)for(let i=0;i<45;i++){
   const x=73+Math.floor(rnd()*234),y=7+Math.floor(rnd()*53);
   if(i%12===1)star(x,y,'#ffefcd',Math.floor(t+i)%3===0?2:1);else r(i%3?'#fdedcf':'#bda7ff',x,y);
 }
 function cloud(x,y,w){
   const cs=night?['#4d4687','#625391','#87619f','#b076aa']:['#da86ac','#f49aa4','#ffc294','#fff2bf'];
   for(let i=0;i<w;i++){
     const up=(Math.sin(i/w*Math.PI)**.88)*(10+6*Math.sin(i*.22)+3*Math.sin(i*.53)+rnd()*1.6);
     const h=Math.max(1,Math.round(up));
     r(cs[0],x+i,y-h,1,h);r(cs[1],x+i,y-h,1,Math.ceil(h*.65));r(cs[2],x+i,y-h,1,Math.ceil(h*.36));r(cs[3],x+i,y-h,1,1);
     if(rnd()<.13)r(cs[2],x+i-3,y+2+Math.floor(rnd()*4),4+Math.floor(rnd()*8),1);
   }
 }
 // Moving the cloud origins preserves the seeded contours and keeps the sky
 // still when paused. The lower bank drifts a little faster than the cirrus.
 const far=Math.round(7*Math.sin(t*.103)),near=Math.round(13*Math.sin(t*.136));
 cloud(52+near,54,73);cloud(114+far,36,53);cloud(186+near,46,71);
 cloud(238+far,28,88);cloud(259+near,60,56);
 if(night){
   const u=(t+14)%19;
   if(u<1.45){
     const head=Math.floor(u*34);
     for(let i=Math.min(head,12);i>=0;i--){
       const step=head-i;
       if(step>36)continue;
       const fade=Math.min(1,(step+1)/6,(37-step)/6)*(1-i/13);
       r(fade>.75?'#fff5cc':fade>.46?'#f9ced4':fade>.2?'#bd9ccb':'#a281c0',
         179-step,15+Math.floor(step*.43),1,1);
     }
   }
 }
 o(choose('#ffdfa3','#f5cebf'),156,54,12,12);o('#fff9ca',156,54,10,10);
 if(night)o('#484f9f',151,50,8,9);
 for(let i=0;i<6;i++){r(choose('#fff3ae','#eda2bd'),100+rnd()*138,49+rnd()*12,6+i*2,1)}
 r(choose('#509ad5','#384382'),65,67,251,50);
 for(let i=0;i<7;i++)r(choose('#257ec1','#282666'),65,73+i*6,251,2);
 for(let j=0;j<86;j++){
   const x=Math.floor(rnd()*231+75),y=Math.floor(rnd()*42+67);
   r(choose('#97d9ee','#7174b4'),x+Math.sin(t+j)*2,y,2+Math.floor(rnd()*7),1);
 }
 for(let i=0;i<32;i++)r(i%2?'#ffeab3':'#ffbd85',150+(rnd()-.5)*(i*.9+8)+Math.sin(i+t)*3,67+i,3+Math.floor(rnd()*11),1);
 // One westbound boat, hidden behind the headland and cabinet at the wrap.
 const boat=246-Math.floor((t*2+64)%189),water=74+Math.round(.6*Math.sin(t*1.61));
 const sail=choose('#fff8d8','#cccff9'),foam=choose('#d2fffa','#9096cf');
 r(k,boat,water-11,1,12);
 r('#d94d4f',boat+1,water-11,3,1);
 f(sail,null,boat-1,water-9,boat-6,water-2,boat-1,water-2);
 f(choose('#ffc68d','#9e9bcf'),null,boat+1,water-8,boat+5,water-2,boat+1,water-2);
 r(k,boat-7,water,14,1);r(k,boat-5,water+1,10,1);
 r('#d06d54',boat-4,water,8,1);
 r(foam,boat-7,water+2,6,1);r(foam,boat+4,water+1,4,1);
 r(foam,boat+8,water+2,2+Math.floor(t*1.5)%3,1);
 r(choose('#a0ddf5','#7174b4'),boat-2+Math.sin(2*t),water+4,4,1);
 // Headland, roofs, and striped lighthouse
 f('#6f5893',null,199,75,229,66,238,63,258,63,268,51,286,48,294,42,310,41,320,77);
 f('#454576',null,207,78,224,70,237,67,259,67,270,56,283,54,300,45,312,43,312,78);
 for(let i=0;i<34;i++){
   const x=232+Math.round(rnd()*74),y=Math.round(66-(x-232)*.29+rnd()*5);
   o(choose('#326875','#303865'),x,y,6,4);r('#53888a',x-2,y-4,4,1);
 }
 function home(x,y){
   r(k,x,y,12,8);r('#f0a679',x+1,y,9,7);r('#ffe2aa',x+1,y,5,7);
   f('#ce4c50',k,x-2,y,x+3,y-5,x+8,y-5,x+12,y);
   r(k,x+3,y+2,2,4);r('#ffd362',x+7,y+2,2,2);
 }
 home(245,58);home(263,54);home(283,47);
 f('#fff0c1',k,225,62,227,41,234,41,236,62);
 r('#db5553',227,46,8,5);r('#995270',232,52,3,10);r('#b7364b',232,46,3,5);
 r(k,224,40,13,3);r(k,226,34,9,7);r('#ff9742',227,35,7,5);r('#fff99b',228,35,3,4);
 f('#c2454c',k,224,34,230,29,236,34);r(k,230,26,1,4);
 if(night){
   // Shortening and widening the beam suggests the beacon rotating in depth.
   const angle=t*.63+.9,dx=Math.round(34*Math.sin(angle)),dy=Math.round(3*Math.cos(angle));
   const width=Math.round(Math.abs(dx)*.135),tip=230+dx,level=37+dy;
   if(width>0){
     f('#fff1ae31',null,230,36,tip,level-width,tip,level+width,230,38);
     p('#ffe8a48d',230,37,tip,level);
   }
   if(Math.cos(angle)>.9)star(230,37,'#ffe680',Math.cos(angle)>.98?4:2);
 }
 for(let i=0;i<24;i++)r('#93bece',202+rnd()*100,75+rnd()*6,3+Math.floor(rnd()*8),1);
 // Gliding gulls or stars
 if(!night)for(let j=0;j<3;j++){
   const x=164+Math.floor(18*Math.sin(t*.28)+j*11),y=Math.floor(25+Math.sin(t+j)*2)+j%2*7;
   const tip=Math.floor(t*2+j)%3===1?0:2;
   p('#503e68',x-3,y-tip,x-1,y-1,x,y,x+1,y-1,x+3,y-tip);
 }
 // Window arch and wood mullions
 if(!framed)return;
 const arc=x=>Math.round(41-37*Math.sqrt(Math.max(0,1-((x-192)/120)**2)));
 for(let x=67;x<317;x++){
   const y=arc(x);
   r('#341f3d',x,0,1,y+3);if(y>8)r('#905055',x,y-6,1,5);
   r('#ef9964',x,y,1,2);
 }
 for(const x of [76,132,209,271,302]){
   r(k,x,0,5,117);r('#985354',x+1,0,2,116);r('#f5a05b',x+3,0,1,116);
 }
 for(const y of [82,111]){
   r(k,64,y,256,6);r('#f3aa66',64,y+1,256,1);r('#8d4c4e',64,y+2,256,2);
 }
 for(let x=70;x<=300;x+=21)r('#613447',x,87,3,25);
 r('#4b2a45',62,117,260,31);
 for(let i=0;i<14;i++){r('#68364b',69+i*19,119,16,28);r('#99504d',69+i*19,120,1,28)}
 r(k,68,112,248,6);r('#c87146',68,113,248,3);r('#ffc363',68,113,248,1);
}

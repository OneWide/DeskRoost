// Growth sprites in the room's native pixel grid. All timings are at 8 fps.
import {pen} from './lib/pixel.mjs';
import {drawGuest} from './lib/cast.mjs';

const ink='#271837', cream='#fff1bf', gold='#ffd76e', pink='#fc6b71', apricot='#e88a39';
const yellow='#ffcd46', blue='#395d9a', bronze='#8b4440', red='#d93b54';
const wave=(frame,period,amplitude=1)=>Math.round(amplitude*Math.sin(frame*2*Math.PI/period));
function at(i,poses){
 const n=poses.findIndex(([t])=>t>=i);
 if(n<0)return poses[poses.length-1].slice(1);
 if(!n)return poses[0].slice(1);
 const a=poses[n-1],b=poses[n],u=(i-a[0])/(b[0]-a[0]);
 return a.slice(1).map((v,j)=>Math.round(v+(b[j+1]-v)*u));
}

// Tick, lean X/Y, elbow X/Y, hand X/Y. The little dip before rising and
// one-beat offset in the hands make this a long stretch rather than a wave.
const poseKeys=[
 [0,0,0,15,23,15,23], [2,0,2,17,22,18,17],
 [4,0,0,22,19,28,8], [6,-1,-2,26,12,36,0],
 [9,-2,-5,23,3,30,-12], [11,-2,-5,22,2,27,-14],
 [14,1,-5,22,2,28,-13], [16,2,-4,24,5,34,-9],
 [18,1,-2,26,12,36,1], [20,0,1,21,19,25,12],
 [22,0,0,16,23,17,22], [23,0,0,15,23,15,23]
];
export function stretch(c,X,Y,i,guest='codex',pair=false,compact=false){
 const {oval:o,rect:r,path:p,mirror:mirror,sparkle:star}=pen(c);
 const stars=guest==='gemini';
 const [lean,lift]=at(i,poseKeys),x=X+lean,y=Y+(stars?Math.max(-3,lift):lift);
 drawGuest(c,guest,x,y,i/8,true,i>1&&i<21?'end':'idle');
 c.save();c.translate(x,y);
 if(i>=7&&i<=16){
   o('#ac465d',0,7,2,i>8&&i<15?2:1);r('#ff8789',-1,8,3,1);
 }else if(i>1&&i<21)p('#a84465',-2,6,-1,7,1,7,2,6);
 for(const d of [-1,1])mirror(d,()=>{
   let [,,ex,ey,hx,hy]=at(i-(d===-1?1:0),poseKeys);
   if(pair){
     // Both hands stay inside this place, regardless of seat order.
     ex=Math.min(ex,(compact?15:21)-lean*d);hx=Math.min(hx,(compact?16:23)-lean*d);
     if(i>=7&&i<=17)hy-=compact?7:3;
   }
   // Two articulated sleeves, shaded on the underside, with a ribbed cuff.
   const sleeve=(x1,y1,x2,y2,w,color)=>{
     const n=Math.max(1,Math.abs(x2-x1),Math.abs(y2-y1));
     for(let j=0;j<=n;j++)o(color,Math.round(x1+(x2-x1)*j/n),Math.round(y1+(y2-y1)*j/n),w,w);
   };
   const wx=Math.round(.73*hx+.27*ex),wy=Math.round(.73*hy+.27*ey);
   const blue=guest==='dsh';
   for(const [w,col] of [[5,ink],[4,stars?'#362476':blue?'#19387a':'#b2a0e2'],[3,stars?'#7451d2':blue?'#4166b5':'#fff6ff']]){
     sleeve(14,17,ex,ey,w,col);
     sleeve(ex,ey,wx,wy,w,col);
   }
   o(ink,wx,wy,5,4);o(stars?'#99efff':blue?'#e8f9ff':'#8865d1',wx,wy,4,3);r(gold,wx+2,wy,2,2);
   o(ink,hx,hy,4,4);o('#ffae8f',hx,hy,3,3);o('#ffddb8',hx,hy-1,3,2);
   r('#f49881',hx-2,hy+1,3,1);r('#fff7d7',hx-1,hy-2,2,1);
   if(stars && i>=6 && i<18)star(hx-1,hy-7-wave(i,12,2),d>0?'#83e9ff':'#feb0f5',2);
   if(!pair&&i>=8&&i<16){
     const a=i-8;
     star(hx+8+Math.floor(a/2),hy-3-a,a<4?gold:cream,a<4?2:1);
     if(a<4)p(gold,hx+5,hy-6,hx+8,hy-10);
   }
 });
 c.restore();
}

function snakeHead(c,x,y,size,closed){
 const {oval:o,rect:r,path:p}=pen(c);
 const h=size-2;
 o(ink,x,y,size+1,h+1);o(apricot,x,y,size,h);o(yellow,x-1,y-1,size-1,h-1);
 r('#fff19c',x-size+2,y-h+1,3,1);r(blue,x-size,y-1,size-2,2);
 r('#ffeb86',x,y+h-1,size-2,1);r(bronze,x+size-1,y);
 r('#fc855c',x-1,y+1,3,1);
 if(closed)p(ink,x+1,y-1,x+2,y,x+4,y);
 else {r(ink,x+2,y-2,2,3);r('#fff',x+2,y-2)}
}
function dream(c,i,x,y){
 const {path:p}=pen(c),u=i%24;
 if(u<20){
   const a=x+Math.floor(u/7),b=y-Math.floor(u/3);
   p(ink,a-1,b,a+3,b,a,b+3,a+3,b+3);
   p('#aaf6ff',a,b-1,a+3,b-1,a,b+2,a+3,b+2);
 }
}
function hatch(c,i,sleep){
 const {rect:r,oval:o,path:p,poly:f,sparkle:star}=pen(c);
 const x=86+(!sleep&&i<6?wave(i,4):0),y=109;
 // The exposed hatchling loops from 8 to 37 without re-closing the shell.
 const peek=sleep?2:i<8?Math.max(0,(i-3)*2):i<=37?9+wave(i-8,15):Math.max(0,9-(i-37));
 o(ink,86,117,9,1);o(ink,x,y,8,9);o('#db8756',x,y,7,8);o(cream,x-1,y-1,6,7);
 if(peek){
   o(ink,x,y-1,6,4);o(bronze,x,y-1,5,3);
   r(ink,x-3,y-peek,6,peek+3);r(yellow,x-2,y-peek,4,peek+3);
   snakeHead(c,x+1,y-peek+1,5,sleep||i===25);
   // A fragment remains on the hatchling's head.
   f(cream,ink,x-4,y-peek-2,x-3,y-peek-6,x+1,y-peek-7,x+5,y-peek-5,x+5,y-peek-3,x+2,y-peek-4,x,y-peek-2,x-2,y-peek-4);
   r('#5c86c5',x-2,y-peek-5,2,2);
   f(cream,null,x-7,y-2,x-3,y+1,x,y-1,x+3,y+1,x+6,y-2,x+6,y+3,x+4,y+6,x-4,y+6,x-7,y+3);
   p(ink,x-8,y-3,x-3,y+1,x,y-1,x+3,y+1,x+7,y-3);
 }else{
   p(ink,x-6,y-4,x-3,y-1,x,y-3,x+4,y,x+7,y-2);
   r('#5c86c5',x-2,y-7,3,2);
 }
 r('#527bb5',x-6,y+1,3,3);r('#5b7acc',x+1,y+4,3,2);r('#ffb768',x+5,y+1,2,2);
 if(sleep)dream(c,i,x-11,y-8);
 else if(i<12||i>33)star(x-10,y-7+wave(i,8),gold,i<8?2:1);
}

export function lantern(c,i,sleep){
 const {rect:r,path:p,oval:o,poly:f,sparkle:star}=pen(c);
 // Local desk light, inside the mini-crop. The snake coils around its base.
 o(ink,75,119,8,3);o('#b04a48',75,119,7,2);r(gold,70,118,10,1);
 r(ink,71,95,5,24);r('#bd6947',72,96,3,21);r(gold,73,97,1,15);
 r(ink,69,87,10,11);r('#f17a45',70,88,8,9);r(sleep?'#efa95a':gold,71,89,6,7);
 f('#b8394a',ink,66,88,72,82,75,82,81,88);r('#f87454',70,86,8,1);
 r(ink,72,80,3,3);r(gold,73,81);r(cream,72,84,3,1);
 if(!sleep){
   star(74,92,cream,2+wave(i,16));
   const t=i%24,x=84+wave(t,24,2),y=91+wave(t+6,24,4);
   star(x,y,cream,t%12<5?2:1);
   if(t<8)p(gold,x-1,y+4,x-2,y+5);
 }
}

// A small notebook opens above the stack so that Java's cup and the main
// notebook on the opposite side of the laptop can remain on the desk.
function book(c,i){
 const {poly:f,path:p,rect:r}=pen(c);
 const h=Math.min(6,Math.max(0,(i-1)*2),Math.max(0,(23-i)*2));
 if(!h)return;
 f('#733958',ink,86,122,94,120,104,122,105,126,95,125,85,126);
 f(cream,ink,86,124-h,94,125-h,102,124-h,104,125,95,124,85,125);
 p('#b76d4a',94,125-h,95,124);
 if(h>=4){r('#bc7951',88,120,4,1);r('#bc7951',97,121,4,1);r('#bc7951',88,122,3,1)}
}
export function snake(c,i,pose,lamp){
 if(pose==='Egg'||pose==='EggSleep'){hatch(c,i,pose==='EggSleep');return}
 const {rect:r,oval:o,path:p,poly:f,sparkle:star}=pen(c);
 const sleep=pose==='Sleep',give=pose==='Give',ribbon=give||pose==='Ribbon';
 if(lamp)lantern(c,i,sleep);
 const base=lamp?77:86,side=lamp?1:-1,w=lamp?10:11;
 // Coil, with the same golden scales and three blue markings as v0.4.
 o(ink,base,114,w+1,4);o(apricot,base,114,w,3);o(yellow,base,113,w-1,2);
 o(bronze,base,114,w-5,1);
 for(let j=-1;j<=1;j++)r(blue,base+6*j-1,115,3,2);
 if(sleep){
   snakeHead(c,base+3,109+wave(i,24),6,true);dream(c,i,lamp?85:76,102);return;
 }
 const pull=lamp?wave(i+5,24,2):wave(i,48);
 let x=lamp?83+pull:84+pull,y=lamp?102+wave(i,24,2):102+wave(i,24);
 if(give){
   [x,y]=at(i,[[0,lamp?85:84,102],[4,83,98],[7,84,101],[12,87,108],[14,87,108],[17,84,102],[20,83,100],[23,lamp?85:84,102]]);
 }
 // Neck anchored to the coil. A different bend lets the lamp snake track
 // the firefly instead of sliding along the stack.
 const u=base+side*4;
 f(yellow,ink,u-3,114,u-3,109,x-4,y-1,x+2,y+1,u+2,110,u+2,114);
 p('#ffe58b',u,113,u,109,x-2,y+2);r(blue,u-2,110,3,2);
 snakeHead(c,x,y,6,give?(i===13||i===14):i===21||i===39);
 if(give)book(c,i);
 if(ribbon){
   if(!give||i<=14){
     const tip=give?95:x+10+wave(i,16,2),bottom=give?y+15:y+13;
     f(red,ink,x+6,y+1,x+9,y+1,tip+3,bottom,tip,bottom-2,tip-2,bottom);
     p('#ff9983',x+7,y+2,tip,bottom-4);r(gold,x+8,y+4,2,1);
   }else if(i<23){
     f(red,ink,93,118,96,118,98,128,96,126,94,128);r(gold,94,120,2,1);
   }
   if(give&&i>=13&&i<=21){
     star(96,114-(i-13),gold,i<19?2:1);star(92,109-(i-13),cream,1);
   }else if(!give&&!lamp&&i%24<12)star(x-7,y-8+wave(i,12),gold,i%24<5?2:1);
 }else if(i%16<4)p(pink,x+7,y+1,x+9,y+2,x+10,y+1);
}

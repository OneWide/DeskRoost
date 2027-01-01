// All guests use their eye line as origin. Each brings a different activity
// to the table, so a change of seat never swaps tools or reactions.
import {pen} from './lib/pixel.mjs';
import {drawGuest} from './lib/cast.mjs';
import {motionKit} from './lib/actions.mjs';
import {stretch} from './growth.mjs';

const ink='#271837',gold='#ffd575',cream='#fff3cb',skin='#ffe0bd',ice='#9df2ff';
const round=Math.round;
const wave=(i,period,height=1)=>round(Math.sin(i*2*Math.PI/period)*height);

function laptop(c,i,phase){
 const {rect:r,oval:o,sparkle:star}=pen(c);
 r(ink,-18,15,37,20);r('#443565',-17,16,35,18);r('#66518e',-16,17,33,3);
 r('#c5aeef',-15,17,31,1);r(ink,-20,34,41,3);
 r('#b5a9da',-19,34,39,2);r('#7d689e',-4,34,9,1);
 r(phase==='wait'?gold:ice,13,31,2,1);
 if(phase==='tool'){
   for(const d of [-1,1]){
     const u=d*14,v=27+wave(i+2*d,8,2);
     r(ink,u-3,v-6,7,7);r('#a790d8',u-2,v-5,5,5);
     o(ink,u,v,4,3);o('#ffc8a4',u,v,3,2);r('#fff9db',u-1,v-1,2,1);
   }
   for(let j=0;j<3;j++){
     r('#242345',-9,21+j*4,18,3);
     r(j===1?cream:ice,-9,22+j*4,3+(i+j*5)%15,1);
   }
 }else{star(0,25,'#8de9ff',4);star(5,22,cream,1)}
}

function whale(c,i,phase,compact){
 const {rect:r,oval:o,poly:f,line:l,path:p,sparkle:star}=pen(c);
 const fast=phase==='tool'||phase==='start',rest=phase==='wait'||phase==='error';
 // A full scoop, lift, bite, two chews and release. At work there are two
 // complete bites in the time it takes to have one on a quiet afternoon.
 const bite=(i*(fast?2:1))%24;
 const scoop=!rest&&bite<12,chew=!rest&&bite>=11&&bite<20;
 const lift=scoop?Math.min(1,Math.max(0,(bite-3)/6)):0;
 const full=chew&&bite%4<2,happy=phase==='end',finish=phase==='stretch';
 const y=rest?1:happy?-2:scoop?round(1-3*lift):full?0:-1;
 const time=(i+5)/8;
 if(finish)stretch(c,0,0,i,'dsh',true,compact);
 else{
   drawGuest(c,'dsh',0,y,time,true,phase);
   // The small turquoise fluke pin stays visible even between two neighbors.
   f('#5dcff0',ink,9,y-16,9,y-20,12,y-19,14,y-16,16,y-19,19,y-19,18,y-15,15,y-14,14,y-11,13,y-14);
   r('#d2fffc',10,y-18,2,1);r(ice,16,y-17,2,1);
   // A little rice-grain blush. Each chew changes both the cheeks and lips.
   if(!rest){
     for(const d of [-1,1]){
       if(chew){
         const u=d*10;
         o('#e98682',u,y+7,full?5:4,full?4:3);
         o('#ffdeb8',u,y+6,full?5:4,full?4:3);
         r('#ff9388',u-2,y+6,5,2);r('#ffbf96',u-1,y+8,3,1);
       }
     }
     r(skin,-3,y+5,7,5);
     if(scoop&&bite>=7){
       o('#822743',0,y+7,3,2);r('#fb827c',-1,y+8,3,1);
     }else if(chew){
       if(full){p('#a44956',-2,y+7,0,y+8,2,y+7);r('#fcaf87',-1,y+9,3,1)}
       else{o('#a44956',0,y+7,1,1);r('#ff9481',0,y+8)}
       r('#fffdf1',5,y+8,2,1);r('#fff',6,y+7);
     }else p('#a03c53',-2,y+6,-1,y+7,0,y+6,1,y+7,2,y+6);
   }
 }
 // Steam curls rise from opposite sides without passing over her eyes.
 for(let n=0;n<2;n++){
   const a=(i+n*8)%16;
   for(let j=0;j<8;j++){
     const x=(n?-12:-17)+wave(i+2*j+n*7,16,1),z=20-Math.floor(a/2)-j;
     if(a+j<18)r(j===0?'#ffe5b5':j<5?'#fffde6':'#cfe7ff',x,z,j===2?2:1,1);
   }
 }
 // Generous heaps of white rice in a glazed cobalt bowl with wave motifs.
 o(ink,0,35,15,2);r('#7aa1dd',-7,33,15,3);r(cream,-6,34,13,1);
 f('#204d9f',ink,-17,20,17,20,15,26,12,30,7,34,-7,34,-12,30,-15,26);
 f('#438fd6',null,-15,23,14,23,9,30,-8,30,-13,27);
 o(ink,0,21,17,4);o('#81d4ee',0,21,16,3);
 for(const [x,h,w] of [[-12,20,4],[-8,18,5],[-3,17,5],[2,17,5],[6,18,5],[11,19,4],[13,21,3]]){
   o('#ccd8ee',x,h,w,4);o('#fffdf3',x,h,w,3);
 }
 r('#fffefb',-13,18,26,5);
 for(const [x,z] of [[-11,19],[-7,17],[-4,20],[0,17],[5,19],[8,17],[11,21],[-8,21],[1,21]]){
   r('#efdabc',x,z,2,1);r('#fff',x+1,z-1);
 }
 p(ink,-17,21,-14,23,-8,24,8,24,14,23,17,21);
 p(cream,-15,24,-8,25,8,25,15,24);
 p('#b3f6ff',-10,28,-7,27,-4,29,0,30,4,29,7,27,10,28);
 r(ice,-3,32,7,1);star(0,28,cream,1);
 if(finish)return;
 // A left hand steadies the bowl. The chopsticks pivot at the right hand,
 // opening slightly as they let the rice go.
 o(ink,-15,26,4,4);o('#ffbf96',-15,26,3,3);r(skin,-17,24,5,2);
 r('#e18776',-14,26,2,1);
 const release=chew?Math.min(1,(bite-11)/3):1;
 const u=scoop?round(2-lift):chew?round(2+3*release):4;
 const v=scoop?round(18-12*lift):chew?round(7+7*release):15;
 const hand=scoop?round(17-3*lift):chew?round(14+4*release):17;
 const h=scoop?round(11-2*lift):chew?round(9+2*release):10;
 const end=hand+5,high=h+round(4*(h-v)/(hand-u));
 l(ink,u,v,end,high-2);l('#a64d35',u,v+1,end,high-1);
 l(ink,u,v+2,end,high+2);l('#e49045',u,v+3,end,high+3);
 r(gold,end-2,high-2,2,1);r(gold,end-2,high+2,2,1);
 if(scoop&&bite>2){
   o('#e2ceac',u,v+1,3,2);o('#fff',u,v,3,1);r('#fffdf3',u-1,v-2,2,1);
   r('#fff',u+2,v-1);r('#f6f6ff',u-2,v+2);
   if(bite>=5&&bite<=8)r('#fffdeb',u-2,v+4,2,1);
 }
 r(ink,hand-2,h+1,6,9);r('#2d4399',hand-1,h+2,4,7);r(ice,hand-1,h+4,4,1);
 o(ink,hand,h,4,3);o('#ffc6a8',hand,h,3,2);r(cream,hand-1,h-1,3,1);
 if(fast&&chew)star(-19,y+6,gold,bite<15?2:1);
}

// A brass orrery projects a ringed planet above its lens. Split the orbit
// into far and near passes so both moons can move behind and in front of it.
function orrery(c,i,phase){
 const {rect:r,oval:o,path:p,mirror,sparkle:star}=pen(c);
 const wait=phase==='wait',error=phase==='error',raised=phase==='stretch';
 const active=phase==='start'||phase==='tool',lit=active||raised||phase==='end';
 const orbit=wait||error?0:i*(phase==='tool'?3:lit?2:1);
 const thinking=phase==='start';
 const y=error?26:wait?22:thinking?18+wave(i,16,2):lit?20+wave(i,16,2):23+wave(i,24);
 const brass='#c7764c',navy='#211e50',cyan='#7dfff5',rose='#ff9fd9';
 const glow=error?'#fb7968':wait?gold:cyan;
 // Two engraved tiers, ticks and a recessed glass lens.
 o(ink,0,34,17,4);o('#9d4461',0,33,16,3);r(brass,-13,34,27,2);
 o(ink,0,32,16,4);o(gold,0,32,15,3);o(navy,0,32,13,2);
 for(const x of [-11,-7,-3,3,7,11])r(cream,x,35,1,2);
 o('#473993',0,32,10,1);r(glow,-7,32,15,1);r(cream,-3,32,7,1);
 r(ink,-3,34,7,4);r(brass,-2,35,5,2);star(0,35,glow,1);
 if(thinking){
   // A rising column suspends the planet clear of the lens. The two
   // broken arcs stand out even against a neighboring guest at 1x.
   for(let d of [-1,1]){
     const step=(i+(d>0?4:0))%8;
     p('#358fd2',d*8,32,d*6,29,d*5,23);
     p(cyan,d*7,32-step,d*6,31-step,d*5,29-step);
     r(cream,d*6,30-step,1,2);
   }
   r(cyan,-7,31,15,2);r('#fff',-4,31,9,1);
 }
 if(lit)for(let n=0;n<3;n++){
   const t=(n*4+i)%12;
   r(n===1?rose:glow,(n-1)*(4+Math.floor(t/3)),31-t,1,2);
 }
 // A tilting orbit. The same angle drives the hands and the two moons.
 const tilt=wave(orbit+4,48,3);
 function point(a){
   const angle=a*Math.PI/24;
   return [round(11*Math.cos(angle)),y+round(3*Math.sin(angle)-tilt*Math.cos(angle))];
 }
 for(const near of [false,true]){
   const offset=near?0:24;
   for(let j=0;j<24;j++){
     const [x,v]=point(offset+j),[u,w]=point(offset+j+1);
     p(near?gold:'#a55f87',x,v,u,w);
   }
   for(const index of [0,1]){
     const angle=(orbit+index*24)%48;
     if((angle<24)!==near)continue;
     const [x,v]=point(angle),col=index===0?rose:glow;
     if(lit){
       for(let k=1;k<=3;k++){
         const [a,b]=point(angle-k*2);
         r(col,a,b-1,1,1);
       }
     }
     o(ink,x,v,2,2);o(col,x,v,1,1);r('#fff',x,v-1);
   }
   if(near)break;
   // The shadow falls to the lower right, even as the planet rises.
   o(ink,0,y,6,6);o(error?'#a44356':'#4936a5',0,y,5,5);
   o(error?'#ed735c':'#568fff',-1,y-1,4,4);
   p(error?'#ffc36e':'#69faf9',-5,y,-2,y-1,0,y-1,3,y-3);
   r(error?'#ffd0a2':'#62dcff',-3,y-3,5,1);
   r('#fffad5',-3,y-3,2,2);r('#fff',-1,y-4);
   r('#c48af7',1,y+3,3,1);r('#efd6ff',3,y+2,2,1);
 }
 if(raised)return;
 for(const d of [-1,1])mirror(d,()=>{
   const u=16+(lit?wave(orbit+d*9,48):0),v=thinking?17-d*tilt:lit?21-d*tilt:wait?22:27;
   // Sleeves follow from bent elbows to the wrists. Turn each hand inward
   // beneath a floating star, with the thumb on the outside.
   o(ink,16,27,4,4);o('#5939b7',16,27,3,3);
   r(ink,u-3,v,7,29-v);r('#7451d2',u-2,v+1,5,27-v);
   o(ink,u,v+3,4,2);r('#8edcff',u-3,v+3,7,1);r(cream,u-1,v+3,2,1);
   o(ink,u,v,4,3);o('#ffb292',u,v,3,2);r(skin,u-2,v-1,5,2);
   if(lit||wait){
     p(ink,u-2,v-2,u-4,v-3,u-5,v-3,u-5,v-1,u-3,v+1);
     p(skin,u-4,v-2,u-3,v-1,u-2,v);r(skin,u+2,v-2,1,2);
     if(lit)star(thinking?u:u-3,v-6,d<0?rose:cyan,(thinking?2:1)+(i%8<3?1:0));
   }
 });
}

function thought(c,i){
 const {rect:r,poly:f,oval:o,path:p,sparkle:star}=pen(c);
 // The dark rim reads on the sunset, the cyan rim on a transparent
 // mini window. All three dots remain visible throughout the wave.
 const y=-60+wave(i,16);
 f('#73f9ff',ink,-17,y+4,-13,y,13,y,17,y+4,17,y+14,13,y+18,4,y+18,0,y+22,-4,y+18,-13,y+18,-17,y+14);
 f('#293470',null,-15,y+5,-12,y+2,12,y+2,15,y+5,15,y+13,12,y+16,3,y+16,0,y+19,-3,y+16,-12,y+16,-15,y+13);
 r('#eeffff',-10,y+1,20,1);
 for(let j=0;j<3;j++){
   const t=(i+12-j*4)%12,x=(j-1)*9,v=y+11-[2,4,5,3,1,0,0,0,0,0,0,0][t];
   o('#171d45',x,v+1,3,3);
   o(t<4?'#ffcf56':'#aaffff',x,v,3,3);
   r('#fff',x-1,v-2,2,2);
 }
 const d=i%12<6?1:-1;
 star(18*d,y+4,'#ffef86',2);p('#ffef86',-17*d,y+13,-19*d,y+15);
}

function stargazer(c,i,phase,compact){
 const {rect:r,path:p,poly:f,sparkle:star}=pen(c);
 const active=phase==='tool'||phase==='start';
 const y=phase==='error'?2:phase==='end'?-2:wave(i,active?16:24)-(active?1:0);
 if(phase==='stretch')stretch(c,0,0,i,'gemini',true,compact);
 else{
   // The ends of the locks trail the head and lift under the field.
   for(const d of [-1,1]){
     const tip=y+wave(i+d*3,24,2)+(active?-2:6);
     f('#6743cb',ink,d*16,y,d*21,y+7,d*25,tip+5,d*26,tip+1,d*24,tip-2,d*28,tip,d*29,tip+5,d*27,tip+9,d*21,y+15,d*16,y+9);
     p('#a891ff',d*20,y+9,d*23,y+10,d*26,tip+6,d*27,tip+2);
     r(d<0?'#ffb0fc':ice,d*26,tip+4,1,3);
   }
   drawGuest(c,'gemini',0,y,i/8,true,phase);
   for(const d of [-1,1]){
     const shimmer=d<0?'#ffc0f8':'#8cfff4',sway=wave(i+3*d,16);
     p(shimmer,d*9,y-21,d*15,y-27,d*19,y-28);
     p('#5839b7',d*16,y+6,d*(17+sway),y+10,d*14,y+14);
     p('#b994ff',d*17,y+5,d*(18+sway),y+10,d*15,y+14);
     r(shimmer,d*(17+sway),y+11,1,2);
     // A pair of glints travel along the fringe on alternate beats.
     if((i+(d<0?12:0))%24<6)star(d*11,y-14,shimmer,1);
   }
   for(const [x,v,col] of [[-10,y-8,'#ffb0fc'],[12,y-10,'#77fff5'],[0,y-29,ice]]){
     const size=x<0?2:x>0?3:4;
     f(col,'#4b399a',x-size-1,v,x-1,v-1,x,v-size-1,x+1,v-1,x+size+1,v,x+1,v+1,x,v+size+1,x-1,v+1);
     star(x,v,col,size);r('#fff',x,v-1,1,3);
     if(i%12<5)r('#fff',x-1,v,3,1);
   }
 }
 orrery(c,i,phase);
}

export function guest(c,i,phase,id,compact=false){
 const t=i/8;
 if(id==='dsh')whale(c,i,phase,compact);
 else if(id==='gemini')stargazer(c,i,phase,compact);
 else{
   if(phase==='stretch')stretch(c,0,0,i,'codex',true,compact);
   else drawGuest(c,'codex',0,0,t,false,phase);
   laptop(c,i,phase);
 }
 if(id==='gemini'&&phase==='start')thought(c,i);
 else if(phase!=='idle'){
   c.save();c.translate(0,-114);
   motionKit(c,t).signal(0,phase==='stretch'?'end':phase);
   c.restore();
 }
}

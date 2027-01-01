import {pen} from './pixel.mjs';
// Small deliberate gestures on the 384 by 216 grid, including a neutral
// desk robot for calls where the connector could not establish a model.
export function motionKit(c,t){
 const {rect:r,oval:o,poly:f,line:l,path:p,sparkle:star}=pen(c);
 const k='#2b1a3a',ice='#85fbef',gold='#ffd470',paper='#fff6d0',rose='#ff7867';
 const tick=Math.floor(t*7);
 function guestBot(x){
   const y=104+Math.round(Math.sin(t*2));
   o(k,x,y+25,13,11);o('#6689b2',x,y+25,11,9);r(ice,x-3,y+22,7,3);
   r(k,x,y-19,2,9);o('#ff946a',x,y-19,3,3);r(paper,x-1,y-20,2,2);
   for(const a of [-20,16]){r(k,x+a,y,6,11);r('#588abc',x+a+1,y+1,4,8)}
   r(k,x-16,y-9,33,27);r('#bde1df',x-15,y-8,31,24);r('#809cc4',x-13,y+13,27,3);
   r(k,x-12,y-4,25,15);r('#293a62',x-11,y-3,23,13);
   for(const u of [-6,5])r(ice,x+u,y+1,3,tick%24===2?1:5);
 }
 function signal(x,phase){
   const y=55+Math.round(1.4*Math.sin(t*3));
   const accent=phase==='wait'?gold:phase==='error'?rose:phase==='end'?ice:'#fcf2de';
   f(accent,k,x-11,y,x+11,y,x+14,y+3,x+14,y+15,x+11,y+18,x+3,y+18,x,y+21,x-3,y+18,x-11,y+18,x-14,y+15,x-14,y+3);
   r(paper,x-10,y+1,19,1);
   if(phase==='tool'){
     // Two angle brackets and a moving cursor.
     p(k,x-6,y+5,x-10,y+9,x-6,y+13);p(k,x+6,y+5,x+10,y+9,x+6,y+13);
     l('#3d8396',x+2,y+4,x-2,y+14);if(tick%5<=2)r('#409e92',x+4,y+14,6,1);
   }else if(phase==='wait'){
     r('#8b382d',x-1,y+4,3,7);r(k,x-1,y+12,3,3);
     if(tick%7<=3){star(x-17,y+6,gold);star(x+17,y+12,paper)}
   }else if(phase==='error'){
     for(let i=-1;i<=1;i++){l(k,x-4,y+5+i,x+4,y+13+i);l(k,x+4,y+5+i,x-4,y+13+i)}
   }else if(phase==='end'){
     for(let i=-1;i<=1;i++)p('#225667',x-6,y+9+i,x-2,y+13+i,x+6,y+5+i);
     for(let i=0;i<7;i++){
       const dx=x+(i%2?1:-1)*(18+Math.round(6*Math.sin(i+t*2)));
       const dy=y+20-((tick+i*5)%26);
       star(dx,dy,i%2?gold:ice,i%2?1:2);
     }
   }else{
     for(let j=-1;j<=1;j++){
       const n=tick%6===2*j+2;
       o(n?'#c0634a':'#4b3659',x+j*7,y+(n?7:10),2,2);
     }
   }
 }
 function penStroke(x,progress){
   const a=Math.floor(progress*12),u=x+3+a,v=144+(a%4<2?1:0);
   r('#723759',x+3,145,a+1,1);l(k,u,v,u+13,v-20);
   f('#c5304d',k,u+6,v-11,u+7,v-17,u+14,v-24,u+14,v-18,u+10,v-13);
   l('#ffbd66',u+5,v-10,u+12,v-18);r(gold,u+3,v-6,3,2);
 }
 function workingHands(x,phase,i){
   if(phase!=='tool'&&phase!=='start'&&phase!=='model')return;
   for(const d of [-1,1]){
     const u=x+d*20,v=146+Math.round(Math.sin(t*(phase==='tool'?18:5)+i+d)*2);
     o(k,u,v,4,3);o('#ffca9f',u,v,3,2);r('#fff0d1',u-1,v-1,2,1);
   }
   for(let a=-1;a<=1;a++){r('#234967',x-9,131+(a+1)*4,19,3);r(ice,x-9,131+(a+1)*4,3+(tick+11*a+20)%14,1)}
 }
 function nibble(x,phase){
   const n=(t%5.2)/5.2,reach=phase==='wait'||phase==='error'?0:Math.max(0,Math.sin((n-.25)*Math.PI*2))**2;
   const u=x+3+Math.round((1-reach)*6),y=136-Math.round(17*reach);
   l(k,u,y,x+19,128);l('#8d4d36',u+1,y+2,x+20,130);
   o(k,x+17,130,3,3);o('#ffcc9b',x+17,130,2,2);
   if(reach>.12){o('#dcafb0',u,y,3,2);o('#fff7e0',u-1,y-1,3,2)}
 }
 return {guestBot,signal,workingHands,penStroke,nibble};
}

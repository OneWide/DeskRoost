import {pen} from './pixel.mjs';
// Original 68 px portraits. Palette order is outline shadow, fringe, light, rim, iris, outfit, trim.
const outfits={
 codex:'8071ae b8a5ea e5e1ff fffefb a46cce fff6ff 9573e6',
 dsh:'20215c 263881 405ec1 79b5ff 398fe5 243473 f8fcff',
 gemini:'472a89 6743cb 8875fc e196ff 46b6ff 3b2e88 9ceeff'
};
export function drawGuest(c,id,X,Y,t=0,short=false,phase='idle'){
 if(!Object.hasOwn(outfits,id))return;
 const {rect:r,path:p,oval:o,poly:f,mirror:m,sparkle:star}=pen(c);
 const [shade,base,hair,hi,eye,coat,trim]=outfits[id].split(' ').map(s=>'#'+s);
 const k='#271837',sk='#ffe0bd',bl='#f69888',w='#fff7e8',ice='#72fbff';
 const both=fn=>[-1,1].forEach(d=>m(d,fn));
 const frame=Math.floor(t*6),blink=(frame+id.length*7)%31===3;
 const happy=phase==='end',working=phase==='tool';
 const duck=happy?-Math.max(0,Math.round(4*Math.sin(t*6))):phase==='error'?2:
    working?Math.round(Math.sin(8*t)):Math.round(Math.sin(t*1.8+X)*.8);
 c.save();c.translate(X,Y+(short?0:duck));
 if(id==='dsh'){
   const flick=Math.round(2*Math.sin(t*(working?5:2.5)));
   f('#2853af',k,14,21,23,18,27,12,24,8,23,4+flick,28,6+flick,30,9,34,5+flick,36,5+flick,35,10,30,14,28,21,24,24,14,25);
   p(ice,24,7+flick,28,9+flick,30,11,34,7+flick);
 }else if(id==='codex'){
   both(()=>{
     f(base,k,10,18,19,6,27,3,26,11,28,15,23,14,18,20);
     p(hi,18,9,25,5,23,9);
   });
 }else if(id==='gemini'){
   both(()=>{
     f(hair,k,4,-19,17,-29,21,-29,19,-9,15,-5);
     f('#ea8394',shade,10,-18,19,-27,17,-11);
   });
 }
 // Back hair, shoulders, ribbon and fringe behind the face.
 both(()=>{
   f(base,k,2,-22,16,-17,19,-7,18,0,22,8,20,13,24,17,21,22,15,22,9,17,6,9,-1,6);
   p(hair,17,1,18,6,16,10,18,15,22,17,20,19,17,19);
   p(shade,19,4,19,9,18,10,19,13);
 });
 f(coat,k,-17,29,-17,19,-14,14,-6,10,6,10,14,14,17,19,17,29);
 f(trim,k,-10,13,0,12,10,13,6,19,0,22,-6,19);
 f(w,null,-5,13,5,13,0,18);
 both(()=>{
   f(id==='dsh'?w:trim,shade,0,19,5,17,6,21,2,22);
   r(base,13,18,2,8);r(hi,11,15,2,3);
 });
 r(k,-1,19,3,4);r(trim,0,19,1,3);
 if(id==='dsh'){r('#fff7ec',-7,23,15,7);r('#415498',0,24,1,2)}
 // Head.
 o(k,0,-7,20,18);o(base,0,-7,19,17);
 o(hair,-1,-10,18,14);o(sk,0,0,15,12);
 f(sk,k,-15,-3,15,-3,14,5,10,10,5,12,-5,12,-10,10,-14,5);
 r(sk,-14,-4,29,7);
 both(()=>{
   r('#ffc191',4,7,7,2);r(bl,9,6,4,2);r('#ffd3a8',10,6,1,1);
   if(happy){p(k,4,3,7,0,8,0,11,3);p(k,4,4,7,1,8,1,11,4)}
   else if(phase==='error'){p(k,4,0,10,3,4,5);r('#86cafa',10,4,1,3)}
   else if(blink){p(k,4,3,6,2,10,2,11,3);r(k,5,3,6,1)}
   else {
     o(w,7,1,4,4);r(k,5,-2,6,6);r(eye,6,1,4,4);
     r(shade,6,-1,4,2);r(k,7,-2,2,5);r(hi,6,4,3,1);
     r('#fff',6,-1,2,2);r('#fff',9,2,1,1);
     r(k,4,-3,7,2);r(k,10,-2,2,2);r(k,11,-3,2,1);
     p('#955668',5,-5,10,-6);
   }
 });
 if(phase==='wait'){o('#963859',0,7,1,1);r('#ffc783',0,7)}
 else if(id==='dsh'){p('#a03c53',-2,6,-1,7,0,6,1,7,2,6);r('#ff9c8d',13,8,1,1)}
 else if(id==='codex'){r('#a84465',-1,7,3,1)}
 else{p('#963c5c',-2,6,2,6,1,8,-1,8,-2,6);r('#ff8886',-1,7,3,1)}
 // Side locks, ear fins and hair shine.
 both(()=>{
   f(hair,k,13,-13,18,-14,19,-8,16,0,18,6,15,12,13,12,14,7,12,2,14,-4,10,-7);
   p(hi,16,-11,16,-7,14,-4);p(shade,17,-6,15,1,16,6,15,8);
   r(hi,14,1,1,3);
   if(id==='dsh'){
     f(base,k,13,-9,22,-5,26,-5,23,-1,19,1,15,-1);
     p('#91d5ff',16,-6,21,-4,24,-4);p('#486dce',19,-2,22,-2);
   }
 });
 f(hair,shade,-17,-12,-10,-20,6,-21,16,-15,14,-5,10,-7,8,-12,8,-5,5,-6,3,-9,1,-4,-2,-2,-2,-10,-8,-5,-8,-9,-13,-5,-14,-7);
 f(hair,null,-17,-13,-12,-19,0,-22,12,-20,16,-14,12,-10,-12,-11);
 p(base,1,-16,0,-9,-2,-6);p(base,8,-15,10,-10,12,-8);
 r(hi,-14,-14,3,2);r(hi,-11,-15,5,2);r(hi,-7,-13,3,1);r(hi,3,-14,2,1);r(hi,10,-14,3,2);
 if(id==='codex'){
   both(()=>{
     f('#e6deff',k,9,-19,10,-23,14,-27,15,-32,18,-29,19,-24,17,-18,13,-16);
     f('#b2a1e0',null,11,-19,16,-25,16,-30,18,-27,17,-21,15,-18);
     p('#fff',11,-21,15,-26,15,-30);
     p('#8571b1',12,-19,17,-20);r('#f1bc5c',14,-17,3,2);
   });
   p(k,-3,-24,-1,-28,3,-29,6,-27);p(hi,-2,-24,0,-27,3,-28);
   star(15,-10,'#f9bb64',3);r(hi,-8,-18,4,1);
 }else if(id==='dsh'){
   for(let i=-3;i<=3;i++){
     const u=i*4,v=-23+Math.floor(i*i*.5);
     o(k,u,v,3,3);o(w,u,v,2,2);r('#aec9ff',u-1,v+1,3,1);
   }
   p(shade,-14,-15,-8,-20,8,-20,14,-15);
   p(k,-2,-26,-1,-30,3,-32,7,-31,9,-28);p(hair,-1,-26,0,-29,3,-31,6,-30);
 }else if(id==='gemini'){
   star(0,-29,'#83e9ff',4);star(12,-10,ice,3);star(-10,-8,'#feb0f5',2);
 }
 c.restore();
}

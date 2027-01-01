import {pen} from './lib/pixel.mjs';
import {drawGuest} from './lib/cast.mjs';
import {motionKit} from './lib/actions.mjs';
import {port} from './lib/bay.mjs';
import {stretch} from './growth.mjs';
const k='#241731',edge='#48243c',ink='#35223f',ruby='#c3414c',oak='#ac5540',pine='#eb8850',trim='#ffbf68',butter='#fff0b9',sea='#378184',jade='#60cc91',cel='#acf779',royal='#4b4e9a',ice='#a8ffef';
const sin=Math.sin,M=Math.round;
function tools(c){
 const {rect:r,oval:o,poly:f,line:l,path:p,sparkle:star}=pen(c);
 function shelf(x,y,w,h=6){
  r(k,x,y,w,h);r(oak,x+1,y+1,w-2,h-2);r(trim,x+1,y+1,w-2,1);r(pine,x+2,y+2,w-4,1);r(edge,x+2,y+h-2,w-4,1);
  for(let i=3;i<w-6;i+=13)r(butter,x+i,y+1,3,1);
 }
 function plant(x,y,h=10){
   for(let j=-2;j<=2;j++){
    const a=x+j*2,b=y-h+Math.abs(j)*2;
    f('#266372',k,x,y-2,a-3,b+4,a+j,b,a+3,b+3,x+1,y-1);
    l(j%2?jade:'#8bd44f',a+j,b+1,x,y-3);
   }
   r(k,x-5,y-4,11,5);r(pine,x-4,y-3,9,3);r(trim,x-3,y-3,4,1);r(k,x-6,y-6,13,3);r('#e45e4c',x-5,y-5,11,2);
 }
 function ivy(x,y,n,flip=1){
   for(let j=0;j<n;j++){
    const a=x+M(sin(j*.28)*1.9);r(ink,a,y+j,2,2);
    if(j%4===0){const d=(j%8?-1:1)*flip;
     o(k,a+d*2,y+j,3,3);o(j%8?'#26847b':'#499965',a+d*2,y+j,2,2);
     r(j%8?jade:cel,a+2*d-1,y+j-1,2,1);r('#20576a',a+d*2,y+j+1,2,1);
    }
   }
 }
 function book(x,y,w,color){
   r(k,x,y,w,5);r(color,x+1,y+1,w-2,3);r('#ffe6a6',x+4,y+1,w-5,2);r(trim,x+2,y+1,1,2);
 }
 return {r,o,f,l,p,star,shelf,plant,ivy,book};
}
// No rectangular backing. The arch is cut on integer scanlines.
export function home(c,t,night,pair=false) {
 const {r,o,f,l,p,star,shelf,plant,ivy,book}=tools(c);
 let tick=Math.floor(t*4);
 const arch=(radius,top,base,col)=>{
  for(let j=-radius;j<=radius;j++){
    const y=M(66-(66-top)*Math.sqrt(1-(j/radius)**2));
    r(col,128+j,y,1,base-y);
  }
 };
 // Floating plinth, two copper inlays, woven mat.
 for(const [col,y,w,h] of [[k,145,100,15],[edge,144,102,13],[oak,143,103,11],[k,136,112,16],[pine,134,111,15],[trim,135,111,11],[oak,132,113,12]]){
   r(col,128-w,y,w*2,h);
 }
 f('#db8551',k,23,116,233,116,243,134,243,143,14,143,14,134);
 for(let j=0;j<4;j++)r('#844045',21-j*2,120+j*7,214+j*4,1);
 r(k,27,151,202,2);r('#6d3344',35,154,186,2);
 for(const x of [25,51,202,228]){r(k,x,145,5,6);r(trim,x+1,146,3,4);r(butter,x+2,147)}
 f('#762b46',k,74,129,182,129,203,151,54,151);f(ruby,trim,79,131,177,131,197,149,59,149);
 f('#9a364e',butter,85,133,171,133,187,146,68,146);
 for(let x=69;x<190;x+=7){r('#492343',x,151,3,4);r(trim,x,151,2,3)}
 arch(82,5,123,k);arch(80,7,121,oak);arch(79,8,121,trim);arch(77,10,121,oak);arch(74,13,121,edge);arch(72,15,121,trim);arch(71,16,121,k);
 c.save();c.beginPath();
 for(let j=-69;j<=69;j++){
   const y=M(66-48*Math.sqrt(1-(j/69)**2));
   c.rect(128+j,y,1,112-y);
 }
 c.clip();c.save();c.translate(pair?-102:-66,3);port(c,5+5*sin(t*.43),night,false);c.restore();
 if(pair){
   // The beacon peeks through the gap between the two seats. A smaller
   // moon/sun takes the west pane, above the dragon's left wing.
   o(night?'#ffdaaf':'#ffdf87',73,53,7,7);
   o('#fff6c9',73,53,6,6);
   if(night)o('#725caa',70,50,5,5);
 }
 c.restore();
 for(const x of [63,110,145,192]){
   const y=x===63||x===192?50:17;
   r(ink,x-1,y,4,97-y);r('#a44d46',x,y+1,2,95-y);r(trim,x+1,y+2,1,92-y);
 }
 r('#42243e',54,82,149,40);r('#784048',56,85,145,31);
 for(let i=0;i<12;i++){r('#9d544d',58+i*12,84,9,31);r('#c4704b',58+i*12,84,1,30)}
 shelf(52,81,152,7);shelf(51,106,154);
 // Keystone and soft strings of light on both shoulders.
 for(let d of [-1,1]){
   for(let j=0;j<42;j++){
     const x=128+d*(22+j),y=13+M(j*.6+8*sin(j/42*Math.PI));
     r(k,x,y,1,2);
     if(j%11===4){r(k,x,y,1,6);o(k,x,y+6,3,3);o('#fca150',x,y+6,2,2);star(x,y+6,(tick+j)%12<4?'#fff5a1':'#ffcf51',1)}
   }
 }
 f('#eb854e',k,118,6,121,2,135,2,138,6,134,14,122,14);f(edge,k,122,6,134,6,132,14,124,14);
 star(128,9,trim,3);
 ivy(56,39,28);ivy(62,35,13,-1);ivy(201,42,17);ivy(195,36,11);
 for(const [x,y,i] of [[28,44,0],[43,35,9],[14,63,8],[225,24,13],[237,33,4],[213,11,2],[88,14,6],[168,8,11]]){
   const u=(tick+i)%24;if(u<17)star(x,y+M(sin(t+i)),i%2?ice:'#ffd371',u<4?2:1);
 }
 // Aquarium and lower display cabinet.
 r(k,10,70,56,64);r(ink,12,73,52,59);r('#512842',14,107,48,22);
 r('#10375c',13,73,50,34);r('#096879',14,75,48,31);r('#118a99',14,76,48,13);r('#43c4bd',14,76,48,6);
 for(let i=0;i<8;i++)r('#86ffdd',14+i*6,77+sin(t*2+i),5,1);
 for(let i=0;i<6;i++){
   const x=[17,19,22,53,56,59][i],h=[11,17,8,13,18,12][i];
   for(let a=0;a<h;a++)r(a%4?'#61ce85':'#2c9e7b',x+sin(a*.4+i+t)*1.2,105-a,2,1);
 }
 for(let i=0;i<6;i++){const x=21+(13*i)%31,y=102-M((t*4+i*7)%22);r('#aceaff',x,y,1,2);r('#8fede6',x+1,y-1)}
 // A tiny resident fish leaves the sand free for Rust.
 const xFish=38+M(12*sin(t*Math.PI/6)),yFish=86+M(2*sin(t*Math.PI/3));
 c.save();c.translate(xFish,yFish);c.scale(Math.cos(t*Math.PI/6)<0?-1:1,1);
 f('#ff8c56','#255068',-3,0,-7,-2,-7,2);
 o('#254664',0,0,5,3);o('#ffb556',0,0,4,2);
 r('#fff2b0',-1,-2,2,5);r('#ff6e44',0,2,3,1);r(k,2,-1);r('#fff699',3,0);
 c.restore();
 for(let x=14;x<62;x++)r(x%3?'#f8b35d':'#ea7653',x,104+sin(x*.31),1,3);
 r('#acf4ed',13,74,1,28);r('#fffeed',15,77,1,6);r('#a6fff2',62,75,1,28);
 shelf(8,68,60);shelf(9,106,58);shelf(7,129,60,7);
 plant(49,67,18);book(20,63,20,royal);book(22,59,19,ruby);
 // Desk lantern, base, glass lens.
 r(k,26,48,10,11);r('#e9614d',27,48,8,10);r(trim,28,49,6,8);r('#fff6ae',29,51,4,5);r('#fff',30,53,2,2);
 f(ruby,k,24,48,30,43,32,43,37,48);r(k,30,41,2,3);r(trim,30,46,3,1);
 // Three shelves to the right.
 r(k,191,55,55,78);r('#623045',193,57,51,74);r('#39223a',195,58,47,73);
 for(let j=0;j<5;j++)r('#482439',196+j*9,59,8,69);
 for(const x of [192,241]){r(oak,x,60,4,72);r(trim,x+1,61,1,70)}
 for(const y of [55,81,105,129])shelf(189,y,59,6);
 plant(207,54,18);plant(232,54,12);ivy(243,54,32);ivy(237,55,16,-1);
 for(const [x,y] of [[202,41],[207,38],[212,42],[230,45]]){
  o(k,x,y,3,3);o('#ef6573',x,y,2,2);r('#fff49e',x-1,y-1,2,2);
 }
 // Warm placeholder books and bottles remain even in a new room.
 for(let j=0;j<3;j++){
  const x=196+j*5,h=13+(j*3)%5;
  r(k,x,81-h,5,h);r([ruby,royal,'#287e79'][j],x+1,82-h,4,h-1);
  r(trim,x+1,84-h,3,1);r(butter,x+1,78,3,1);
 }
 plant(219,128,14);
 for(const [x,y] of [[71,113],[184,114]])plant(x,y-5,13);
 // Front lip and loose ivy outside the wood.
 ivy(13,130,11);ivy(238,129,12);ivy(232,132,6);
}
export function actor(c,t,phase) {
 const {r,o,f,l,p,star,shelf,book}=tools(c),m=motionKit(c,t),x=128;
 // Chair
 r(k,102,94,53,27);r('#a73749',104,96,49,23);r('#d35450',106,96,45,2);
 if(phase==='stretch')stretch(c,x,88,Math.round(t*8));
 else drawGuest(c,'codex',x,88,t,false,phase);
 // Desk legs and apron
 for(const a of [76,168]){
   r(k,a,132,12,18);r(oak,a+1,133,10,15);r(pine,a+1,134,2,13);shelf(a-2,144,16,5);
 }
 r(k,77,129,100,11);r(oak,79,131,96,7);r(edge,81,135,92,3);r(trim,81,134,92,1);
 f('#c46c4c',k,78,112,178,112,192,128,64,128);
 for(let j=0;j<3;j++)r('#963e3b',76-j*4,115+j*6,104+j*8,1);
 for(let i=0;i<13;i++)r(pine,80+i*7,116+(i%4)*3,6,1);
 shelf(63,128,131,7);
 f('#237a79',k,108,112,148,112,154,128,102,128);r(ink,101,128,54,11);r('#2c676a',102,128,52,10);
 r('#edb460',102,135,52,1);r('#ffcf8a',102,137,52,1);for(let j=104;j<154;j+=5)r(trim,j,138,1,2);
 star(128,133,butter,2);
 book(74,122,24,royal);book(76,118,21,ruby);
 // Open notebook and fountain pen.
 f('#ffedbf',k,155,117,165,116,175,117,179,124,167,123,155,124);
 l(oak,165,117,167,123);r(oak,157,119,6,1);r(oak,169,120,5,1);p(k,173,117,180,110,181,112,175,118);r(trim,178,113,2,2);
 // Laptop
 r(k,x-21,101,43,24);r('#303563',x-20,102,41,22);r('#474b82',x-19,103,39,3);
 r('#818ad1',x-18,103,37,1);r('#9da8d6',x-22,124,45,2);r(k,x-23,126,47,1);
 star(x,113,'#8de9ff',4);star(x+5,109,butter,1);
 r(phase==='wait'?trim:ice,x+16,121,2,1);
 // Only tool activity gets typing hands and a code screen. A submit or
 // completed request just shows the brief ellipsis above the character.
 if(phase==='tool'){
   for(const d of [-1,1]){const u=x+d*21,v=119+M(sin(t*8+d)*1.5);
     r(k,u-3,v-6,7,7);r('#a790d8',u-2,v-5,5,5);o(k,u,v,4,3);o('#ffc8a4',u,v,3,2);r('#fff9db',u-1,v-1,2,1)}
   for(let j=0;j<3;j++){r('#273152',x-9,109+j*4,19,3);r(ice,x-9,109+j*4,3+(Math.floor(t*8)+j*5)%16,1)}
 }
 if(phase!=='idle'){c.save();c.translate(0,-26);m.signal(x,phase==='stretch'?'end':phase);c.restore()}
}
// The same study is furnished even with no guests. Only the objects on
// the front edge move to make room for a third place at the writing desk.
export function worktable(c,count){
 const {r,o,f,l,p,star,shelf,book,plant}=tools(c);
 if(count===0){
   // Velvet chair, carved finials and an open journal left at the window.
   r(k,104,80,49,27);r(oak,105,81,47,25);
   r('#71284a',107,82,43,23);r('#a73d53',108,83,41,21);
   for(let j=0;j<3;j++)for(let i=0;i<4;i++){
     const x=112+9*i+j%2*4,y=86+j*7;
     r('#812e4c',x-1,y,3,1);r('#ec8366',x,y-1);
   }
   for(const x of [104,152]){
     r(k,x-2,79,5,27);r(oak,x-1,80,3,26);r(trim,x-1,80,1,24);
     o(k,x,78,4,4);o(pine,x,78,3,3);r(butter,x-1,77,2,1);
   }
 }
 for(const a of [76,168]){
   r(k,a,132,12,18);r(oak,a+1,133,10,15);r(pine,a+1,134,2,13);shelf(a-2,144,16,5);
 }
 r(k,77,129,100,11);r(oak,79,131,96,7);r(edge,81,135,92,3);r(trim,81,134,92,1);
 f('#bd6846',k,76,103,180,103,192,128,64,128);
 for(let j=0;j<4;j++)r('#893d3d',75-j*3,106+j*6,106+j*6,1);
 for(let i=0;i<13;i++)r(pine,80+i*7,110+(i%4)*3,6,1);
 shelf(63,128,131,7);
 f('#237a79',k,106,104,150,104,156,128,100,128);
 r(ink,99,128,58,11);r('#2c676a',100,128,56,10);
 r('#edb460',100,135,56,1);r('#ffcf8a',100,137,56,1);
 for(let j=102;j<156;j+=5)r(trim,j,138,1,2);
 for(const d of [-1,1]){
   const u=128+10*d;
   p('#67cdb4',u-4,132,u,131,u+3,133,u+7,132);
   r('#b1ecb8',u-1,131,2,1);
 }
 star(128,132,butter,2);
 const shift=count===1?5:0,raise=count===3?5:0;
 book(68+shift,123+raise,26,royal);book(70+shift,119+raise,23,ruby);
 book(162-shift,122+raise,24,'#3b455f');book(163-shift,118+raise,22,'#288481');
 if(count===1)return;
 if(count===3)c.translate(0,1);
 // A two-page manuscript with a coral silk marker, shared by both guests.
 f('#722e41',k,108,116,128,117,148,116,151,126,128,127,105,126);
 f('#ffd99a',k,109,115,128,117,147,115,149,125,128,126,107,125);
 f('#ffedbf',k,110,114,123,114,128,116,134,114,146,114,149,123,133,123,128,125,122,123,107,123);
 l('#c37f51',128,116,128,124);
 for(const u of [112,132]){
   for(let j=0;j<3;j++)r(j===0?'#ae5362':'#d59368',u,116+j*2,10-j*2,1);
 }
 p('#e9555a',131,116,132,124,132,127);r('#ec6f6a',133,117,1,10);
 f('#f29c49',k,144,119,148,114,153,112,151,116,146,119);
 p(k,140,123,150,115);r(butter,149,114,2,1);


 if(count===0){
   o('#3d2e4b',128,110,11,2);
   plant(128,111,23);
   for(const [x,y,h] of [[119,96,0],[130,88,1],[135,95,0],[124,91,1]]){
     o(k,x,y,4,4);
     for(const [dx,dy] of [[-2,0],[2,0],[0,2],[0,-2]])o(h?butter:'#ff8780',x+dx,y+dy,2,2);
     o('#c9563c',x,y,2,2);r('#fff18e',x-1,y-1,3,2);
   }
   star(111,98,trim,2);star(144,90,butter,1);
 }
}
export function pet(c,t,id){
 const {r,o,l,p,star}=tools(c);
 if(id==='rust'){
   const x=38+M(sin(t*1.047)*5),y=99;
   for(let d of [-1,1]){
    for(let i=0;i<3;i++)p('#ff7851',x+4*d,y+i,x+(7+i)*d,y+i,x+(8+i)*d,y+i+2);
    const u=x+10*d,v=y-5+M(1.6*sin(t*4+d));l('#ff6643',x+5*d,y,u,v);o(k,u,v,3,3);o('#ff6945',u,v,2,2);r('#117a87',u-1,v-3,2,3);
   }
   o(k,x,y,7,4);o('#ef4636',x,y,6,3);r('#ff964b',x-4,y-2,9,1);
   for(const d of [-1,1]){r(k,x+d*3-1,y-5,3,4);r(butter,x+d*3,y-5,1,2)}
 }else if(id==='python'){
   o(k,86,114,12,4);o('#ffb532',86,114,11,3);o('#774234',86,114,5,2);
   for(let j=0;j<3;j++)r('#365380',78+6*j,113,3,2);
   const h=M(sin(t*2.094));r(k,79,102+h,6,12-h);r('#ffcd47',80,102+h,4,11-h);
   o(k,85,101+h,7,5);o('#ffbc38',85,101+h,6,4);r('#355591',80,100+h,4,2);
   r(k,87,99+h,2,4);r(butter,87,99+h);r(k,90,102+h);
   if(Math.floor(t*5)%9<3)p('#ff5270',92,103+h,95,104+h,97,102+h);
 }else if(id==='java'){
   o(k,168,119,10,3);o(butter,168,119,9,2);o(k,176,113,4,4);o(trim,176,113,3,3);o(oak,176,113,2,2);
   r(k,161,108,14,11);r('#eb6153',162,110,12,8);r(trim,163,111,2,5);
   o(butter,168,109,6,2);o('#6f3437',168,109,5,1);
   for(let j=0;j<2;j++)for(let i=0;i<8;i++)r('#fff1cb',165+j*5+sin(t*3+i*.7+j)*1.5,105-i);
 }
}
export function badge(c){
 const {r,f,o,star}=tools(c);
 f('#fff4c3',k,4,25,10,10,21,10,27,25);
 f('#ff6b56',null,8,17,23,17,24,21,6,21);
 r(k,9,6,14,8);r(trim,11,7,10,5);r(butter,14,7,4,5);
 f('#fc6256',k,6,7,14,1,17,1,25,7);
 r(k,4,24,23,4);r('#53d4d1',2,26,27,3);r('#6891f4',6,29,20,2);star(26,12,butter,3);
}

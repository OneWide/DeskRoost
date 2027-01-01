// Rebuild the repository identity with the same pixel grid as the desktop art.
// Run from the checkout with node scripts/brand.mjs after installing the art tools.
import {createRequire} from 'node:module';
import {writeFileSync} from 'node:fs';
import {guest} from '../desktop/art/guests.mjs';
import {partners} from '../desktop/art/partners.mjs';

const {createCanvas,loadImage}=createRequire(new URL('../desktop/art/bake.mjs',import.meta.url))('@napi-rs/canvas');
const folder=new URL('../docs/images/',import.meta.url);
const ink='#261933', cream='#fff4c8', gold='#ffd477', mint='#99ffec';
function plane(width,height){
  const ctx=createCanvas(width,height).getContext('2d');
  ctx.imageSmoothingEnabled=false;
  return ctx;
}
function save(ctx,name,scale=1){
  const {width,height}=ctx.canvas;
  const out=plane(width*scale,height*scale);
  out.drawImage(ctx.canvas,0,0,width*scale,height*scale);
  writeFileSync(new URL(name+'.png',folder),out.canvas.toBuffer('image/png'));
}
function tile(g,color,x,y,w=1,h=1){
  g.fillStyle=color;
  g.fillRect(x,y,w,h);
}
function star(g,x,y,color,size=2){
  tile(g,color,x,y-size,1,2*size+1);
  tile(g,color,x-size,y,2*size+1,1);
  if(size>2)tile(g,color,x-1,y-1,3,3);
  tile(g,'#fffde2',x,y);
}

// Glyphs are laid out in binary rows, baseline at row 18.
const glyphs={
  D:['111111100','111111110','111001111','111000111','111000111','111000111','111000111','111000111','111001111','111111110','111111100'],
  e:['01111110','11111111','11000011','11111111','11111110','11100000','11111111','01111110'],
  s:['0111111','1111111','1100000','1111110','0111111','0000011','1111111','1111110'],
  k:['11100000','11100000','11100000','11100111','11101111','11111110','11111100','11111100','11111110','11101111','11100111'],
  R:['111111100','111111110','111000111','111000111','111001111','111111110','111111100','111011100','111001110','111001111','111000111'],
  o:['01111110','11111111','11100111','11000011','11000011','11100111','11111111','01111110'],
  t:['011000','011000','111111','111111','011000','011000','011000','011001','011111','001110']
};
function logo(){
  const g=plane(122,26);
  const pixels=[];
  let pen=29;
  for(const [n,ch] of [...'DeskRoost'].entries()){
    const rows=glyphs[ch];
    rows.forEach((row,j)=>[...row].forEach((bit,i)=>{
      if(bit==='1')pixels.push([pen+i,18-rows.length+j,n<4]);
    }));
    pen+=rows[0].length+2;
  }
  for(const [x,y] of pixels)tile(g,ink,x-1,y-1,3,5);
  for(const [x,y,warm] of pixels)if(y>=15)tile(g,warm?'#a04c46':'#375377',x,y+1,1,2);
  for(const [x,y,warm] of pixels){
    const i=y<=11?0:y<=14?1:y<=16?2:3;
    tile(g,(warm?['#fff6cf','#ffe7a5','#ffd177','#ffab60']:['#d3fff4','#96fbe4','#5fe6d4','#44c5c4'])[i],x,y);
  }

  // A miniature lighthouse with a lit window, a red roof and a wave for the base.
  const r=(...args)=>tile(g,...args);
  const coral='#ed5855',purple='#663454';
  r(ink,13,1,1,4);r(gold,13,1);
  for(let i=0;i<5;i++)r(ink,11-i,3+i,5+2*i,2);
  for(let i=0;i<5;i++){
    r(coral,12-i,4+i,3+2*i);
    r('#ffae64',12-i,4+i,2);
  }
  r(ink,7,8,13,7);r(cream,9,9,9,4);r(gold,9,10,9,3);
  for(const i of [10,16])r(purple,i,9,1,4);
  r('#fffde4',12,9,3,3);r('#fff',13,8,1,5);
  r(ink,5,13,17,3);r('#c3735a',6,14,15);
  r(ink,7,16,13,5);r(cream,8,16,11,4);r('#e39782',17,16,2,4);
  r(ink,6,18,15,3);r(coral,7,18,13,2);r('#ac404a',17,18,3,2);
  r(ink,3,20,21,2);r(ink,7,22,13,2);
  r('#62d7d3',2,21,10);r(mint,6,21,4);r('#6891f4',9,23,9);r('#6ab8ed',16,21,8);
  for(const x of [2,20])r('#fcad54',x,10,5);
  star(g,3,6,gold,1);star(g,23,5,mint,1);star(g,24,15,gold,2);
  star(g,118,5,gold,2);star(g,119,20,mint,1);
  return g;
}

function milestones(){
  const g=plane(228,52);
  const p=partners.find(p=>p.id==='typescript');
    for(let stage=1;stage<=3;stage++){
      const x=40+74*(stage-1);
      tile(g,ink,x-19,38,39,5);
      tile(g,'#c27252',x-18,39,37,3);
      tile(g,'#ffc584',x-18,39,37);
      for(const dx of [-16,14]){
        tile(g,ink,x+dx,43,3,2);
        tile(g,'#ed9159',x+dx+1,43);
      }
      tile(g,ink,x-13,34,27,5);
      tile(g,'#43899a',x-12,35,25,3);
      tile(g,cream,x-9,36,21);
      g.save();g.translate(x-18,2);p.draw(g,p.id,stage,4);g.restore();
    }
  for(const x of [77,151]){
    for(let i=-2;i<2;i++)tile(g,'#9d87b0',x+4*i,24,2,2);
    for(let i=-3;i<=3;i++)tile(g,'#d48767',x+10-Math.abs(i),24+i,2);
  }
  return g;
}

// All five rewards for a single companion, cropped directly from the build.
async function lifetime(){
  const g=plane(290,60);
  const row=partners.findIndex(p=>p.id==='typescript');
  const digits=['75557','26227','71747','71717','55711','74717','74757','71111','75757','75717'];
  const days=[14,30,60,100,365];
  tile(g,'#201931',0,0,290,60);
  for(const [i,name] of ['Trick','Wear','Relic','Rare','Year'].entries()){
    const img=await loadImage(new URL('../desktop/assets/Award'+name+'.png',import.meta.url));
    const x=33+56*i;
    tile(g,'#302541',x-27,4,54,52);
    tile(g,'#403052',x-27,27,54,15);
    tile(g,'#8b4950',x-27,41,54,3);
    tile(g,'#ffc582',x-27,40,54);
    if(name==='Relic'||name==='Year'){
      g.drawImage(img,row*16,0,16,16,x-16,8,32,32);
      star(g,x-15,15,mint);
      star(g,x+14,10,gold,1);
    }else{
      g.drawImage(img,36*(i===0?10:4),row*34,36,34,x-18,6,36,34);
    }
    // Pixel numerals use the same grid at any scale and in both languages.
    const s=String(days[i]);
    for(const [j,ch] of [...s].entries()){
      const left=x-2*s.length+4*j+1;
      for(const [y,bits] of [...digits[Number(ch)]].entries())
        for(let k=0;k<3;k++)if(Number(bits)&(4>>k))tile(g,cream,left+k,48+y);
    }
    for(const sign of [-1,1])tile(g,i===4?gold:mint,x+sign*11,50);
  }
  return g;
}

function gallery(){
  const g=plane(1200,4*192+68);
  tile(g,'#201931',0,0,1200,g.canvas.height);
  for(let row=0;row<4;row++){
    const y=row*192+30;
    tile(g,'#332544',22,y,1156,186);
    tile(g,'#2c223d',22,y,1156,70);
    tile(g,'#433051',22,y+108,1156,78);
    tile(g,'#7a424a',22,y+174,1156,12);
    tile(g,'#f19b6a',22,y+172,1156,4);
    for(let col=0;col<5;col++){
      const x=136+232*col;
      const p=partners[row*5+col];
      const sprite=plane(36,34);
      p.draw(sprite,p.id,3,4);
      g.drawImage(sprite.canvas,x-72,y-2,144,136);
      g.fillStyle=cream;g.textAlign='center';g.font='bold 25px "Segoe UI", sans-serif';
      g.fillText(p.label,x,y+158);
      if(col===0||col===4)star(g,x-78,y+37,col===0?mint:gold,4);
    }
  }
  return g;
}

// GitHub social card. Draw the stars and water on a small grid, then composite
// the full-size desktop render and wordmark without resampling the pixel art.
async function cover(title){
  const g=plane(320,160);
  let seed=17;
  function random(max){
    seed=(Math.imul(1664525,seed)+1013904223)>>>0;
    return Math.floor(seed*max/4294967296);
  }
  const palette=['#17162e','#1b1934','#201c3b','#282147','#322752','#45305e','#65406f','#a15e7f','#f79382','#ffcb8c'];
  for(const [i,y] of [0,27,49,70,89,99,107,113,118,121].entries()){
    tile(g,palette[i],0,y,320,160-y);
  }
  for(let i=0;i<210;i++){
    let x=random(320),y=random(116);
    if(x<143 && y>=30 && y<113)continue;
    tile(g,['#987cad','#574b85','#f8b395','#665a88'][i%4],x,y);
  }
  for(const [x,y,size] of [[14,24,1],[44,12,2],[89,22,1],[133,14,2],[154,32,1],[199,9,2],[274,20,1],[308,9,1],[315,48,2]]){
    star(g,x,y,x%2?mint:gold,size);
  }
  // Distant hills and two wooded headlands.
  for(let x=0;x<320;x++){
    const ridge=Math.round(115+3*Math.sin(.12*x)+2*Math.sin(.32*x))+random(2);
    tile(g,'#51386a',x,ridge,1,18);
    const y=Math.round(120+2*Math.sin(.18*x))+random(2);
    tile(g,'#312751',x,y,1,10);
    if(random(4)===0)tile(g,'#ed9986',x,y+2);
  }
  tile(g,'#312958',0,124,320,37);
  tile(g,'#25224b',0,130,320,31);
  tile(g,'#1c1b3a',0,142,320,19);
  for(let i=0;i<240;i++){
    const y=124+random(33),x=random(320);
    tile(g,y>134?'#37305d':i%3?'#60406d':'#bd6a86',x,y,1+random(8));
  }
  for(const side of [1,-1]){
    const x0=side===1?0:319;
    for(let i=0;i<88;i++){
      const x=x0+side*i,y=130+Math.round(i*.35+2*Math.sin(i*.25));
      tile(g,'#16162e',x,y,1,42);
      if(i%8===0){
        const h=5+random(18);
        for(let j=0;j<h;j++){
          const w=Math.floor(j*.27+(j%5)*.4);
          tile(g,'#16162e',x-w,y-h+j,2*w+1);
        }
      }
    }
  }
  const card=plane(1280,640);
  card.drawImage(g.canvas,0,0,1280,640);
  const scene=await loadImage(new URL('Agents.png',folder));
  card.drawImage(scene,491,69);
  card.drawImage(title.canvas,58,154,439,94);
  card.fillStyle='#fff2d9';
  card.font='bold 43px "Segoe UI", sans-serif';
  card.fillText('A pixel home for',74,315);
  card.fillText('your coding agents.',74,367);
  card.font='600 23px "Segoe UI", sans-serif';
  let x=76;
  for(const tool of ['Codex','dsh','Antigravity']){
    if(x>76){
      tile(card,'#a18dba',x+18,401,2,18);
      x+=38;
    }
    card.fillStyle=mint;
    card.fillText(tool,x,417);
    x+=Math.round(card.measureText(tool).width);
  }
  return card;
}

const title=logo();
save(title,'wordmark',8);
save(milestones(),'growth',5);
save(await lifetime(),'lifetime',5);
save(gallery(),'companions');
save(await cover(title),'social');
// The idle poses keep all three portraits free of status bubbles.
for(const [name,skin] of [['codex','codex'],['dsh','dsh'],['antigravity','gemini']]){
  const portrait=plane(80,80);
  portrait.translate(40,41);
  guest(portrait,10,'idle',skin);
  save(portrait,name,2);
}

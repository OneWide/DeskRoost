// Independent 24-tick cycles. Each row uses the partner's own mature pose,
// so changing the award never changes the feet or the shelf anchor.
import {pen} from './pixel.mjs';

const k='#271837', cream='#fff4c9', white='#fffefa', gold='#ffcc50', amber='#df7839',
  red='#e34058', pink='#ff899a', rose='#972d59', leaf='#62d68b', teal='#187675',
  mint='#8cf7ea', sky='#82e5ff', blue='#4087ed', navy='#3c478f', lilac='#b69aff',
  violet='#7652b2', steel='#5771a5', silver='#bde2f2';

// Exact source ramps only. Silhouettes, whites, pupils and unlisted props
// survive intact. Remap the body before painting the new clothes and effects.
const ramps={
  typescript:'4087ed:f36f98 90ebff:ffd0c5 3172c6:b73f73',
  javascript:'ffcd4d:4ee4ab ef8243:169990 fff3bf:d9ff97 593862:206373',
  html:'90ebff:ffb4cc 3c478f:813f77 70dce6:ff899a 187675:b44d7a 4087ed:f173a8',
  css:'ff7284:54eddf ef8243:3995ec ffcd4d:abfffe 9d72e9:6b57dc d74365:4b49a2',
  vue:'31c77f:ef5638 187675:902b45 c2f378:ffb246 d74365:ffce5e',
  rust:'ff8037:549bff ef4a39:3451b8 b63747:283572 f5a238:6ededb fff0bf:90f1ff',
  go:'47c5ea:ffae59 2a7fbc:d97445 cef9fd:fff3d2 91e7ff:ffe2a4',
  java:'fff0bf:b6eb77 bb6b55:4d9865 7a3834:22695c d97d46:7cc768 ad5043:2d6f61',
  python:'ffcd46:ffe763 e88a39:f09c23 ffe58b:fffab1 395d9a:df7629 8b4440:ad5b24 fff19c:fffcec',
  c:'79d54c:b796ff 157064:5c469c dcff75:ffe7ff 35b297:856ad7 92ffe2:e9bcff',
  cpp:'519fec:e87545 5771a5:96413e 91e7ff:ffbc6e 3c3371:622d45',
  csharp:'9861e5:40b4ea 7046ba:2963ad dddeff:d1ffff ed93ff:83eff6',
  sql:'197ca1:794aba 54cad2:da86ed 92ffe2:ffcaeb 5771a5:693579 91e7ff:ffc0df',
  php:'8889de:f98bae bbbaff:ffd0d6 6867b0:c44d86 eb99bf:dc5a8a',
  ruby:'ff8188:69f3c6 bb2147:146358 ffd2d6:bfffd3 f33d66:25bf82 ffb8d2:8ee1de',
  kotlin:'ff8b4b:fffefa cd433b:b4c1e0 fff2cc:d6eeff 9776fd:69b9f0 704fbc:4171bd',
  swift:'f35e39:3396ec ff8244:7af3fc ff814e:73d4ff b75637:3167af',
  dart:'86f1fb:ffbc59 3781ce:e34e38 3576b3:a73150 66edee:ff982b',
  latex:'ded9fa:4566b5 aba1d1:343c7e 4e5192:162151 8de7f5:76d7ff',
  markdown:'814054:6854b2 ae4941:7841cd 773451:482888 ed7a47:ca8aff ad5043:8e57cd',
  idle:'ad5043:4655ad f5a238:4f9adc e87634:2989d3 ffe16f:8bf8ff fff0bf:d7ffff'
};
const palettes=new Map(Object.entries(ramps).map(([id,colors])=>[
  id,new Map(colors.split(' ').map(s=>s.split(':').map(x=>'#'+x)))
]));

// Recolor the drawing commands, not the bitmap. This keeps the original
// alpha layering of glows and avoids reading back a reused canvas tile.
function alternateInk(g,id){
  const palette=palettes.get(id);
  if(!palette)throw Error('Missing rare palette for '+id);
  return {
    set fillStyle(color){g.fillStyle=palette.get(color)??color},
    fillRect:g.fillRect.bind(g),save:g.save.bind(g),
    restore:g.restore.bind(g),translate:g.translate.bind(g)
  };
}

const wave=(t,amplitude=1,period=24)=>Math.round(amplitude*Math.sin(t*2*Math.PI/period));
const beat=t=>wave(t,1,12);

function sleep(g,partner,t){
  const {rect:r,path:p,oval:o,sparkle:star}=pen(g);
  const id=partner.id,breath=wave(t);
  // Hold a blink instead of looping each partner's usual busy animation.
  // The quilt conceals the feet while the head rises and falls.
  const mature=['java','swift','kotlin','latex'].includes(id);
  const blink=['java','rust','latex','markdown','idle'].includes(id)?19:18;
  g.save();g.beginPath();g.rect(0,0,36,31);g.clip();
  g.translate(0,breath-(id==='rust'?3:0));
  partner.draw(g,id,mature?3:2,id==='python'?21:blink);
  g.restore();
  const y=24+breath;
  // A piped quilt with a row of cross stitches and a scalloped hem.
  r(k,6,y,24,33-y);r(k,4,y+2,28,30-y);
  r(navy,5,y+2,26,29-y);r(violet,7,y+1,22,31-y);
  r(lilac,6,y+2,23,2);r(cream,7,y+1,22,2);
  for(const x of [9,14,19,24,29]){
    star(x,y+5,x%2?mint:gold,1);
    r(navy,x-2,31,2);
  }
  o(k,6,y+1,2,2);o(pink,6,y+1,1,1);r(white,6,y);
  const z=(x,y,h)=>{
    for(const [c,d] of [[k,1],[sky,0]])p(c,x,y+d,x+h,y+d,x,y+h+d,x+h,y+h+d);
  };
  z(25,8-Math.floor(t%12/4),3);
  if(t<20)z(30,4-Math.floor(t/5),4);
}

function dress(g,id,t){
  const {rect:r,path:p,oval:o,poly:f,sparkle:star}=pen(g);
  const b=wave(t),d=beat(t);
  const pin=(x,y,c=gold)=>{o(k,x,y,2,2);o(c,x,y,1,1);r(white,x,y-1)};
  const ribbon=(x,y,c,shade)=>{
    f(shade,k,x-1,y,x-8,y+3,x-10,y+7,x-6,y+5,x-4,y+7,x+1,y+2);
    p(c,x-7,y+5,x-3,y+2,x,y+1);
    r(k,x-2,y-1,14,5);r(shade,x-1,y,12,3);r(c,x,y,11,2);
    pin(x,y+1);
  };
  switch(id){
    case 'typescript':{
      const y=12+d;
      o(k,20,y-2,6,4);o(navy,20,y-2,5,3);r(blue,17,y-4,6);
      r(k,15,y,14,3);r(gold,16,y,10);r(steel,17,y+1,11);
      pin(21,y-2);break;
    }
    case 'javascript':{
      const x=22+wave(t+6,3),y=15+wave(t,2);
      p(k,x-5,y-4,x,y-6,x+5,y-4);p(pink,x-5,y-3,x,y-5,x+5,y-3);
      o(k,x,y-7,3,3);star(x,y-7,gold,2);r(gold,x-1,y-8,3);
      r(gold,x-1,y-6);r(gold,x+1,y-6);break;
    }
    case 'html':{
      r(k,17,1,2,8);
      f(red,k,18,1,24,2,29,1+b,27,4+b,29,6+b,24,7,18,6);
      r(pink,19,2,4);star(22,4,cream,1);r(gold,17,1);break;
    }
    case 'css':{
      const x=18+wave(t+5,2),y=10+wave(t,2);
      for(let i=-2;i<=2;i++){
        const z=y+Math.abs(i)-1;
        o(k,x+i*2,z,1,2);r(i===0?gold:cream,x+i*2-1,z-1,2,2);
      }
      star(x,y-1,gold,1);break;
    }
    case 'vue':{
      r(rose,10,26,17,3);r(red,10,26,17);r(pink,11,26,8);
      for(const x of [15,21]){o(k,x,27,3,3);o(red,x,27,2,2);r(pink,x-1,26,2)}
      pin(18,27);break;
    }
    case 'rust':{
      const y=20+d+beat(t-4);
      o(k,6,y,5,5);o(steel,6,y,4,4);r(silver,3,y-2,6,2);
      for(const s of [-1,1]){
        const x=6+3*s;
        f(silver,k,x-2,y-2,x-2,y-6,x+s,y-8,x+2,y-6,x+2,y-2);
        r(white,x,y-6,1,3);r(gold,x-1,y-2,3);
      }
      r(steel,4,y-1,5,2);pin(6,y+1,mint);r(gold,3,y+2);break;
    }
    case 'go':{
      const y=7+d;
      o(k,16,y-1,8,5);o(amber,16,y-1,7,4);o(gold,15,y-2,6,3);
      r(cream,13,y-4,4);r(k,7,y,19,3);r(gold,8,y+1,17);
      pin(18,y-1,sky);break;
    }
    case 'java':{
      r('#8c463f',10,22,17,6);r('#a75348',11,22,15,6);
      for(const y of [22,27]){r(gold,10,y,17);r(cream,12,y,7)}
      r(red,15,23,3);r(red,19,23,3);r(pink,16,24,5);r(pink,17,25,3);r(gold,18,26);break;
    }
    case 'python':ribbon(11,20+b,'#ff525d','#bf284d');break;
    case 'c':{
      const y=7+b;
      r(k,13,y-1,3,5);r(k,6,y-4,17,7);r(navy,7,y-3,15,5);
      for(const x of [7,11,15,19]){
        r(blue,x,y-3,3,2);r(steel,x,y,3,2);r(sky,x,y-3,2);
      }
      r(gold,14,y+3);break;
    }
    case 'cpp':{
      const y=7+d;
      p(k,19,y+4,25,y,28,y-3);p(steel,19,y+5,25,y+1,28,y-2);
      f(sky,k,22,y-3,29,y+3,25,y+3,22,y);
      pin(28,y-1,red);break;
    }
    case 'csharp':{
      const y=24+b;
      r(k,11,y-1,15,4);r(red,12,y,13,2);r(pink,13,y,4);
      o(k,18,y+2,3,3);o(gold,18,y+2,2,2);r(cream,17,y+1,2);r(rose,17,y+3,3);r(rose,18,y+2);break;
    }
    case 'sql':{
      for(const [x,y,h] of [[8,21,5],[11,17,9],[14,22,4]]){
        r(rose,x-1,y,3,h);r(pink,x,y,1,h);r(cream,x,y);
      }
      p(red,8,24,11,26,14,24);r(gold,12,20,2);break;
    }
    case 'php':{
      const y=11+b;
      r(k,10,y-7,11,8);r(navy,11,y-6,9,6);r(steel,12,y-6,2,5);
      r(red,11,y-2,9,2);r(k,8,y,15,3);r(violet,9,y+1,13);
      star(18,y-2,gold,1);break;
    }
    case 'ruby':{
      const y=9+b;
      f(gold,k,11,y-5,15,y-2,18,y-7,21,y-2,25,y-5,24,y+1,12,y+1);
      r(amber,13,y-1,11);r(cream,14,y,8);pin(18,y-2,sky);break;
    }
    case 'kotlin':{
      p(k,7,17+b,9,10+b,16,7+b,24,10+b,27,17+b);
      p(lilac,7,18+b,9,11+b,16,8+b,24,11+b,27,18+b);
      for(const x of [7,27]){
        o(k,x,17+b,4,5);o(violet,x,17+b,3,4);o(lilac,x,17+b,2,3);
        star(x,17+b,cream,1);
      }
      break;
    }
    case 'swift':ribbon(13,21+2*b,blue,navy);break;
    case 'dart':tail(g,15+3*b);break;
    case 'latex':{
      const y=17+b;
      for(const x of [14,22]){
        for(let i=-4;i<=4;i++){
          const a=Math.round(Math.sqrt(16-i*i));
          for(const s of [-1,1]){
            r(amber,x+i,y+s*a);r(gold,x+s*a,y+i);
          }
        }
        r(white,x-3,y-2,2);
      }
      r(gold,17,y-1,3);break;
    }
    case 'markdown':{
      const y=10+wave(t,2);
      for(const x of [10,24]){r(gold,x,y+2,2,3);r(cream,x,y+2,2)}
      r(rose,10,y+9,16,3);r(amber,10,y+10,16);r(gold,11,y+10,12);
      pin(18,y+10,sky);break;
    }
    case 'idle':{
      r(amber,10,16,17,3);r(cream,10,16,17);r(gold,11,17,15);
      for(const x of [10,14,22,26]){
        p(k,x,19,x+b,23);r(red,x+b-1,21,3,3);r(pink,x+b,21,1,2);r(gold,x+b,24);
      }
      break;
    }
    default:throw Error('Missing accessory for '+id);
  }
}

function tail(g,y,side=1){
  const {poly:f,path:p,rect:r}=pen(g);
  f(red,k,5,y-3*side,1,y-10*side,6,y-9*side,12,y-3*side,7,y);
  p(gold,3,y-8*side,7,y-4*side,9,y-4*side);p(cream,4,y-8*side,7,y-5*side,8,y-5*side);
  p(k,8,y+5*side,14,y+side,14,y-4*side);r(gold,13,y-(side>0?5:0),2,5);
}

// Roll the paper wings around the fold. Only the plane banks, never the pad.
function barrelRoll(g,t,wear){
  const {rect:r,oval:o,sparkle:star}=pen(g);
  const a=t*2*Math.PI/23,span=Math.cos(a),side=span<0?-1:1;
  const y=15+Math.round(2*Math.sin(a)+3*Math.sin(a/2));
  o(k,18,30,9,2);o('#3576b3',18,30,8,1);r('#66edee',12,29,10);
  for(let i=0;i<=26;i++){
    const h=Math.floor((26-i)*.36*Math.abs(span));
    const x=5+i,m=y-Math.round(i*.25*Math.cos(a));
    r(k,x,m-h,1,h*2+1);
    if(i>0&&h){
      r('#86f1fb',x,side>0?m-h+1:m,1,h);
      if(h>=2)r('#3781ce',x,side>0?m+1:m-h+1,1,h-1);
      r(cream,x,m);
    }
  }
  if(wear)tail(g,y,side);
  star(27,y+5,gold,1);
}

// Short performances for day 14. Frame 10 is the held pose in the journal.
function perform(g,id,t){
  const {rect:r,path:p,oval:o,poly:f,sparkle:star}=pen(g);
  const b=wave(t),d=beat(t),a=t*Math.PI/12;
  const rise=Math.sin(Math.PI*t/23);
  const bubble=(x,y,h)=>{
    o(blue,x,y,h,h);o(sky,x,y,h-1,h-1);o('#439cda',x+1,y+1,h-2,h-2);
    r(white,x-1,y-h+1,2);r(mint,x+h-1,y);
  };
  const paper=(x,y)=>{
    r(k,x,y,7,8);r(cream,x+1,y+1,5,6);r(amber,x+2,y+2,3);r(amber,x+2,y+4,2);
    r(white,x+1,y+1,2);r(gold,x+5,y+6);
  };
  switch(id){
    case 'typescript':{
      const x=3+wave(t,2),y=1+t;
      r(k,x,y,10,7);r(cream,x+1,y+1,8,5);
      p(amber,x+1,y+1,x+5,y+4,x+8,y+1);r(red,x+4,y+3,2,2);
      for(const i of [1,4,7])if(y>=6)r(sky,x+i,y-5+i%2,1,3);
      break;
    }
    case 'javascript':{
      for(let i=0;i<10;i++){
        const z=a+i*Math.PI/5,x=18+Math.round(15*Math.cos(z)),y=15+Math.round(12*Math.sin(z));
        const color=i%2?gold:mint;
        if(i%3===0)star(x,y,color,1);else r(i%2?cream:gold,x,y,2,2);
      }
      break;
    }
    case 'html':case 'vue':{
      for(let i=0;i<5;i++){
        const h=(t+i*5)%24,x=4+Math.round(6.5*i)+wave(h+i*3,2);
        if(id==='html'){
          const y=2+h;
          o(rose,x,y,2,1);r(pink,x-1,y,3);r(cream,x,y-1);r(red,x+1,y+1);
        }else{
          const y=26-h;
          r(amber,x,y,2,2);r(cream,x,y);p(mint,x-2,y-2,x,y-1,x+2,y-2);
          r(white,x-1,y-2);r(gold,x+2,y-1);
        }
      }
      break;
    }
    case 'css':{
      for(const s of [-1,1])for(let j=0;j<19;j++){
        const x=18+s*(13+wave(t+j,2)),y=8+j+2*b;
        r(s<0?red:blue,x-1,y,3);r(s<0?pink:mint,x,y);
        if((j+t)%8===0)star(x,y,cream,1);
      }
      break;
    }
    case 'rust':{
      for(let i=0;i<6;i++){
        const h=3+(t+4*i)%12,z=(i+1)*Math.PI/13;
        const x=20-Math.round(h*Math.cos(z)),y=13-Math.round(.77*h*Math.sin(z));
        p(amber,x,y,x+2,y+2);star(x,y,i%2?gold:cream,i%3===1?2:1);
      }
      if(t>=6&&t<15)star(24,9+d,white,2);break;
    }
    case 'go':{
      const x=28,y=9+d;
      o(k,x,y,5,5);o(steel,x,y,4,4);o(silver,x,y-1,4,3);
      for(let i=0;i<6;i++){
        const z=i*Math.PI/3+a;
        r(navy,x+Math.round(4*Math.cos(z)),y+Math.round(4*Math.sin(z)));
      }
      o(k,x,y,2,2);r(cream,x,y);star(x-3,y-3,white,1);break;
    }
    case 'java':{
      const y=1+Math.floor(16*(t/18)**2),x=3+Math.floor(t/3);
      if(t<=15){
        f(white,k,x,y+2,x+4,y,x+7,y+2,x+7,y+6,x+3,y+8,x,y+6);
        f(silver,null,x+3,y+4,x+6,y+2,x+6,y+6,x+3,y+8);
        p(cream,x+1,y+3,x+3,y+4,x+3,y+6);
      }else for(const s of [-1,1])star(12+s*(t-15),12+beat(t+3)*2,cream,1);
      break;
    }
    case 'python':{
      const x=28-Math.round(8*rise),y=16-Math.round(10*rise);
      o(k,x,y,4,4);o(rose,x,y,3,3);o(red,x,y-1,3,2);r(white,x-2,y-2,2);
      r(k,x,y-5,1,3);r(teal,x+1,y-5,3,2);r(leaf,x+2,y-5,2);
      if(t>=5&&t<=18)star(x+7,y+beat(t),gold,1);break;
    }
    case 'c':{
      for(const s of [-1,1]){
        const y=10+2*d;
        const points=[18+s*15,y-5,18+s*12,y,18+s*15,y,18+s*11,y+7];
        p(blue,...points.map((v,i)=>i%2?v:v+s));p(mint,...points);
        star(points[6],points[7],white,1);
      }
      break;
    }
    case 'cpp':{
      for(const x of [12,24]){
        const y=28+beat(t+2);
        f(amber,k,x-3,y,x+3,y,x,33);
        r(gold,x-1,y+1,3,2);r(white,x,y+2,1,2);r(pink,x+4,y+3);
      }
      break;
    }
    case 'csharp':{
      const x=18+Math.round(13*Math.cos(a)),y=10+Math.round(5*Math.sin(a));
      o(k,x,y,4,4);o(gold,x,y,3,3);o(navy,x+1,y-1,2,2);r(cream,x-2,y+1);
      for(let i=1;i<=3;i++)star(18+wave(t+6-i*2,13),10+wave(t-i*2,5),lilac,1);
      break;
    }
    case 'sql':{
      for(let i=0;i<4;i++){
        const h=(t+6*i)%24;
        bubble(11+5*i+wave(h,2),26-h,2+i%2);
      }
      break;
    }
    case 'php':{
      const x=29-Math.round(4*rise),y=18-Math.round(12*rise);
      bubble(x,y,3+Math.round(rise*2));star(x-2,y-2,white,1);break;
    }
    case 'ruby':{
      for(let i=0;i<31;i++){
        const y=2+b+Math.round((15-i)**2*.04);
        [pink,gold,mint,blue].forEach((c,j)=>r(c,3+i,y+j));
        if((t+i)%11===0)r(white,3+i,y+1,1,2);
      }
      star(4,11+b,cream,2);star(32,12+b,cream,2);break;
    }
    case 'kotlin':{
      const x=5+Math.round(25*t/23),y=7+2*b;
      f(amber,rose,x,y-4,x+2,y-1,x+4,y-2,x+3,y+1,x+4,y+2,x,y+3,x-4,y+2,x-3,y,x-4,y-2,x-1,y-1);
      p(gold,x-1,y-1,x+1,y+2,x+2,y+4);r(red,x-2,y,2);break;
    }
    case 'swift':{
      for(let i=0;i<2;i++){
        const x=7+(t+12*i)%22,y=5+20*i;
        o(sky,x,y,6,2);o(white,x,y-1,3,3);o(white,x-3,y,3,1);o(cream,x+4,y,2,1);
      }
      break;
    }
    case 'dart':{
      for(let j=0;j<17;j++){
        const x=4+j,y=25+wave(t+j,4);
        r(j%4?sky:blue,x,y);if(j%5===0)star(x,y,cream,1);
      }
      break;
    }
    case 'latex':{
      const y=3+b;
      // Three miniature formula glyphs: pi, plus, infinity.
      for(const [c,offset] of [[k,1],[gold,0]]){
        const z=y+offset;
        r(c,2,z,6);r(c,3,z,1,5);r(c,6,z,1,5);r(c,7,z+4);
        r(c,11,z+2,5);r(c,13,z,1,5);
        p(c,23,z+2,25,z,27,z,31,z+4,33,z+2,31,z,27,z+4,25,z+4,23,z+2);
      }
      star(4+t,y+1,white,1);break;
    }
    case 'markdown':{
      paper(3+wave(t+6,2),3+Math.round(12*(1-rise)));
      paper(25+wave(t,2),3+Math.round(11*(1-rise)));break;
    }
    case 'idle':{
      for(let i=0;i<4;i++){
        const h=(t+6*i)%24,x=18+wave(h+4,13),y=26-h;
        o('#ffdc4940',x,y,3,3);r(white,x-2,y-1,2);r(white,x+1,y-1,2);
        r(amber,x-1,y,3,3);r(gold,x-1,y,3,2);r(white,x,y);
      }
      break;
    }
    default:throw Error('Missing trick for '+id);
  }
}

export function drawAward(g,partner,pose,t){
  if(pose==='Sleep')return sleep(g,partner,t);
  const rare=pose.startsWith('Rare'),trick=pose==='Trick'||pose.endsWith('Party');
  const id=partner.id,body=rare?alternateInk(g,id):g;
  g.save();
  if(trick&&id==='cpp')g.translate(0,-Math.round(3*Math.sin(Math.PI*t/23)));
  const roll=trick&&id==='dart';
  if(roll)barrelRoll(body,t,pose!=='Trick');
  else partner.draw(body,id,3,t);
  if(rare){
    const {sparkle:star}=pen(g);
    if(id==='python')star(11,15+wave(t),white,1);
    if(t<14)star(6,7+beat(t),mint,t<8?2:1);
    if(t>=9)star(29,24+beat(t),cream,t>15?2:1);
  }
  if(pose!=='Trick'&&!roll)dress(g,id,t);
  g.restore();
  if(trick)perform(g,id,t);
}

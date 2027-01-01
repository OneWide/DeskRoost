// Pixel furniture and annual trophies, each on its own 16 x 16 tile.
import {pen} from './pixel.mjs';

const k='#271837', cream='#fff1ba', white='#fffdec', gold='#ffcb47', amber='#dd7938',
  wood='#a45043', oak='#e08b4c', red='#eb435a', pink='#ff9b9f', rose='#9e2d53',
  green='#45cd84', teal='#1b7669', mint='#94f0db', sky='#80e8ff', blue='#4087ed',
  navy='#3f487e', silver='#bde2f2', lilac='#ce94ff', purple='#7652b2';

// Five rows of five pixels. Each medal carries the owner's own motif.
const enamel={
  typescript:[blue,31,17,27,21,31],  // envelope
  javascript:[amber,4,14,31,14,4],
  html:[rose,4,14,21,21,31],
  css:[purple,17,27,14,27,17],
  vue:[teal,1,7,21,12,4],
  rust:[rose,17,21,14,31,10],
  go:[blue,17,31,21,31,14],
  java:[wood,10,4,31,21,14],
  python:[navy,15,8,14,2,30],
  c:[teal,10,31,10,31,10],
  cpp:[navy,4,31,21,31,10],
  csharp:[purple,17,27,21,31,14],
  sql:[blue,0,22,31,22,0],
  php:[purple,14,31,21,4,6],
  ruby:[rose,14,31,27,14,4],
  kotlin:[amber,17,31,10,14,4],
  swift:[rose,17,27,14,4,6],
  dart:[blue,16,28,31,12,8],
  latex:[navy,31,10,10,10,11],
  markdown:[purple,17,27,21,17,17],
  idle:[blue,4,14,31,21,31]
};

function trophy(g,id){
  const {rect:r,path:p,oval:o,poly:f}=pen(g);
  const [color,...mark]=enamel[id];
  for(const x of [0,11]){
    p(k,x,3,x,5,x+2,8,x+4,8,x+4,2,x,2,x,3);
    p(gold,x+1,3,x+1,5,x+3,7,x+3,3,x+1,3);
    r(cream,x+1,3);
  }
  r(k,5,9,6,5);r(amber,6,9,4,5);r(gold,7,10,2,3);
  r(k,2,12,12,4);r(wood,3,13,10,2);r(cream,5,13,6,2);r(amber,6,14,4);
  f(gold,k,2,1,13,1,12,8,9,11,6,11,3,8);
  r(amber,11,2,1,6);r(cream,4,2,1,6);r(white,4,3);
  r(k,2,0,12,2);r(cream,3,1,10);r(white,4,1,4);
  o(color,7,5,3,3);
  for(let y=0;y<5;y++)for(let x=0;x<5;x++)if(mark[y]&(16>>x))r(white,x+5,y+3);
  r(cream,7,9,2);
}

export function drawSouvenir(g,id,kind){
  if(kind==='Year')return trophy(g,id);
  const {rect:r,path:p,oval:o,poly:f,sparkle:star}=pen(g);
  const box=(x,y,w,h,c,glint)=>{
    r(k,x,y,w,h);r(c,x+1,y+1,w-2,h-2);
    if(glint)r(glint,x+1,y+1,w-2);
  };
  const orb=(x,y,a,b,c)=>{o(k,x,y,a,b);o(c,x,y,a-1,b-1)};
  const bloom=(x,y,c)=>{p(teal,x,y,x,10);o(c,x,y,2,2);star(x,y,cream,1)};
  const glass=(x,y,a,b)=>{orb(x,y,a,b,blue);o(sky,x,y-1,a-1,b-2);r(white,x-1,y-2,2)};
  switch(id){
    case 'typescript':{
      box(6,8,4,7,wood);r(oak,7,9,1,5);box(3,13,10,3,oak);
      orb(8,6,6,5,rose);r(k,2,6,13,5);r(red,3,6,11,4);
      o(red,7,5,4,3);r(pink,5,3,5);r(k,4,6,7,2);r(cream,5,7,5);
      r(k,12,1,1,7);r(gold,11,0,4,3);r(cream,11,0,3);break;
    }
    case 'javascript':{
      box(3,4,10,11,blue,sky);r(navy,5,6,6,7);r(sky,4,5,1,6);r(white,4,6,1,3);
      box(4,1,8,4,wood,oak);star(7,7,gold,1);star(9,11,mint,1);r(cream,6,12);break;
    }
    case 'html':{
      for(const x of [2,11])box(x,8,3,7,wood);
      bloom(3,5,red);bloom(8,3,pink);bloom(12,6,lilac);
      r(green,4,7,3,2);r(teal,9,7,3,2);
      box(1,9,14,4,wood,oak);r(gold,3,11);r(gold,12,11);break;
    }
    case 'css':{
      box(1,2,14,13,oak,cream);r(navy,3,4,10,9);r(gold,2,3);r(gold,13,13);
      for(const x of [5,10]){
        o(lilac,x,7,2,2);o(pink,x,10,1,2);r(cream,x,6);
      }
      r(k,7,6,2,6);r(gold,7,8,1,3);break;
    }
    case 'vue':{
      orb(4,8,4,4,green);o(k,4,8,2,2);p(mint,1,7,2,6,4,6);
      f(green,k,9,10,14,5,15,6,10,13);r(mint,13,5,2);
      box(4,6,8,9,teal,green);r(green,5,8,4,5);r(mint,6,8,1,3);star(9,11,cream,1);
      r(sky,14,9);r(sky,15,11);break;
    }
    case 'rust':{
      for(const x of [2,10])box(x,8,4,8,wood);
      box(0,7,16,4,wood,oak);r(cream,2,8,4);r(gold,2,9);r(gold,13,9);
      box(2,4,5,4,navy,silver);p(k,9,7,12,2,13,2,10,7);p(silver,10,6,12,3);
      r(k,10,1,5,3);r(sky,11,2,3);break;
    }
    case 'go':{
      box(5,2,6,5,wood,oak);r(k,6,4,4,2);
      box(1,5,14,10,rose,red);r(red,2,7,12,5);r(pink,3,7,4);
      r(k,2,9,12);box(6,8,4,4,gold,cream);r(cream,3,13,2);break;
    }
    case 'java':{
      box(2,12,13,4,wood,oak);r(k,11,3,2,10);r(gold,11,5,1,6);
      glass(6,9,4,4);o(wood,6,10,3,2);r(cream,4,9,2);r(k,5,3,3,4);r(cream,6,3,1,3);
      box(3,0,7,5,silver,white);r(wood,4,3,5);r(k,9,4,4);break;
    }
    case 'python':{
      for(const [x,y,c] of [[1,10,teal],[3,6,rose],[2,2,navy]]){
        box(x,y,12,5,c);r(cream,x+3,y+1,8,2);r(gold,x+1,y+2);r(amber,x+4,y+2,5);
      }
      r(red,9,4,2,4);r(pink,9,4,1,3);break;
    }
    case 'c':{
      box(1,11,14,4,navy,silver);
      for(const x of [3,8]){
        r(k,x+1,1,3,3);box(x,2,5,10,teal,mint);r(green,x+1,6,3,5);
        r(white,x+1,5,1,4);r(k,x+1,7,3);r(k,x+2,6,1,3);
      }
      r(gold,11,13,2);break;
    }
    case 'cpp':{
      box(1,3,14,12,navy,silver);r(blue,3,5,10,8);r(gold,2,4);r(gold,13,13);
      for(let i=0;i<8;i++){
        const a=i*Math.PI/4;
        r(gold,7+Math.round(4*Math.cos(a)),8+Math.round(4*Math.sin(a)),2,2);
      }
      orb(8,9,3,3,amber);o(gold,8,8,2,2);r(k,7,8,2,2);break;
    }
    case 'csharp':{
      o(k,8,13,7,2);o(navy,8,13,6,1);
      for(const [x,y,c] of [[4,5,blue],[11,4,purple],[8,1,lilac]]){
        f(c,k,x-3,y+4,x,y,x+3,y+4,x+2,13,x-2,13);
        p(white,x-1,y+3,x,y+1,x,y+7);r(mint,x+1,y+4,1,3);
      }
      break;
    }
    case 'sql':{
      box(2,12,12,4,navy,silver);box(4,4,8,10,blue,sky);
      r(k,10,5,5,3);r(silver,10,6,4);r(sky,13,9,2,2);r(sky,14,12);
      p(k,6,4,6,2,10,2);p(mint,7,4,7,3,10,3);orb(8,9,3,3,sky);
      p(navy,7,8,8,10,9,8);break;
    }
    case 'php':{
      box(4,12,8,4,navy,silver);orb(8,10,7,3,navy);o(sky,8,9,6,2);
      p(blue,3,9,3,5,5,4,8,8,11,4,13,5,13,9);r(mint,7,2,2,9);
      p(white,8,8,8,2,10,1);star(5,2,sky,1);r(white,4,9,3);break;
    }
    case 'ruby':{
      box(2,2,12,8,rose,oak);r(k,4,4,8,4);r(pink,5,4,6);
      box(1,8,14,7,wood,oak);r(rose,2,9,12,2);r(gold,6,11,4,2);
      f(red,k,4,7,6,5,10,5,12,7,8,11);r(pink,6,7,5);star(7,7,cream,1);break;
    }
    case 'kotlin':{
      box(2,4,12,11,wood,amber);box(1,2,14,4,wood,oak);r(cream,3,3,5);
      r(k,4,7,8,8);r(oak,2,9,2);r(oak,12,11,2);
      f(amber,rose,5,12,5,9,7,11,9,7,11,12,10,14,6,14);star(8,12,gold,1);
      r(k,1,14,14);break;
    }
    case 'swift':{
      box(6,10,4,6,wood);box(3,5,10,8,oak,amber);orb(8,8,2,2,wood);r(k,7,7,2,3);
      f(red,k,1,6,8,0,15,6,12,6,8,3,4,6);r(pink,7,2,2);r(gold,7,11,5);break;
    }
    case 'dart':{
      orb(8,11,7,4,navy);o(blue,8,10,6,3);r(sky,4,9,1,3);r(white,10,9,1,3);r(white,5,10,6);
      r(k,3,1,2,8);f(red,k,4,1,12,3,4,5);r(cream,5,2,2);break;
    }
    case 'latex':{
      box(5,2,6,5,wood,oak);box(4,5,8,4,lilac,white);orb(8,10,6,5,navy);
      o(blue,7,9,4,3);o(navy,8,11,4,2);r(white,4,8,1,3);r(sky,5,8,2);star(10,10,cream,1);break;
    }
    case 'markdown':{
      box(2,9,7,6,wood,gold);r(cream,3,11,5,2);r(rose,4,12,3);
      f(cream,k,6,10,7,5,11,1,15,1,13,6,9,9);p(amber,5,12,8,8,13,3);
      p(white,8,5,11,2,14,2);r(k,12,6,2);break;
    }
    case 'idle':{
      o(k,8,14,7,1);f(cream,k,5,5,10,5,12,14,3,14);
      r(red,5,7,6,2);r(red,4,11,8,2);r(k,7,11,2,3);
      box(4,2,8,5,gold,cream);r(white,6,3,2,3);f(red,k,3,3,8,0,12,3);
      r(gold,0,4,3);r(gold,13,4,3);break;
    }
    default:throw Error('Missing keepsake for '+id);
  }
}

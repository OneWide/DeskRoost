// 36 x 34. Three milestones, 24 frames. No subpixel painting.
export function tech(g,id,stage,t){
  const ink='#271837',cream='#fff5cf',white='#fffef4',gold='#ffc84d',orange='#f68231',
    pink='#ff8589',teal='#35b297',mint='#92ffe2',blue='#519fec',sky='#91e7ff',
    steel='#5771a5',indigo='#3c3371',lip='#ba543e',purple='#9861e5',ice='#dddeff';
  const grown=stage>1,full=stage>2,round=Math.round;
  const wave=(f=0,r=1,k=1)=>round(r*Math.sin((t+f)*k*Math.PI/12));
  const blink=t===18;
  function r(c,x,y,w=1,h=1){g.fillStyle=c;g.fillRect(x,y,w,h)}
  function o(c,x,y,w,h){
    for(let j=-h;j<=h;j++){
      const a=round(w*Math.sqrt(1-j*j/(h+.32)**2));
      r(c,x-a,y+j,2*a+1);
    }
  }
  function b(c,x,y,w,h){r(c,x+1,y,w-2,h);r(c,x,y+1,w,h-2)}
  function dot(c,x,y){r(c,x-1,y,3);r(c,x,y-1,1,3);r(white,x,y)}
  function eye(x,y){
    if(blink){r(ink,x,y+1,2);return}
    r(ink,x,y-1,2,3);r(white,x,y-1);
  }
  function pin(x,y){r(ink,x-1,y-1,3,3);r(gold,x,y)}
  function gear(x,y,a){
    const teeth=c=>{
      for(let n=0;n<8;n++){
        const u=n*Math.PI/4+a,m=round(5*Math.sin(u)),v=round(5*Math.cos(u));
        if(c===ink)r(c,x+m-1,y+v-1,3,3);else r(c,x+m,y+v);
      }
    };
    teeth(ink);o(ink,x,y,5,5);o(orange,x,y,4,4);o(gold,x,y-1,4,3);
    teeth(gold);o(lip,x,y,2,2);pin(x,y);r(cream,x-3,y-2,2);
  }
  function go(){
    const cyan='#47c5ea',shade='#2a7fbc',fur='#cef9fd';
    const y=(grown?17:21)+wave(0,1,2),x=grown?16:18;
    if(grown){
      for(const d of [-1,1]){
        o(ink,x+5*d,30,4,2);o(shade,x+5*d,30,3,1);
      }
      o(ink,x,25,8,6);o(shade,x,25,7,5);o(fur,x,26,5,4);
    }
    for(const d of [-1,1]){
      const m=x+d*(grown?8:7);
      o(ink,m,y-5,3,3);o(cyan,m,y-5,2,2);o(pink,m,y-5,1,1);
    }
    o(ink,x,y,grown?10:9,8);o(shade,x,y,grown?9:8,7);o(cyan,x,y-1,grown?9:8,6);
    r(sky,x-3,y-6,5);
    for(const d of [-1,1]){
      const m=x+4*d;
      o(ink,m,y,3,3);o(white,m,y,2,2);eye(m-1,y);
      r(pink,m+2*d-1,y+3,3);
    }
    o(fur,x,y+3,3,2);r(ink,x-1,y+2,3,2);
    r(ink,x-2,y+4,5,3);r(white,x-1,y+4);r(white,x+1,y+4,1,2);
    if(!grown){
      b(ink,6,27,25,6);r(lip,7,28,23,4);r(orange,7,28,23);
      for(const d of [-1,1]){o(ink,x+d*6,27,3,2);o(cyan,x+d*6,27,2,1)}
      r(gold,16,30,5);return;
    }
    if(full){
      r(ink,6,y-6,21,3);
      for(const d of [-1,1]){
        const m=x+4*d;
        b(ink,m-4,y-10,9,7);b(orange,m-3,y-9,7,5);r(gold,m-2,y-9,5);
        r(lip,m-2,y-8,5,3);r(steel,m-1,y-8,3,2);r(sky,m-1,y-8,2);r(white,m,y-8);
      }
      pin(16,y-6);
    }
    o(ink,10,26,3,2);o(cyan,10,26,2,1);
    const v=wave(0,1,2),m=28+(full?v:0),n=19+(full?Math.abs(v):0);
    r(ink,m-1,n,4,10);r(ice,m,n,2,8);r(steel,m+1,n+1,1,7);
    b(ink,m-3,n-3,8,7);r(ice,m-2,n-2,6,4);r(ink,m,n-4,2,4);r(steel,m-1,n+1,5);
    if(full){pin(m+1,n-2);if(v<0)dot(gold,32,14)}
    o(ink,m-2,26,3,2);o(cyan,m-2,26,2,1);
    if(full){r(steel,27,28,2,4);pin(28,31)}
  }
  function turtle(){
    const leaf='#79d54c',deep='#157064',lime='#dcff75';
    const y=(full?18:20)+wave(0,1);
    if(!grown){
      o(ink,18,24,7,8);o(teal,18,24,6,7);o(lime,17,23,5,6);
      b(ink,14,21,9,8);r(deep,15,22,7,6);
      for(let x=15;x<=21;x+=3){r(orange,x,20,1,2);r(gold,x,28,1,2)}
      r(wave(0,1,2)?mint:cream,17,23,3,3);r(white,16,18,3);return;
    }
    for(const d of [6,10,17,22]){
      const a=wave(d,1,2);
      b(ink,d+a,26,5,7);r(leaf,d+1+a,28,3,4);r(deep,d+1+a,30,3);
    }
    o(ink,15,y+4,11,7);o(deep,15,y+4,10,6);o(teal,15,y+2,9,5);
    b(ink,3,y+5,24,4);r(leaf,4,y+6,22,2);r(lime,6,y+6,15);
    const top=y-(full?10:6);
    b(ink,8,top,15,y+5-top);b(deep,9,top+1,13,y+3-top);
    for(const m of [10,13,16,19]){r(gold,m,top-1,1,3);r(orange,m,y+3,1,3)}
    for(let j=top+3;j<y+3;j+=3){r(gold,7,j,3);r(gold,21,j,3)}
    b(ink,11,top+2,9,y+1-top);r(teal,12,top+3,7,y-1-top);
    if(full){
      const hot=wave(0,1,3)>0;
      r(hot?lime:mint,13,top+4,5,5);r(cream,14,top+5,3,3);
      for(let k=0;k<3;k++)r((t>>2)%3===k?white:leaf,13+2*k,y,1,2);
      if(hot)dot(lime,23,5);else dot(mint,6,9);
    }else r(lime,14,y-2,3,3);
    const ny=y+3+wave(4);
    o(ink,27,ny,6,6);o(leaf,27,ny,5,5);r(lime,25,ny-4,4);
    o(lime,28,ny+2,4,2);eye(27,ny-1);r(pink,24,ny+1,2);r(ink,30,ny+2,3);
  }
  function robot(){
    if(!grown){gear(18,26,t*Math.PI/24);return}
    const y=(full?10:13)+wave(0,1,2);
    for(const d of [-1,1]){
      b(ink,15+d*5,26,7,7);r(blue,16+d*5,28,5,4);r(steel,16+d*5,30,5,2);
      if(full)gear(18+d*11,y+12,d*t*Math.PI/24);
    }
    b(ink,11,20,15,10);r(steel,12,21,13,8);r(blue,13,22,11,5);
    if(!full){for(const d of [-1,1])b(ink,16+d*9,22,5,7);gear(18,26,t*Math.PI/24)}
    else{b(ink,14,23,9,5);r(mint,15,24,7,3);r(white,16,25,3+t%4)}
    r(ink,17,y-4,3,5);pin(18,y-5);r(t%8<4?pink:gold,18,y-5);
    b(ink,8,y-1,21,14);b(blue,9,y,19,12);r(sky,11,y,15,2);r(steel,10,y+11,17);
    b(ink,10,y+2,17,9);b(indigo,11,y+3,15,7);
    for(const d of [-1,1]){
      const x=18+4*d;
      r(mint,x-1,y+(blink?6:4),3,blink?1:4);r(cream,x,y+(blink?6:4));
      r(pink,x-2,y+8,4);
      b(ink,x+6*d-1,y+3,3,6);r(orange,x+6*d,y+4,1,4);
    }
    r(cream,17,y+7,3);
  }
  function cat(){
    function shard(x,y,w,h){
      for(let j=-h;j<=h;j++){
        const n=round(w*(1-Math.abs(j)/h));
        r(ink,x-n,y+j,2*n+1);
        if(n){r(purple,x-n+1,y+j,2*n-1);r(j<0?ice:'#ed93ff',x-n+1,y+j,n)}
      }
    }
    if(!grown){shard(18,23+wave(),6,8);shard(10,28,3,4);shard(26,28,3,4);dot(cream,25,18+wave());return}
    const y=(full?18:20)+wave();
    for(const d of [-1,1]){
      const x=18+d*7;
      for(let j=0;j<9;j++){
        const w=1+Math.floor(j/2);
        r(ink,x-w,y-11+j,2*w+1);
        if(j>0)r(purple,x-w+1,y-11+j,2*w-1);
        if(j>3)r('#ffa6ed',x-w+2,y-11+j,2*w-3);
      }
    }
    o(ink,18,27,7,5);o(purple,18,27,6,4);
    for(const d of [-1,1]){o(ink,18+d*4,30,3,2);o(ice,18+d*4,30,2,1)}
    o(ink,18,y,10,8);o('#7046ba',18,y-1,9,7);o(purple,18,y,9,6);
    o(ice,18,y+3,6,3);shard(18,y-4,3,4);
    for(const d of [-1,1]){eye(17+d*5,y+1);r(pink,17+d*6,y+3,3)}
    r(ink,17,y+2,3);r(ink,18,y+3);
    if(full){
      shard(18,28,3,4);
      for(const d of [-1,1]){
        const dx=d*wave(6,14),dy=d*wave(0,5);
        if(dy>=0||Math.abs(dx)>10)shard(18+dx,18+dy,3,4);
        else dot(cream,18+dx,8+dy);
      }
    }
  }
  function aquarium(){
    const x=full?5:grown?8:11,w=37-x*2,y=full?5:grown?13:18;
    b(ink,x,y,w,33-y);r(steel,x+1,y+1,w-2,31-y);r('#197ca1',x+2,y+2,w-4,28-y);
    r('#54cad2',x+2,y+2,w-4,3);r(mint,x+2,y+3,w-4);
    r(cream,x+2,y+3,1,5);r(cream,x+4,y+3,3);
    r(indigo,x+2,28,w-4,2);r(gold,x+4,29,w-8);
    if(!grown){
      for(const [m,n] of [[15,27],[21,27],[18,25]]){o(gold,m,n,2,2);o(orange,m,n,1,1);r(cream,m-1,n-1)}
      r(white,23,24-t%4);return;
    }
    if(full){
      r(ink,x+1,17,w-2,3);r(blue,x+2,18,w-4);r(sky,x+3,18,8);
      for(let m=9;m<29;m+=3){
        const h=(m%7)+2;
        r(teal,m,29-h,2,h);r(mint,m+wave(m),28-h,2,3);
      }
      o(pink,19,26,3,2);r(cream,19,24,1,3);
    }
    const m=18+wave(0,full?5:3),n=(full?12:22)+wave(0,1,2),d=wave(6,2)>=0?1:-1;
    r(orange,m-5*d,n-2,2,5);r(gold,m-4*d,n-1,2,3);
    o(ink,m,n,4,3);o(orange,m,n,3,2);r(gold,m-2,n-1,5,2);r(cream,m-1,n+1,3);
    r(ink,m+2*d,n);r(white,m+d,n-1);
    r(mint,11,n-1-t%4);r(white,25,n-t%3);
  }
  if(id==='go')go();
  if(id==='c')turtle();
  if(id==='cpp')robot();
  if(id==='csharp')cat();
  if(id==='sql')aquarium();
}

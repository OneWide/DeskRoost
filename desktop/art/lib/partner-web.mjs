// Original pixel companions, each frame is 36 x 34.
export function web(g,id,stage,t){
  const k='#271837',c='#fff3bf',w='#fffdeb',y='#ffcd4d',o='#ef8243',p='#ff7284',f='#d74365',
   b='#4087ed',navy='#3c478f',a='#90ebff',sea='#187675',leaf='#31c77f',lime='#c2f378',v='#9d72e9';
  const r=(col,x,h,dx=1,dy=1)=>{g.fillStyle=col;g.fillRect(x,h,dx,dy)};
  function line(col,x,h,u,z){
    const n=Math.max(1,Math.abs(u-x),Math.abs(z-h));
    for(let i=0;i<=n;i++)r(col,x+Math.round(i*(u-x)/n),h+Math.round(i*(z-h)/n));
  }
  function poly(col,...q){
    // Convex folded-paper facets
    const pts=[];
    for(let j=0;j<q.length;j+=2){
      const x=q[j],h=q[j+1],u=q[(j+2)%q.length],z=q[(j+3)%q.length],n=Math.max(1,Math.abs(z-h),Math.abs(u-x));
      for(let i=0;i<=n;i++)(pts[h+Math.round((z-h)*i/n)]??=[]).push(x+Math.round((u-x)*i/n));
    }
    pts.forEach((xs,h)=>r(col,Math.min(...xs),h,Math.max(...xs)-Math.min(...xs)+1));
  }
  function orb(col,x,h,u,z){
    for(let i=-z;i<=z;i++){
      const d=Math.floor(u*Math.sqrt(1-(i/(z+.28))**2));r(col,x-d,h+i,2*d+1);
    }
  }
  function star(x,h,col,u=2){
    r(col,x-u,h,u*2+1);r(col,x,h-u,1,u*2+1);r(w,x,h)
  }
  const wave=(phase=0,amp=1,period=24)=>Math.round(amp*Math.sin(2*Math.PI*(t+phase)/period));
  const high=stage===3,mid=stage>1;
  const blink=t===17||t===18;
  const eye=(x,z)=>{r(k,x,z+1,2,blink?1:3);if(!blink)r(w,x,z+1)};
  function flower(x,z,color=p){
    orb(k,x,z,3,3);r(color,x-1,z-2,3,5);r(color,x-2,z-1,5,3);r(y,x,z);r(w,x-1,z-1)
  }
  function sprout(x,z,s,u){
    const X=x+s*u,Z=z-u+2;
    orb(k,X,Z,u,u-2);orb(leaf,X,Z,u-1,u-3);line(sea,x,z,X+s,Z);line(lime,X-1,Z-u+4,X+1,Z-u+4);
  }
  function pot(){
    poly(k,10,26,26,26,24,32,12,32);
    poly('#b14a58',11,27,25,27,23,31,13,31);
    r(o,13,28,8,3);r(y,14,29,4);r(k,9,24,19,4);r(o,10,25,17,2);r(c,11,25,11);
  }
  if(id==='typescript'){
    if(!mid){
      poly(k,8,24,21,19,29,28,17,32);
      poly(c,10,24,21,20,27,28,17,31);
      poly(b,11,24,21,20,18,29);poly(a,12,24,21,20,16,26);line(navy,18,30,27,28);
      star(23,16+wave(),y,1);
      return;
    }
    if(high){
      const x=24+wave(6,3),z=5+wave(0,2);
      r(k,x-1,z-1,10,8);r(c,x,z,8,6);line(o,x,z+1,x+4,z+4);line(o,x+4,z+4,x+7,z+1);r(f,x+3,z+3,2,2);
      star(10,8+wave(),y);
    }
    const d=(high?0:1)+wave(0,1,12);
    for(const x of [16,21]){r(k,x,27+d,2,5-d);r(k,x,31,4,2);r(o,x+1,31,2)}
    poly(k,4,15+d,17,21+d,17,28+d,6,23+d);poly(b,5,17+d,15,21+d,16,26+d,7,22+d);
    poly(k,9,20+d,22,14+d,26,24+d,21,29+d,15,29+d);
    poly(b,11,21+d,21,15+d,25,24+d,21,28+d,16,28+d);
    poly(a,13,23+d,25,21+d,22,27+d,17,28+d);
    poly(w,18,22+d,25,21+d,22,27+d);
    poly(k,15,19+d,19,11+d,24,13+d,28,19+d,24,23+d,17,22+d);
    poly(b,16,19+d,19,13+d,24,14+d,27,19+d,24,22+d,17,21+d);
    poly(a,16,19+d,19,13+d,24,14+d);
    poly(k,26,17+d,31,20+d,26,21+d);r(y,27,19+d,2);r(o,27,20+d,1);
    eye(23,15+d);r(p,23,20+d,2);
    const z=high?11+wave(0,4,8):17+d;
    poly(k,8,z,20,21+d,15,26+d,12,24+d);poly('#3172c6',9,z+2,19,21+d,15,25+d,13,24+d);
    poly(a,9,z+2,18,21+d,14,22+d);line(w,10,z+3,15,20+d);
  }else if(id==='javascript'){
    // A firefly hovers over the same bud that glows on the first day.
    sprout(18,31,-1,5);sprout(18,31,1,5);r(k,12,31,13,2);r(sea,13,31,11);
    if(!mid){
      orb(k,18,23,5,5);orb(o,18,23,4,4);orb(y,18,22,3,3);star(17,22,w,1);star(24,15+wave(),y);
      return;
    }
    const x=18+wave(6,high?3:1),z=(high?15:18)+wave(0,2);
    if(high){
      for(let i=0;i<3;i++)orb('#ffdc491c',x-3,z+3,7+i*2,6+i*2);
      star(5,10+wave(0,3),y,t%8<4?2:1);star(29,21+wave(4,3),y);star(27,5+wave(5),c,1);
    }
    const wing=wave(0,2,6);
    orb(k,x-5,z-5-wing,4,5);orb(a,x-5,z-5-wing,3,4);
    orb(k,x-8,z-2-wing,5,3);orb(a,x-8,z-2-wing,4,2);r(w,x-11,z-3-wing,4);
    orb(k,x-3,z+3,7,6);orb(o,x-3,z+3,6,5);orb(y,x-4,z+3,5,4);orb(c,x-5,z+3,3,3);r(w,x-7,z+1,3);
    line(k,x+3,z-3,x+1,z-8);line(k,x+6,z-4,x+9,z-8);
    for(const i of [1,9]){orb(k,x+i,z-8,1,1);r(y,x+i,z-8)}
    orb(k,x+4,z,6,6);orb('#593862',x+4,z,5,5);orb(y,x+5,z,4,4);
    eye(x+3,z-3);eye(x+7,z-3);r(p,x+2,z+2,2);r(p,x+8,z+2,2);r(k,x+5,z+2,2);
  }else if(id==='vue'){
    const x=18+wave();
    r(k,17,mid?13:19,3,8);r(sea,18,mid?14:19,1,9);
    sprout(18,24,-1,5);sprout(18,23,1,5);
    if(mid){
      orb(k,x,16,9,7);orb(leaf,x,16,8,6);
      orb(sea,x,18,7,4);orb(leaf,x,14,7,5);orb(lime,x-2,12,4,2);
      sprout(x,17,-1,6);sprout(x,16,1,6);
      r(leaf,x-5,15,11,5);
      eye(x-3,15);eye(x+2,15);r(p,x-5,19,2);r(p,x+4,19,2);
    }
    if(high){
      flower(x-7,12);flower(x+7,13,c);flower(x,9,f);
      const m=27+wave(6,2),n=6+wave(0,2);
      for(const s of [-1,1])orb(y,m+s*2,n,1+wave(2,1,6),2);r(k,m,n,1,4);
    }
    pot();
  }else if(id==='html'){
    const l=mid?5:9,h=mid?16:21,H=mid?5:13;
    poly(k,l,h,18,H,36-l,h,36-l,31,l,31);
    r(sea,l+1,h,35-2*l,14-(h-16));r(a,l+2,h+1,33-2*l,11-(h-16));
    poly(navy,l+2,h,18,H+2,34-l,h);
    poly(a,l+3,h-1,18,H+2,14,h-1);poly(p,18,H+2,22,h-1,16,h-1);
    poly('#70dce6',19,H+2,33-l,h-1,24,h-1);
    line(c,l+2,h-1,18,H+1);line(y,18,H+1,34-l,h-1);
    r(k,l,h,37-2*l,2);r(y,l+1,h,35-2*l);
    for(let x=l+2;x<34-l;x+=8)line(w,x,h+4,x+2,h+2);
    if(mid){
      for(const x of [11,18,25]){r(sea,x,21,2,9);orb(leaf,x,26,4,3);r(lime,x-2,24,3)}
      if(high){flower(11,22);flower(25,22,v);flower(18,25,w);star(28,6+wave(),y);star(6,11+wave(6),c,1)}
    }
    for(const x of [14,22])r(navy,x,h+2,1,28-h);
    r(k,l-1,29,39-2*l,4);r(o,l,30,37-2*l,2);r(y,l,30,37-2*l);
  }else if(id==='css'){
    sprout(18,31,-1,5);sprout(18,31,1,5);
    if(!mid){
      orb(k,18,21,6,9);orb(v,18,21,5,8);
      for(let j=0;j<5;j++)line([a,p,y,leaf,b][j],14,17+j*2,22,19+j*2);
      r(c,16,15,2,3);star(26,13+wave(),p,1);return;
    }
    const x=18+wave(5,high?2:1),h=(high?15:18)+wave(0,2);
    const m=wave(0,2,8),span=Math.max(4,(high?6:5)+m);
    if(high){star(4,23+wave(0,3),y,1);star(30,26+wave(6),a);star(7,28+wave(),p,1)}
    for(const s of [-1,1]){
      const j=x+s*(span-1);
      orb(k,j,h+4,span-1,5);orb(v,j,h+4,span-2,4);orb(a,j,h+5,span-3,2);
      orb(k,j,h-3,span,high?7:5);orb(high?p:v,j,h-3,span-1,high?6:4);
      orb(high?o:b,j,h-2,span-2,high?4:3);orb(high?y:a,j,h-2,span-3,2);r(w,j-1,h-7,2,2);
      line(k,x+s,h-2,x+s*3,h-9);r(k,x+s*3,h-10,2,2)
    }
    orb(k,x,h+2,2,6);r(v,x-1,h+3,3,2);orb(k,x,h-1,3,3);r(w,x-2,h-2,1,2);r(w,x+1,h-2,1,2);
  }
}

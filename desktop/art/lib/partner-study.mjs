// Study desk concepts. Native 36 by 34, seamless 24 tick cycles.
export function study(g,id,stage,t){
 const k='#271837', cream='#fff0bf', white='#fffcf6', sun='#ffe16f', amber='#f5a238', copper='#ad5043', pink='#ff8788',
       brick='#b63747',red='#ef4a39',orange='#ff8037',blue='#4e5192',ice='#8de7f5',shadow='#aba1d1',paper='#ded9fa';
 const full=stage===3,egg=stage===1,blink=t===19||t===20;
 const wave=(amp,delay=0,n=1)=>Math.round(amp*Math.sin((t+delay)*n*Math.PI/12));
 const r=(c,x,y,w=1,h=1)=>{g.fillStyle=c;g.fillRect(18+x,y,w,h)};
 const line=(c,x,y,u,v,w=1)=>{
  const n=Math.max(1,Math.abs(u-x),Math.abs(v-y));
  for(let a=0;a<=n;a++)r(c,Math.round(x+(u-x)*a/n),Math.round(y+(v-y)*a/n),w,w);
 };
 const oval=(c,x,y,w,h)=>{
  for(let i=-h;i<=h;i++){const a=Math.round(w*Math.sqrt(1-(i/(h+.2))**2));r(c,x-a,y+i,1+2*a)}
 };
 const pill=(c,x,y,w,h)=>{r(c,x+1,y,w-2,h);r(c,x,y+1,w,h-2)};
 const eye=(x,y)=>{if(blink)r(k,x,y+1,3);else{r(k,x,y,2,3);r(white,x,y)}};
 const glint=(x,y,dt=0)=>{
  const m=(t+dt)%24;
  if(m<15){const n=1+(m>=5&&m<9?1:0);r(sun,x-n,y,n*2+1);r(sun,x,y-n,1,2*n+1);r(white,x,y)}
 };
 const heart=(x,y)=>{
  r(brick,x-2,y,2);r(brick,x+1,y,2);r(brick,x-3,y+1,7,2);r(brick,x-2,y+3,5);r(brick,x-1,y+4,3);r(brick,x,y+5);
  r('#ff6381',x-2,y+1,5,2);r(cream,x-2,y+1);r('#ff6381',x-1,y+3,3)
 };
 if(id==='rust'){
  const b=egg?22+wave(1):full?19+wave(1,0,2):22+wave(1,0,2);
  if(egg){
   oval(k,0,25,8,6);oval(cream,0,25,7,5);oval(orange,0,26,6,4);
   for(let i=-1;i<2;i++)line(amber,4*i,21,2*i,25);
   oval(k,1,b+2,6,4);oval(red,1,b+2,5,3);
   for(const s of [-1,1]){
    pill(k,3*s-1,b-4,5,6);r(orange,3*s,b-3,3,5);eye(3*s,b-3);
   }
   oval(k,0,28,9,4);oval(amber,0,28,8,3);oval(cream,0,27,8,2);
   for(const x of [-5,0,5])r('#ef985d',x-1,28,2,3);
   r(white,-5,26,8);return
  }
  const w=full?8:6;
  for(const s of [-1,1]){
   for(let j=0;j<3;j++){
    const x=s*(w-3+2*j),y=30+wave(1,j*4+s,2);
    line(k,x-2,b+4,x+s*2-2,y-2,3);line(red,x-1,b+4,x+2*s-1,y-2,1);
    r(k,x+s*2-2,y,3);r(orange,x+s*2-1,y-1);
   }
   const x=(w+4)*s,y=b+(full&&s===1?-2:1)+wave(1,s*4,2);
   line(k,s*w-1,b+4,x-1,y,3);line(red,s*w,b+5,x,y,1);
   if(full&&s===1){
    const a=wave(2,1);
    line(k,x-3,y+1,8+a-2,y-10,5);line('#7292ae',x-2,y+2,8+a-1,y-9,3);line(ice,x-2,y+1,8+a-1,y-9);
    oval(k,8+a,y-10,4,4);oval('#a3c5dc',8+a,y-10,3,3);r(white,5+a,y-11,1,3);
    r(k,7+a,y-14,3,5);r('#95acbb',8+a,y-7);
   }
   oval(k,x,y,4,4);oval(brick,x,y,3,3);oval(orange,x,y-1,3,2);r(cream,x-2,y-2,2);
   r(k,x,y-4,1,3);r(k,x,y-2,2,1);
  }
  oval(k,0,b+4,w+1,5);oval(brick,0,b+4,w,4);oval(orange,0,b+3,w,3);oval(red,0,b+4,w-1,2);
  for(const s of [-1,1]){
   const x=s*(w-4);
   pill(k,x-2,b-4,5,7);r(orange,x-1,b-3,3,6);eye(x-1,b-2);r(pink,x+s*2-1,b+3,3)
  }
  r(k,-1,b+4,3);r(k,-2,b+3);r(k,2,b+3);r(cream,-2,b+7,5);
  if(full)glint(-11,9,2);
 }else if(id==='java'){
  if(egg){
   const y=25-Math.max(0,wave(2));
   oval(k,0,31,7,1);oval(k,0,y,6,6);oval('#92423a',0,y,5,5);oval('#cb7141',-1,y-1,4,4);
   line(k,3,y-5,-1,y);line(k,-1,y,-1,y+3);line(k,-1,y+3,-3,y+5);
   r(cream,-3,y-3,2);r(amber,-4,y-2);r(cream,2,y+1);return
  }
  const y=full?17:21,w=full?10:8;
  oval(k,0,30,w+3,2);oval(shadow,0,30,w+2,1);r(white,-w-1,29,w*2+2);
  oval(k,w,y+5,5,5);oval(cream,w,y+5,4,4);oval(k,w,y+5,2,2);r(white,w+1,y+2,2);
  oval(k,0,y+4,w,26-y);r(k,-w,y,w*2+1,5);
  oval('#bb6b55',0,y+4,w-1,25-y);r('#bb6b55',1-w,y,2*w-1,6);
  oval(cream,-1,y+4,w-2,24-y);r(cream,1-w,y,2*w-3,5);r(white,2-w,y+3,2,3);
  r(k,-5,29,11);r(copper,-4,28,9);r(cream,-4,27,9);
  oval(k,0,y,w,full?5:3);oval(white,0,y,w-1,full?4:2);
  oval('#7a3834',0,y,w-2,full?3:1);r('#d97d46',3-w,y-1,5);
  if(full){
   pill(cream,-5,y-1,11,4);r(cream,-5,y-3,2,3);r(cream,4,y-3,2,3);r(cream,-4,y-2,2);r(cream,3,y-2,2);
   r(k,-3,y,1,blink?1:2);r(k,3,y,1,blink?1:2);r(copper,0,y+1);r(pink,-4,y+1);r(pink,4,y+1);
   r(red,-2,24,5);r(red,-1,25,3);r(red,0,26);r(red,-2,23,2);r(red,1,23,2);
   heart(0,4+wave(1));glint(11,10);glint(-10,6,11);
  }else{eye(-4,24);eye(2,24);r(copper,-1,26,2)}
  for(const x of [-1,1])for(let i=0;i<6;i++)r(cream,x*(full?6:3)+wave(1,i*2+3*x),y-(full?4:3)-i,2);
 }else if(id==='latex'){
  const y=egg?26:28;
  pill(k,-11,y-3,23,8);r(copper,-10,y-2,21,6);r(cream,-10,y-2,21,4);
  for(const x of [-10,10]){pill(k,x-2,y-4,5,9);r(amber,x-1,y-3,3,7);r(white,x-1,y-3,2,5);r(copper,x-1,y+2,2)}
  r(brick,-2,y-2,5,6);r(red,-1,y-2,2,5);r(sun,0,y,2,2);
  if(egg){glint(5,18);glint(-6,15,11);return}
  const a=full?9:7,b=(full?17:20)+wave(1);
  oval(k,0,23,a-1,5);oval(paper,0,23,a-2,4);
  for(const s of [-1,1]){oval(k,s*(a-2),22,3,4);oval(shadow,s*(a-2),22,2,3);r(white,s*(a-2)-1,20,2,3);r(amber,s*4-1,26,3);r(k,4*s-1,27,3)}
  oval(k,0,b,a+1,7);oval(paper,0,b,a,6);
  for(const s of [-1,1]){
   const x=s*(a-5);
   oval(white,x,b,a-5,4);
   if(blink)r(k,x-2,b+1,5);else{oval(amber,x,b,2,2);r(k,x-1,b-1,3,3);r(white,x-1,b-1)}
   r(pink,x+2*s-1,b+3,2);
  }
  r(copper,-1,b+2,3);r(amber,0,b+3);
  if(full){
   pill(k,-8,b-9,17,5);r(blue,-7,b-9,15,4);
   for(let i=-3;i<=3;i++){const w=12-3*Math.abs(i);r(k,-w,b-10+i,2*w+1);r(blue,-w+2,b-10+i,2*w-3)}
   r(sun,-1,b-11,3,2);line(amber,1,b-10,11,b-9);line(amber,11,b-9,12+wave(1),b-3);r(copper,11+wave(1),b-4,3,4);r(sun,11+wave(1),b-5,3,2);
  }
 }else if(id==='markdown'){
  if(egg){
   pill(k,-6,18,13,15);r(cream,-5,19,11,13);r(amber,-5,30,11,2);r(copper,-3,23,7);r(copper,-3,26,5);r(red,-1,17,3,4);glint(8,17);return
  }
  const y=full?10+wave(2):16;
  if(full){
   for(const s of [-1,1])for(let j=2;j>=0;j--){
    const x=s*(14-j),h=y+2+j*4+wave(3,2,2);
    line(k,x-2,h-2,s*7-2,y+7+j*2,5);
    line(paper,x-1,h-1,s*7-1,y+7+j*2-1,3);line(white,x-1,h-1,s*7-1,y+7+j*2-1)
   }
   r(k,3,y+15,4,6);r(red,4,y+16,2,4);glint(-11,29,5);glint(12,6)
  }
  pill(k,-9,y,19,17);r('#814054',-8,y+1,17,15);r(cream,-6,y+13,14,2);
  pill(k,-9,y,19,14);r('#ae4941',-8,y+1,17,12);r('#773451',-6,y+1,2,12);
  r('#ed7a47',-4,y+1,12,11);r(copper,-3,y+2,10,9);
  for(const x of [-4,6])for(const v of [1,10])r(sun,x,y+v,2,2);
  eye(-2,y+4);eye(4,y+4);r(cream,1,y+8,2);r(pink,-3,y+7,2);r(pink,5,y+7,2);
  r(sun,-8,y+3,2);r(sun,-8,y+10,2);
 }else if(id==='idle'){
  const b=full?12:15;
  oval(k,0,b,5,6);oval(amber,0,b,4,5);oval(k,0,b,3,4);
  pill(k,-8,b+4,17,26-b);r(copper,-7,b+5,15,24-b);r(amber,-6,b+5,13,24-b);
  r(k,-5,b+5,11,23-b);r(egg?blue:'#e87634',-4,b+6,9,21-b);
  if(!egg){oval(sun,0,24,3,3);line(sun,-1,23,wave(2),19+wave(1,1,2),2);r(cream,-1,23,3,4);r(white,0,23,1,3)}
  pill(k,-10,28,21,5);r(copper,-9,29,19,3);r(amber,-8,29,17);r(cream,-5,29,7);r(sun,-7,b+6,1,4);
  for(let i=0;i<5;i++){const w=3+i;r(k,-w-1,b+i,2*w+3);r(i<3?amber:copper,-w,b+i,2*w+1);r(sun,1-w,b+i,3)}
  r(k,-9,b+5,19);if(full){glint(-11,10+wave(2),0);glint(12,19+wave(2),12);glint(8,6+wave(1),6)}
 }
}

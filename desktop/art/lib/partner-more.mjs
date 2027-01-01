import {snake} from '../growth.mjs'
export function more(g,id,s,t) {
  const ink='#271837',ivory='#fff2cc',pink='#ff8e92',gold='#ffcd55',shine='#fff8eb',wave=Math.sin(t*Math.PI/12),f=Math.round(wave),b=t===18
  const r=(c,x,y,w=1,h=1)=>{g.fillStyle=c;g.fillRect(x,y,w,h)}
  const oval=(c,x,y,w,h)=>{
    for(let i=-h;i<=h;i++){
      const a=Math.round(w*Math.sqrt(1-(i/(h+.15))**2))
      r(c,x-a,y+i,2*a+1)
    }
  }
  const o=(c,x,y,w,h)=>{oval(ink,x,y,w,h);oval(c,x,y,w-1,h-1)}
  const eye=(x,y)=>{r(ink,x,y+1,2,b?1:3);if(!b)r(shine,x,y+1)}
  const star=(x,y,c=gold)=>{r(c,x-1,y,3);r(c,x,y-1,1,3);r(shine,x,y)}
  if(id==='python'){
    g.save();g.translate(18-86,32-118)
    snake(g,s===1?10+t:t,['Egg','Stack','Ribbon'][s-1],false);g.restore()
    return
  }
  if(id==='php'){
    const body='#8889de',lite='#bbbaff',purple='#6867b0',y=s===1?25:19+f
    if(s>1){
      o(purple,16,25,9,6)
      for(const i of [9,18]){o(body,i+2,29,3,3);r(ivory,i+1,31,3)}
      o(body,25,19,6,7);oval(pink,26,19,3,4)
    }
    o(body,17,y,s===1?7:9,s===1?6:8);oval(lite,17,y-3,5,2)
    o(body,9,y+1,5,6);oval('#eb99bf',9,y+1,3,4)
    eye(16,y-2);eye(22,y-2); r(pink,14,y+2,2)
    const d=s===1?0:f
    r(ink,19,y+2,5,6);r(body,20,y+1,3,5)
    r(ink,21,y+4,7,4);r(ink,26,y+1+d,4,6-d);r(body,20,y+4,8,3);r(body,27,y+2+d,2,4-d)
    r(lite,27,y+2+d,2)
    if(s===3){for(let i=0;i<3;i++){const h=(t+i*8)%24;const a=29-Math.round(h*.18)+i;const k=Math.round(15-13*Math.sin(h/24*2.45));r('#1789cf',a,k,2,3);r('#98feff',a,k)}star(24,6)}
    return
  }
  if(id==='ruby'){
    const y=s===1?26:s===2?21:15+f
    if(s>1){o('#8e4251',18,30,10,2);r(gold,10,29,17);r(ivory,14,29,5)}
    if(s===3){for(const x of [5,26]){o('#ffb8d2',x+2,13+f*2,4,5);o(ivory,x+2,18+f,4,3);r('#d881bd',x+1,18+f,2)}}
    const w=s===1?5:9
    for(let i= -Math.floor(w*.65);i<=w;i++){
      const a=w-Math.max(0,i,-i-1)
      r(ink,17-a,y+i,2*a+3)
      if(i=== -Math.floor(w*.65)||i===w)continue
      r(i<=-1?'#ff8188':'#bb2147',18-a,y+i,2*a+1)
      r(i<0?'#ffd2d6':'#f33d66',18-Math.floor(a/2),y+i,Math.floor(a/2)*2+1)
    }
    if(s>1){eye(14,y);eye(20,y)}
    if((t%12)<7)star(17,y-4,shine)
    if(s===3){star(10,6+f);star(28,23-f)}
    return
  }
  if(id==='swift'){
    if(s===1){o('#ffac63',17,26,6,6);r(ivory,14,22,4);r('#f65132',15,26,5,2);r(ink,19,24,1,2);return}
    const y=s===2?23:17+f*2
    o('#b75637',17,30,11,2);r('#feb955',9,29,16)
    for(const d of [-1,1]){
      const h=s===2?2:5+Math.round(Math.sin(t*Math.PI/6)*4)
      for(let i=0;i<9;i++){
        const k=y+1-Math.floor(h*i/8)
        r(ink,17+(6+i)*d,k-1,2,9-i)
        if(i<7)r('#ff814e',17+(6+i)*d,k,2,6-i)
      }
    }
    o('#f35e39',18,y,8,7);oval(ivory,18,y+2,6,4)
    r(ink,17,y-10,3,4);r('#ff8244',18,y-9,1,4);eye(13,y-3);eye(21,y-3)
    r(ink,16,y+1,5,2);r(gold,17,y+1,3);r(pink,12,y+1,2)
    if(s===3)star(6,14-f)
    return
  }
  if(id==='kotlin'){
    const orange='#ff8b4b',y=s===1?25:18+f
    if(s>=2){
      o('#cd433b',17,26,8,6);oval(ivory,18,26,4,4)
      o(orange,27+f,24,5,6);oval(ivory,29+f,20,3,2)
      o(orange,13,30,3,2);o(orange,21,30,3,2)
    }
    for(const d of [-1,1]){
      for(let j=0;j<9;j++){let x=17+d*(8-Math.floor(j/2));r(ink,x-Math.floor(j/2)-1,y-11+j,3+Math.floor(j/2)*2);if(j)r(orange,x-Math.floor(j/2),y-11+j,1+Math.floor(j/2)*2)}
    }
    o(orange,17,y,9,7);oval(ivory,13,y+3,4,2);oval(ivory,21,y+3,4,2);r(ivory,16,y+2,3,4)
    eye(12,y-3);eye(20,y-3);r(ink,16,y+2,3,2)
    if(s===3){r(ink,10,y+6,15,4);r('#9776fd',11,y+7,13,2);r('#704fbc',11,y+9,4,4);r(gold,11,y+12,4);star(25,6+f)}
    return
  }
  if(id==='dart'){
    o('#3576b3',18,30,9,2);r('#66edee',12,29,10)
    const y=[0,24,20,15+f*3][s],w=[0,7,11,13][s]
    for(let i=0;i<=2*w;i++){
      const h=Math.floor((2*w-i)*.36)
      const x=18-w+i,m=y-Math.round(i*.25)
      r(ink,x,m-h,1,h*2+1)
      if(i>0&&h>0){r('#86f1fb',x,m-h+1,1,h);if(h>=2)r('#3781ce',x,m+1,1,h-1);r(ivory,x,m)}
    }
    if(s===3){star(4,y+9);star(9,y+6,ivory);star(27,y+3)}
  }
}

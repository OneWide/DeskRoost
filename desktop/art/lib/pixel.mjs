// Integer geometry only. Every stroke lands on the native grid.
export function pen(ctx) {
  const rect=(c,x,y,w=1,h=1)=>{ctx.fillStyle=c;ctx.fillRect(Math.round(x),Math.round(y),w,h)};
  function line(c,x,y,u,v){
    const n=Math.max(1,Math.abs(u-x),Math.abs(v-y));
    for(let i=0;i<=n;i++)rect(c,x+((u-x)*i/n),y+((v-y)*i/n));
  }
  function path(c,...p){for(let i=2;i<p.length;i+=2)line(c,p[i-2],p[i-1],p[i],p[i+1])}
  function oval(c,x,y,w,h){
    for(let j=-h;j<=h;j++){const d=Math.floor(w*Math.sqrt(1-j*j/(h+.35)**2)+.28);rect(c,x-d,y+j,1+d*2,1)}
  }
  function poly(c,edge,...p){
    const yList=p.filter((_,i)=>i%2);
    for(let y=Math.min(...yList);y<=Math.max(...yList);y++){
      const xs=[];
      for(let i=0,j=p.length-2;i<p.length;j=i,i+=2){
        if((p[i+1]>y)!==(p[j+1]>y))xs.push(p[i]+(y-p[i+1])*(p[j]-p[i])/(p[j+1]-p[i+1]));
      }
      xs.sort((a,b)=>a-b);
      for(let i=0;i<xs.length;i+=2)rect(c,Math.round(xs[i]),y,Math.round(xs[i+1])-Math.round(xs[i])+1);
    }
    if(edge)path(edge,...p,p[0],p[1]);
  }
  function mirror(dir,fn){ctx.save();if(dir===-1){ctx.translate(1,0);ctx.scale(-1,1)}fn();ctx.restore()}
  function sparkle(x,y,color,size=2){rect(color,x-size,y,1+size*2,1);rect(color,x,y-size,1,1+size*2);rect('#fffde0',x,y)}
  return {rect,line,path,oval,poly,mirror,sparkle};
}

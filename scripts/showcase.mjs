// Optional. PartnerSceneTests renders all 96 application frames into one sheet.
// Use the same offline canvas package as the desktop artwork, no video service.
import {createRequire} from 'node:module';
import {writeFileSync} from 'node:fs';
const {createCanvas,loadImage,GifEncoder,GifDisposal}=createRequire(new URL('../desktop/art/bake.mjs',import.meta.url))('@napi-rs/canvas');
const sheet=await loadImage(new URL('../desktop/.checks/Showcase.png',import.meta.url));
const w=256,h=164,scale=3;
if(sheet.width!==8*w||sheet.height!==12*h)throw Error('Run desktop/build.ps1 -OfflineTests to render Showcase.png first.');
const g=createCanvas(w*scale,h*scale).getContext('2d');
g.imageSmoothingEnabled=false;
const enc=new GifEncoder(w*scale,h*scale,{repeat:0,quality:10});
for(let f=0;f<96;f++){
  g.clearRect(0,0,w*scale,h*scale);
  g.drawImage(sheet,f%8*w,Math.floor(f/8)*h,w,h,0,0,w*scale,h*scale);
  const pixels=g.getImageData(0,0,w*scale,h*scale);
  enc.addFrame(Buffer.from(pixels.data.buffer),pixels.width,pixels.height,{
    delay:f%2?130:120,disposal:GifDisposal.Background
  });
}
writeFileSync(new URL('../docs/images/deskroost.gif',import.meta.url),enc.finish());

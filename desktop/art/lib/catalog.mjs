// Desktop item IDs are persistent save keys. Append new entries without
// renaming existing ones. File type detection lives in hook/FileTypes.cs.
// Each row supplies the ID, display label, pixel mask and main color.
const sceneCatalogue = [
  ['python','Python','snake','449ee4'],
  ['rust','Rust','crab','ef653a'],
  ['java','Java','cup','dc6143'],
  ['docs','文档','book','479add'],
  ['chat','对话','bubble','53cfbe'],
  ['art','绘画','easel','ffac40'],
  ['react','React','atom','49defe'],
  ['bash','Bash','monitor','48d674'],
  ['nextjs','Next.js','portal','bbcbe4'],
  ['lua','Lua','moon','7683ff'],
  ['c','C','chip','91a1b9'],
  ['assembly','汇编','board','8fae54'],
  ['verilog','Verilog','wave','49eb9b'],
  ['vhdl','VHDL','chip','dfab43'],
  ['arduino','Arduino','board','12bcaa'],
  ['cpp','C++','gear','467fef'],
  ['csharp','C#','cube','ae63ee'],
  ['go','Go','mole','44cae6'],
  ['zig','Zig','bolt','ffb42f'],
  ['nim','Nim','crown','ffce42'],
  ['latex','TeX / LaTeX','scroll','f3cf84'],
  ['markdown','Markdown','page','60b6ee'],
  ['typst','Typst','stamp','32b5ac'],
  ['javascript','JavaScript','bug','ffd436'],
  ['typescript','TypeScript','page','3962ce'],
  ['html','HTML','window','f27040'],
  ['css','CSS','palette','5b8af7'],
  ['vue','Vue','plant','43c981'],
  ['svelte','Svelte','wind','ff652f'],
  ['php','PHP','elephant','9b91ea'],
  ['sql','SQL','db','50bedf'],
  ['r','R','bars','477ee1'],
  ['julia','Julia','orbs','9b57d8'],
  ['matlab','MATLAB','wave','f7833e'],
  ['ruby','Ruby','gem','ec3c50'],
  ['swift','Swift','bird','ff7752'],
  ['kotlin','Kotlin','gem','ac66fe'],
  ['dart','Dart / Flutter','plane','3abde9'],
  ['objc','Objective-C','phone','9da7b8'],
  ['scala','Scala','stack','de3f4c'],
  ['clojure','Clojure','orbs','75c758'],
  ['groovy','Groovy','star','54c3ec'],
  ['elixir','Elixir','flask','a664da'],
  ['erlang','Erlang','board','d74756'],
  ['haskell','Haskell','wave','c989df'],
  ['fsharp','F#','gem','49bbff'],
  ['ocaml','OCaml','hills','e99c39'],
  ['perl','Perl','pearl','c695ed'],
  ['pascal','Pascal','feather','74b8fa'],
  ['fortran','Fortran','card','e3aa80'],
  ['pdf','PDF','pdf','e84444'],
  ['lisp','Lisp','tree','60c086'],
  ['scheme','Scheme','plant','bbd85d'],
  ['prolog','Prolog','bulb','ffd655'],
  ['solidity','Solidity','cube','929eb4'],
  ['gdscript','GDScript','pad','599aed'],
  ['glsl','GLSL','gem','52d6ae'],
  ['haxe','Haxe','cube','f09a35'],
  ['notebook','科学笔记','book','42b5aa'],
  ['tcl','Tcl','feather','db5577'],
  ['fish','Fish Shell','fish','34cfc7'],
  ['zsh','Zsh','monitor','be80ef'],
  ['docker','Docker','crate','3282db'],
  ['yaml','YAML','page','ec6a65'],
  ['json','JSON','crate','e5bd6e'],
  ['slides','演示文稿','easel','e5643a'],
  ['sheets','电子表格','sheet','4ac277'],
  ['audio','音频','headphones','fc9dae'],
  ['midi','作曲','keys','ac91fd'],
  ['video','视频','clap','99aec6'],
  ['model','三维建模','cube','44dcca'],
  ['vector','矢量设计','palette','f9a942'],
  ['research','调研','lens','58c6e2'],
  ['translation','翻译','stack','ae8dee'],
  ['meeting','会议','mic','c48ded']
];
export const items = sceneCatalogue.map(([id,label])=>({id,label}));

// Hand-pixelled patterns: p main hue, s shaded hue, w ivory, k ink,
// g gold, t mint, r coral, b cobalt, d walnut. Dots are transparent.
const sceneGlyphMasks={
snake:'..ppppp/.ppppppp/.pkwppkw/.ggggggg/...pp..r/...pp/..pppppp/.ppggggpps/ppp....spps/sgggpppgggg/.sssssssss',
crab:'p.p......p.p/ppp.w..w.ppp/ppp.k..k.ppp/.pppppppppp/..pwwppwwp/pppppppppppp/..ssskksss/.p.pssssp.p/p..p....p..p',
cup:'....s..s/...w..w/....w..w/..wwwwwww/.wdddddddww/.pwwwwwwpp.w/.pwpppppp..p/.pwpppppppp/..psssss/wwwwwwwwwwww/.ssssssssss',
book:'..pppppppp/.ppppppppp/pspwwwwwwp/pspppppppp/pspggggppp/pspppppppp/pspppppppp/pspppppppp/psssssssss/pwwwwwwwrw/pppppppprp/........r',
bubble:'..wwwwwwww/.wppppppppw/wppppppppppw/wppppppppppw/wpkkpkkpkkpw/wppppppppppw/.wppppppppw/..wwwwwwww/..wpw/..ww',
easel:'.....dd/..dddddddd/.pwwwwwwwwp/.pwwwwwwgwp/.pwwtwwwgwp/.pwtttwwwwp/.ptsssptttp/.pssspppppp/dddddddddddd/...d....d/..dd....dd/.dd......dd',
monitor:'wwwwwwwwwwww/wkkkkkkkkkkw/wkppkkkkkkkw/wkkppkkkkkkw/wkkkppkkkkkw/wkkppkkkkkkw/wkppkkppppkw/wkkkkkkkkkkw/sssssssssssp/.....ss/..pppppppp',
atom:'..pp......pp/..p.pp..pp.p/..p...pp...p/...p.pppp.p/.pppp....pppp/p..pp.ww.pp..p/p..pp.ww.pp..p/.pppp....pppp/...p.pppp.p/..p...pp...p/..p.pp..pp.p/..pp......pp',
portal:'....ppppp/..ppkkkkkpp/.pkkkkkkkkkp/.pkkkkwwkkkp/pkkkkkkwwkkkp/pkkkkkkkwwkkp/pkkwwwwwwwkkp/pkkkkkkkwwkkp/pkkkkkkwwkkkp/.pkkkkwwkkkp/.pkkkkkkkkkp/..ppkkkkkpp/....ppppp',
pdf:'wwwwwwwp/wwwwwwwpp/wwwwwwwppp/wwwwwwwwww/wpppwwwwww/wpppwpwwww/wpppwppwww/wppppwwppw/wpwpwwwwww/wwwwwwwwww/pppppppppp/ssssssssss',
moon:'...wwppp/..wppp/.wppp.....g/.wpp.....ggg/wppp......g/wppp/wppp/.wppp.....p/.wpppp...pp/..wppppppp/...sssss',
chip:'..g.g.g.g.g/.ppppppppppp/gpkkkkkkkkkpg/.pkpsssssksp/gpkspwwwskspg/.pkspwwpsksp/gpksspppskspg/.pkkkkkkkkkp/gpppppppppppg/..g.g.g.g.g',
board:'ppggggggggpp/pwppppppptpp/wwpggggppppp/wwpkkkkppggp/pppkkkkppggp/pppggggppppp/sspppptppkrp/sspppppppppp/ppggggggggpp',
wave:'sssssssssssss/skkkkkkkkkkks/skkkpkkkkkkks/skkpkkpkkkpks/skkpkkpkkpkks/sppkkkpkkpkps/skkkkkkppkkks/skkkkkkpkkkks/ssssssssssssg/..d.......d',
gear:'....pppp/.pp.pppp.pp/.pppppppppp/..ppsssspp/pppsswwssppp/pppsw..wsppp/pppsw..wsppp/pppsswwssppp/..ppsssspp/.pppppppppp/.pp.pppp.pp/....pppp',
cube:'....wwppp/..wwppppppp/wwppppppppps/pppppppppsss/pppppppsssss/ppppppssssss/ppppppssssss/ppppppssssss/..ppppssss/....ppss',
mole:'.pp......pp/pwwppppppwwp/pppwwppwwppp/.ppwkppkwpp/.ppppkkpppp/.pppwwwwppp/.ppppwwpppp/.pppwwwwppp/pppwwwwwwppp/.pwwwwwwwwp/..pp....pp',
bolt:'......pppp/.....pwpp/....pwpp/...pwpp/..pwppppppp/.ppppppppp/.....pppp/....pppp/...pppp/...pp/..p',
crown:'.....w/p....p....p/pp..ppp..pp/pwpppgpppwp/.ppppppppp/.pprppprpp/.ppppppppp/.sssssssss/.ppppppppp',
scroll:'.gggggggggg/gwpppppppppg/.wpkkkkpppp/.wppkpppppp/.wpppkpprpp/.wppppkprpp/.wpppkpprpp/.wppkpppppp/.wpkkkkpppp/.wppppppppp/gwpppppppppg/.gggggggggg',
page:'wwwwwwpp/wwwwwwpsp/wwwwwwpppp/wwwwwwwwww/wppppppppw/wwwwwwwwww/wppppppwww/wwwwwwwwww/wppppppppw/wwwwwwwwww/pppppppppp',
stamp:'...pppp/...pwpp/...pppp/....ss/....ss/..pppppp/.pppppppp/pppppppppp/ssssssssss/rrrrrrrrrr',
bug:'..s....s/...ssss/..swkkws/.w.pssp.w/wwppggppww/wwppwwppww/..pppppp/...pppp/....gg',
window:'pppppppppppp/pwpgprpppppp/ssssssssssss/wwwwwwwwwwww/wpppwwpppppw/wpppwwsswwww/wpppwwpppppw/wwwwwwwwwwww/ssssssssssss',
palette:'...pppppp/..ppwwpppp/.pppwwppbbp/.pprrpppbbpp/ppprrpggpppp/pttpppggpppp/pttppppp...p/.ppp..ppp/.ppp..pppp/..ppppppp',
plant:'.......pppp/ppp...pwwpp/pwpp.ppppp/.pppppppp/..sspsss/....sp/....sp/..rrrrrrr/..ddddddd/...rrsrr/...rsrrr/...ddddd',
wind:'....ppp/....ppp...p/p...pps..pp/pp..pps.ppp/ppppppgpppp/.ssssgwssss/....pgppppp/...ppps..pp/..pppps...p/.pp.sps/....spp/....ddd',
elephant:'..pppp.pppp/.pppppppppps/.ppwppswppps/pppkppswppps/pppppppspps/pp.wppppppp/pp..ppppppp/pp..ppp.ppp/ps..sss.sss',
db:'..wwwwwww/.wwppppppp/pwpppppppps/sspppppppss/pwssssssssp/pwpppppppps/sspppppppss/pwssssssssp/pwpppppppps/.sppppppps/..sssssss',
bars:'.........pp/.........pw/.....pp..pp/.....pw..pp/.....pp..pp/.pp..pp..pp/.pw..pp..pp/.pp..pp..pp/ssssssssssss',
orbs:'.....tt/....twtt/....tttt/.....tt/..rr....pp/.rwrr..pwpp/.rrrr..pppp/..rr....pp',
gem:'..ppwwpppp/.pwwppppssp/ppwpppppsssp/ssppwwppssss/.ssppppssss/..ssppppss/...ssppss/....spps/.....ss',
bird:'p........pp/.ppp....pp/.pwpp..pp/..pppp.pp/...ppppppp/.pppppppkpg/pppsssppp/...ppps/..ppp/..pp',
plane:'..........pp/.......ppwp/....ppwwwp/.ppwwwwppp/ppwwwpppp/.ppppsspp/...pspppp/...p.gpp/...p..pp/.......p',
phone:'.pppppppp/pssswwsssp/pbbbbbbbbp/pbwwbbwwbp/pbttbbrrbp/pbbbbbbbbp/pbggbbwwbp/pbppbbttbp/pbbbbbbbbp/pssswwsssp/.pppppppp',
stack:'..ppppppppp/..pwwwwwwww/..sssssssss/ggggggggggg/wwwwwwwwwwg/ggggggggggg/.pppppppppp/.pwwwwwwwww/.ssssssssss',
star:'.....pp/....pwwp/....pwwp/pppppppppppp/.pppppppppp/..pppppppp/...pppppp/..pppppppp/..ppp..ppp/.pp......pp',
flask:'...wwwww/....w.w/....w.w/....w.w/...w...w/...wt..w/..w..t..w/.wpppppppw/wpppwpppppw/wpwppppsppw/.wsssssssw/..wwwwwww',
hills:'..pg...pg../.pppp.pppp/.pwppppwwpp/pppppppppppp/pppppspppppp/ppppsssspppp/ssssssssssss',
pearl:'....www/...wwwww/..wggwww/.pwwwwwwp/pppwwwwppp/pwppppppwp/.pwsppspp/..ssssss',
feather:'.......pppp/.....pppwwp/....pppwwpp/...pppwwpp/..pppwwpp/..ppwwpppp/.ppwwpp/.pwwp/..wp/.w/w',
card:'..ppppppppp/.pppppppppp/pkkpkpkkpkp/ppppppppppp/pkppkkppkkp/ppppppppppp/pkkppkpkpkp/sssssssssss',
tree:'....pppp/...pwpppp/..pppppppp/.pwppttpppp/pppptppppppp/ppppppwppppp/.ssssdsssss/....ddd/....ddd/....ddd/...ddddd',
bulb:'...wwppp/..wwppppp/.wpppppppp/.wpppppppp/.ppgwwggpp/..ppggppp/...pggpp/....gg/...ssssss/...wwwwww/....sss',
pad:'..ppp..ppp/.pppppppppp/.ppkppppprp/ppkkkpppgppp/pppkpppppppp/ppppsssspppp/pps......spp/pp........pp',
fish:'......p/....ppppp..p/..pppppgpppp/.ppwpppgpppp/pppkpppgpppp/.ppppppgpppp/..ssppps...p/.....pp',
crate:'pppppppppppp/pwwssssssssp/pswwssssswsp/psswwssswwsp/pssswwswwssp/psssswwwsssp/pssswwswwssp/psswwssswwsp/pswwssssswwp/pppppppppppp',
sheet:'ppppppppppp/pwwpwwpwwwp/ppppppppppp/pwwpwwpwwwp/ppppppppppp/pwwpwwpwwwp/ppppppppppp/pwwpwwpwwwp/ppppppppppp',
headphones:'...pppppp/..pssssssp/.ps......sp/ps........sp/ps........sp/pspp....ppsp/ppwp....pwpp/ppwp....pwpp/.ppp....ppp/..ss....ss',
keys:'pppppppppppp/pwkkwkwkkwkp/pwkkwkwkkwkp/pwkkwkwkkwkp/pwwwwwwwwwwp/pwkwwkwwkwwp/pwkwwkwwkwwp/ssssssssssss',
clap:'........ssww/....sswwssww/sswwssww/ssww/wwsswwsswwss/pppppppppppp/pssssssssssp/pswwwwwwwssp/pssssssssssp/pswwwwwssssp/pppppppppppp',
lens:'..sssss/.swwppps/swpppppps/sppppppps/sppppppps/spptttpps/.spppppss/..ssssssd/........dd/.........dd/..........dd',
mic:'....pppp/...pwpppp/...pssssp/...pwpppp/.s.pssssp.s/.s.pwpppp.s/.s..pppp..s/..s......s/...ssssss/.....ss/.....ss/...pppppp'
};
// Compile the grid and its one-pixel silhouette once per item. Render with
// integer fillRect only; canvases can scale up with smoothing disabled.
const sceneGlyphCache = new Map();
function buildSceneGlyph(key,hex) {
  const mask=sceneGlyphMasks[key].split('/');
  const left=Math.floor((16-Math.max(...mask.map(row=>row.length)))/2);
  const top=15-mask.length;
  const shade = scale => '#'+hex.match(/../g).map(v=>Math.round(parseInt(v,16)*scale).toString(16).padStart(2,'0')).join('');
  const ink='#242041';
  const colors={p:'#'+hex,s:shade(.59),w:'#fff4cd',g:'#ffca54',k:ink,t:'#52deb5',r:'#f75850',b:'#4059aa',d:'#894a39'};
  const pixels=new Map(), outline=new Set();
  mask.forEach((row,j)=>Array.from(row).forEach((token,i)=>{
    if(token==='.') return;
    const cell=(j+top)*16+i+left;
    pixels.set(cell,token);
    for(const n of [-16,-1,1,16])outline.add(cell+n);
  }));
  const batches=new Map();
  function add(c,cell){
    if(!batches.has(c))batches.set(c,[]);
    batches.get(c).push(cell);
  }
  for (const cell of outline)if(!pixels.has(cell))add(ink,cell);
  for (const [cell,token] of pixels) {
    add(token==='p'&&!pixels.has(cell+16)?shade(.78):colors[token],cell);
  }
  return {batches,left,top,key};
}
for(const [id,,key,hex] of sceneCatalogue)sceneGlyphCache.set(id,buildSceneGlyph(key,hex));

export function glyph(ctx,id,x,y,level=1,frame=0){
  const tile=sceneGlyphCache.get(id);
  if(!tile||level<=0)return;
  x=Math.round(x);y=Math.round(y);
  const previous=ctx.fillStyle;
  for(const [color,cells] of tile.batches){
    ctx.fillStyle=color;
    for (const n of cells)ctx.fillRect(x+(n&15),y+(n>>4),1,1);
  }
  if(tile.key==='monitor'){
    ctx.fillStyle=Math.floor(frame/5)%2?'#242041':'#fff8dd';
    ctx.fillRect(x+tile.left+6,y+tile.top+6,4,1);
  }
  if(level>=2){
    ctx.fillStyle='#fff9d1';
    ctx.fillRect(x+13,y+2,1,1);
    if(level>=3&&Math.floor(frame/4)%2===0){
      ctx.fillRect(x+12,y+2,3,1);
      ctx.fillRect(x+13,y+1,1,3);
    }
  }
  ctx.fillStyle=previous;
}

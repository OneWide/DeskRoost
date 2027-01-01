// Each row is also a stable identifier for the journal and the saved pin.
// Sheet layout: 24 animation frames across, three rows for each partner.
import {web} from './lib/partner-web.mjs';
import {tech} from './lib/partner-tech.mjs';
import {study} from './lib/partner-study.mjs';
import {more} from './lib/partner-more.mjs';

const list=[
  [web,'typescript','TypeScript','信使蓝鸟','折纸','展翅','捎来信笺'],
  [web,'javascript','JavaScript','萤火虫','微光','长出翅膀','点亮夜色'],
  [web,'html','HTML','玻璃温室','搭框架','种入绿叶','花园盛开'],
  [web,'css','CSS','彩蝶','彩色茧','破茧','彩蝶星迹'],
  [web,'vue','Vue','花盆精灵','嫩芽','绿叶','花开引蝶'],
  [study,'rust','Rust','扳手蟹','贝壳探头','横走小蟹','举起扳手'],
  [tech,'go','Go','工匠地鼠','探出脑袋','抱起工具','戴上护目镜'],
  [study,'java','Java','猫咪咖啡','咖啡豆','热咖啡','猫咪拉花'],
  [more,'python','Python','书签蛇','破壳','爬上书堆','叼来书签'],
  [tech,'c','C','芯片龟','芯片蛋','长出四脚','背壳通电'],
  [tech,'cpp','C++','齿轮机器人','齿轮','装上双脚','双臂运转'],
  [tech,'csharp','C#','紫晶猫','水晶簇','长出猫耳','晶体环绕'],
  [tech,'sql','SQL','生态缸','鱼卵','金鱼游动','双层生态'],
  [more,'php','PHP','喷水象','小象探头','扇动耳朵','扬鼻喷水'],
  [more,'ruby','Ruby','宝石精灵','红宝石','睁开眼睛','长出翅膀'],
  [more,'kotlin','Kotlin','围巾狐','探头','长出尾巴','戴上围巾'],
  [more,'swift','Swift','雨燕','暖色鸟蛋','幼鸟','振翅飞翔'],
  [more,'dart','Dart','纸飞机','折翼','展开','起飞'],
  [study,'latex','LaTeX','守卷雪鸮','羊皮卷','守护书卷','戴上方帽'],
  [study,'markdown','Markdown','飞书精灵','便笺','皮面小书','长出书翼'],
  [study,'idle','纯对话','桌灯','安静等候','灯火亮起','萤火相伴']
];
export const partners=list.map(([draw,id,label,name,...steps])=>({draw,id,label,name,steps}));
export const partnerIndex=list.map(row=>row.slice(1).join('\t')).join('\n')+'\n';

export function drawPartner(g,i){
  const p=partners[Math.floor(i/72)];
  p.draw(g,p.id,1+Math.floor(i/24)%3,i%24);
}

// The extra lip keeps the tallest partners below all three guests' hands.
export function ledge(g){
  const r=(c,x,y,w,h=1)=>{g.fillStyle=c;g.fillRect(x,y,w,h)};
  const ink='#271837';
  r(ink,3,2,34,14);
  r('#8a4240',4,3,32,11);
  for(let k=0;k<5;k++){
    const d=Math.floor(k/2);
    r('#b96548',4-d,2+k*2,32+d,2);
    r('#e78a56',5-d,2+k*2,31+d);
  }
  r(ink,0,12,37,5);
  r('#f59e63',1,13,35);
  r('#97433d',1,14,35,2);
  r('#ffdb83',4,14,3);r('#ffdb83',30,14,3);
  r('#683139',5,17,27);
  r(ink,1,8,32,5);
  r('#307d83',2,9,30,3);
  r('#f9dbc0',5,9,27,2);
  r('#599ea5',4,9,1,3);
}

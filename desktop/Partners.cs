using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

// The baked index and atlas are produced together. Positions never enter the save.
internal static class Partners {
    internal static readonly string[] Ids;
    static readonly Dictionary<string,int> rows = new Dictionary<string,int>(StringComparer.Ordinal);
    static readonly List<string[]> details = new List<string[]>();
    static Partners(){
        var ids = new List<string>();
        using(var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("Partners.txt"))
        using(var r = new StreamReader(input)){
            string line;
            while((line=r.ReadLine())!=null){
                var parts=line.Split('\t');
                if(parts.Length!=6)throw new InvalidDataException("Invalid partner index");
                rows.Add(parts[0],ids.Count);
                ids.Add(parts[0]);
                details.Add(parts);
            }
        }
        Ids=ids.ToArray();
    }
    internal static bool Is(string id){return id!=null&&rows.ContainsKey(id);}
    internal static int Row(string id){return rows[id];}
    static readonly string[] categories={"","专属动作","随身配饰","房间陈设","稀有异色","周年纪念"};
    // The names refer to the matching drawings in art/lib/awards.mjs.
    static readonly Dictionary<string,string[]> rewards=new Dictionary<string,string[]>{
        {"typescript",new[]{"空投信件","邮差帽","邮筒","桃花粉"}},
        {"javascript",new[]{"点亮灯环","星星发箍","萤火瓶","薄荷青"}},
        {"html",new[]{"花瓣飘落","迎风小旗","花架","樱花粉"}},
        {"css",new[]{"彩带飞舞","珍珠冠","蝴蝶标本","极光蓝"}},
        {"vue",new[]{"飘出花种","缎带花盆","洒水壶","秋枫红"}},
        {"rust",new[]{"敲出火花","机械钳","工作台","深海蓝"}},
        {"go",new[]{"拧紧螺母","工匠头盔","工具箱","杏仁橙"}},
        {"java",new[]{"方糖落杯","金边杯套","虹吸壶","抹茶绿"}},
        {"python",new[]{"抛接苹果","红围巾","小书堆","黄金鳞"}},
        {"c",new[]{"传送电流","太阳能板","电池座","薰衣紫"}},
        {"cpp",new[]{"喷气起跳","雷达天线","齿轮箱","赤铜红"}},
        {"csharp",new[]{"月光绕行","铃铛项圈","水晶洞","冰川蓝"}},
        {"sql",new[]{"吐泡泡","珊瑚摆件","小水泵","晚霞紫"}},
        {"php",new[]{"吹出水球","小礼帽","喷泉","樱桃粉"}},
        {"ruby",new[]{"折射彩虹","宝石王冠","首饰盒","翡翠绿"}},
        {"kotlin",new[]{"追逐枫叶","织花耳罩","壁炉","雪原白"}},
        {"swift",new[]{"掠过云朵","飞行围巾","鸟屋","晴空蓝"}},
        {"dart",new[]{"俯冲翻飞","彩条尾翼","停机坪","日落橙"}},
        {"latex",new[]{"推导公式","圆框眼镜","墨水瓶","星空蓝"}},
        {"markdown",new[]{"翻飞书页","烫金书扣","羽毛笔","紫罗兰"}},
        {"idle",new[]{"放飞流萤","流苏灯罩","小灯塔","月光蓝"}}
    };
    internal static string Award(int rank){
        return rank>0 && rank<categories.Length?categories[rank]:"";
    }
    internal static string Reward(string id,int rank){
        string[] names;
        if(!Is(id)||rank<1||rank>5)return "";
        if(rank==5)return "周年金杯";
        return rewards.TryGetValue(id,out names)?names[rank-1]:Award(rank);
    }
    internal static string Label(string id){return Is(id)?details[rows[id]][1]:id;}
    internal static string Name(string id){return Is(id)?details[rows[id]][2]:id;}
    internal static string Step(string id,int stage){
        return Is(id)?details[rows[id]][2+Math.Max(1,Math.Min(3,stage))]:"";
    }
    internal static int Tile(string id,int stage,int tick){
        return (3*rows[id]+Math.Min(3,Math.Max(1,stage))-1)*24+tick%24;
    }
}

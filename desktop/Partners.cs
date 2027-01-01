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
    static readonly string[] englishCategories={"","Trick","Accessory","Decor","Rare color","Trophy"};
    // Keep the English labels keyed by ID, independent of the baked atlas order.
    // Each row gives the companion's name followed by its three growth stages.
    static readonly Dictionary<string,string[]> englishForms=new Dictionary<string,string[]>{
        {"typescript",new[]{"Bluebird","Folded paper","Wings spread","Letter carrier"}},
        {"javascript",new[]{"Firefly","Faint glow","New wings","Night light"}},
        {"html",new[]{"Greenhouse","Glass frame","First leaves","Full bloom"}},
        {"css",new[]{"Butterfly","Colorful cocoon","First flight","Star trail"}},
        {"vue",new[]{"Plant Sprite","Tiny sprout","Green leaves","Butterfly garden"}},
        {"rust",new[]{"Wrench Crab","Peeking out","Sideways shuffle","Wrench held high"}},
        {"go",new[]{"Gopher","Peeking out","Tools in hand","Goggles on"}},
        {"java",new[]{"Coffee Cat","Coffee bean","Hot coffee","Cat latte art"}},
        {"python",new[]{"Bookmark Snake","Hatchling","Book climber","Bookmark courier"}},
        {"c",new[]{"Chip Turtle","Chip egg","Tiny feet","Powered shell"}},
        {"cpp",new[]{"Gear Robot","Gear","First steps","Moving arms"}},
        {"csharp",new[]{"Amethyst Cat","Crystal cluster","Cat ears","Orbiting gems"}},
        {"sql",new[]{"Aquarium","Fish eggs","Swimming goldfish","Two-tier tank"}},
        {"php",new[]{"Elephant","Peeking out","Flapping ears","Water spray"}},
        {"ruby",new[]{"Gem Sprite","Red gem","Eyes open","New wings"}},
        {"kotlin",new[]{"Scarf Fox","Peeking out","Fluffy tail","Scarf on"}},
        {"swift",new[]{"Little Swift","Warm egg","Chick","First flight"}},
        {"dart",new[]{"Paper Plane","Folded wings","Wings open","Takeoff"}},
        {"latex",new[]{"Snowy Owl","Parchment scroll","Scroll keeper","Graduation cap"}},
        {"markdown",new[]{"Winged Book","Note","Leather binding","Paper wings"}},
        {"idle",new[]{"Desk Lamp","Quiet desk","Lights on","Firefly glow"}}
    };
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
    static readonly Dictionary<string,string[]> englishRewards=new Dictionary<string,string[]>{
        {"typescript",new[]{"Mail drop","Postal cap","Mailbox","Peach pink"}},
        {"javascript",new[]{"Light ring","Star band","Firefly jar","Mint green"}},
        {"html",new[]{"Petal fall","Pennant","Plant stand","Blush pink"}},
        {"css",new[]{"Streamers","Pearl tiara","Wing frame","Aurora blue"}},
        {"vue",new[]{"Seed toss","Ribbon pot","Water jug","Maple red"}},
        {"rust",new[]{"Sparks","Steel claw","Workbench","Deep blue"}},
        {"go",new[]{"Tighten nut","Hard hat","Toolbox","Apricot"}},
        {"java",new[]{"Sugar drop","Cup sleeve","Siphon pot","Matcha"}},
        {"python",new[]{"Apple toss","Red scarf","Book stack","Gold scales"}},
        {"c",new[]{"Charge","Solar panel","Power pack","Lavender"}},
        {"cpp",new[]{"Jet jump","Antenna","Gearbox","Copper"}},
        {"csharp",new[]{"Moon orbit","Bell collar","Geode","Ice blue"}},
        {"sql",new[]{"Bubbles","Coral","Air pump","Mauve"}},
        {"php",new[]{"Water ball","Top hat","Fountain","Cherry pink"}},
        {"ruby",new[]{"Rainbow","Gem crown","Jewel box","Emerald"}},
        {"kotlin",new[]{"Leaf chase","Earmuffs","Fireplace","Snow white"}},
        {"swift",new[]{"Cloud glide","Pilot scarf","Birdhouse","Sky blue"}},
        {"dart",new[]{"Loop","Tail stripes","Runway","Sunset"}},
        {"latex",new[]{"Equations","Glasses","Inkwell","Midnight"}},
        {"markdown",new[]{"Page flip","Gold clasp","Quill","Violet"}},
        {"idle",new[]{"Fireflies","Fringe","Lighthouse","Moonlight"}}
    };
    internal static string Award(int rank){
        return rank>0 && rank<categories.Length?Ui.T(categories[rank],englishCategories[rank]):"";
    }
    internal static string Reward(string id,int rank){
        string[] names;
        if(!Is(id)||rank<1||rank>5)return "";
        if(rank==5)return Ui.T("周年金杯","Gold cup");
        return (Ui.En?englishRewards:rewards).TryGetValue(id,out names)?names[rank-1]:Award(rank);
    }
    internal static string Label(string id){
        if(Ui.En&&id=="idle")return "Chat";
        return Is(id)?details[rows[id]][1]:id;
    }
    static string Form(string id,int stage){
        string[] names;
        if(Ui.En&&englishForms.TryGetValue(id,out names))return names[stage];
        return details[rows[id]][2+stage];
    }
    internal static string Name(string id){return Is(id)?Form(id,0):id;}
    internal static string Step(string id,int stage){
        return Is(id)?Form(id,Math.Max(1,Math.Min(3,stage))):"";
    }
    internal static int Tile(string id,int stage,int tick){
        return (3*rows[id]+Math.Min(3,Math.Max(1,stage))-1)*24+tick%24;
    }
}

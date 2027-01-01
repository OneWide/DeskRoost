using System;
using System.Globalization;
using System.IO;
using System.Linq;

static class LanguageTests {
    static void Check(bool ok,string why){ if(!ok)throw new Exception(why); }
    static void English(string label){
        Check(!String.IsNullOrWhiteSpace(label)&&label.All(c=>c<'\u4e00'||c>'\u9fff'),"Missing English label: "+label);
    }
    static void CheckLanguage(string dir){
        var zh=new CultureInfo("zh-CN");
        var en=new CultureInfo("en-US");
        Check(!Ui.IsEnglish(null,zh)&&!Ui.IsEnglish(Ui.Auto,new CultureInfo("zh-TW")),"Chinese system defaults");
        Check(Ui.IsEnglish(Ui.Auto,en)&&Ui.IsEnglish(null,new CultureInfo("fr-FR")),"English system fallback");
        Check(Ui.IsEnglish(Ui.English,zh)&&!Ui.IsEnglish(Ui.Chinese,en),"manual override");
        var path=Path.Combine(dir,"settings.json");
        foreach(string field in new[]{"",",\"Language\":\"obsolete\""}){
            File.WriteAllText(path,"{\"Zoom\":3,\"Collect\":true,\"Seats\":2"+field+"}");
            var saved=Preferences.Load(dir);
            Check(saved.Language==Ui.Auto&&saved.Zoom==3&&saved.Collect&&saved.Seats==2,"legacy settings");
            saved.Language=Ui.English;
            Check(saved.Save(dir)&&Preferences.Load(dir).Language==Ui.English,"saved override");
        }
        Ui.Use(Ui.Chinese);
        using(var scene=new Scene()){
            var original=scene.Names.ToArray();
            var names=Partners.Ids.Select(Partners.Name).ToArray();
            Check(scene.Names["docs"]=="文档"&&Partners.Label("idle")=="纯对话","Chinese item names");
            Ui.Use(Ui.English);
            scene.RefreshLanguage();
            Check(original.Select(p=>p.Key).SequenceEqual(scene.Names.Keys),"item IDs and order");
            foreach(string text in scene.Names.Values)English(text);
            foreach(string id in Partners.Ids){
                English(Partners.Label(id));English(Partners.Name(id));
                for(int i=1;i<=3;i++)English(Partners.Step(id,i));
                for(int i=1;i<=5;i++){English(Partners.Award(i));English(Partners.Reward(id,i));}
            }
            Check(Ui.Count(0,"day")=="0 days"&&Ui.Count(1,"turn")=="1 turn","English plurals");
            Ui.Use(Ui.Chinese);scene.RefreshLanguage();
            Check(scene.Names.SequenceEqual(original)&&Partners.Ids.Select(Partners.Name).SequenceEqual(names),"round trip");
        }
    }
    static int Main(){
        string dir=Path.Combine(Path.GetTempPath(),"DeskRoost-language-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try{
            CheckLanguage(dir);
            Console.WriteLine("Language: system defaults, settings migration, overrides and full bilingual catalog passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{
            File.Delete(Path.Combine(dir,"settings.json"));
            File.Delete(Path.Combine(dir,"settings.json.tmp"));
            Directory.Delete(dir);
        }
    }
}

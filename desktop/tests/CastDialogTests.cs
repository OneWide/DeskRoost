using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

internal static class CastDialogTests {
    static void Check(bool ok,string claim){if(!ok)throw new Exception(claim);}
    static T Part<T>(CastDialog w,string name) where T:Control {
        return (T)w.Controls.Find(name,true).Single();
    }
    static void Click(CastDialog w,string name){
        Part<Button>(w,name).PerformClick();
        Application.DoEvents();
    }
    static void Seats(CastDialog w,params string[] expected){
        var actual=(string[])typeof(CastDialog).GetField("actors",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w);
        Check(actual.SequenceEqual(expected),"incorrect preview lineup");
    }
    static void CheckEditor(Scene scene,CastChoice[] original){
        using(var w=new CastDialog(scene,original,2)){
            w.Show();Application.DoEvents();
            Check(w.Text==(Ui.En?"DeskRoost Characters and Seats":"DeskRoost 角色与座位"),"cast window name");
            var skins=Part<ComboBox>(w,"skin_codex").Items.Cast<string>().ToArray();
            Check(skins.Length==3&&!skins.Any(s=>s.Contains("\u00b7")),"three plain character names");
            Check(w.Choices.Select(c=>c.Skin).SequenceEqual(new[]{"codex","dsh","gemini"}) &&
                w.Choices.Select(c=>Part<ComboBox>(w,"skin_"+c.Id).SelectedIndex).SequenceEqual(new[]{0,1,2}),
                "each built-in source selects its default skin");
            Seats(w,"codex","dsh");
            Click(w,"limit1");
            Seats(w,"dsh"); // busy dsh before an idle source with more turns
            Click(w,"pin_antigravity");
            Seats(w,"gemini");
            Click(w,"pin_codex");
            Check(w.Choices[0].Mode=="auto","do not exceed one pinned seat");
            Click(w,"limit3");Click(w,"pin_codex");
            Seats(w,"dsh","codex","gemini");
            Click(w,"limit1");
            Check(w.Limit==3,"cannot shrink below two pins");
            Click(w,"auto_codex");
            using(var bitmap=new Bitmap(w.Width,w.Height)){
                w.DrawToBitmap(bitmap,new Rectangle(Point.Empty,w.Size));
                bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Ui.En?"Cast.en.png":"Cast.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            Part<ComboBox>(w,"skin_codex").SelectedIndex=1;
            Seats(w,"dsh","dsh","gemini");
            Part<ComboBox>(w,"skin_codex").SelectedIndex=2;
            Seats(w,"dsh","gemini","gemini");
            Click(w,"hide_codex");Click(w,"auto_antigravity");
            Seats(w,"dsh");
            Click(w,"hide_dsh");
            Seats(w);
            Check(!Part<CheckBox>(w,"demo").Enabled,"empty preview has no work demo");
            Click(w,"cancel");
            Check(w.DialogResult==DialogResult.Cancel,"cancel");
            Check(!original[2].Connected&&original.All(c=>c.Mode=="auto")&&original[0].Skin=="codex",
                "editing cannot mutate the live snapshot");
        }
        using(var w=new CastDialog(scene,original,3)){
            w.Show();Application.DoEvents();Seats(w,"codex","dsh");
            Click(w,"pin_antigravity");Click(w,"save");
            Check(w.DialogResult==DialogResult.OK && w.Choices[2].Mode=="pin","save");
            Check(!w.Choices[2].Connected && w.Choices[2].Count==0 && w.Choices[0].Last==43,"settings keep real stats");
            Check(original[2].Mode=="auto","save hands copied settings to the owner");
        }
    }
    [STAThread]
    static int Main(){
        try{
            Ui.Use(Ui.Chinese);Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var choices=new[]{
                new CastChoice{Id="codex",Name="Codex",Mode="auto",Skin="codex",Connected=true,Count=24,Last=43},
                new CastChoice{Id="dsh",Name="dsh",Mode="auto",Skin="dsh",Connected=true,Count=8,Active=true},
                new CastChoice{Id="antigravity",Name="Antigravity",Mode="auto",Skin="gemini"}
            };
            using(var scene=new Scene()){
                scene.Frame.SetPixel(128,80,Color.Magenta);
                CheckEditor(scene,choices);
                Ui.Use(Ui.English);scene.RefreshLanguage();
                CheckEditor(scene,choices);
                var extra=Enumerable.Range(0,8).Select(i=>new CastChoice{
                    Id="guest"+i,Name="Guest "+i,Mode="auto",Skin="gemini",Connected=true
                });
                using(var w=new CastDialog(scene,choices.Concat(extra).ToArray(),3)){
                    w.Show();Application.DoEvents();
                    var scroll=Part<Panel>(w,"sources");
                    Check(scroll.VerticalScroll.Visible&&!scroll.HorizontalScroll.Visible,"source list scrolls vertically");
                    scroll.AutoScrollPosition=new Point(0,scroll.VerticalScroll.Maximum);
                    Click(w,"pin_guest7");Seats(w,"dsh","codex","gemini");
                    Click(w,"cancel");
                }
                Check(scene.Frame.GetPixel(128,80).ToArgb()==Color.Magenta.ToArgb(),"preview modified the live surface");
            }
            Console.WriteLine("Cast dialog: isolated preview, skin choice, pin cap, auto ordering, hide, scroll, cancel and save passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}

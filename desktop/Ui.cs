using System;
using System.Globalization;

// Only display text depends on the locale. Event IDs, commands, and growth
// data keep the same values in every language.
internal static class Ui {
    internal const string Auto="auto", English="en", Chinese="zh-CN";
    internal static bool En=IsEnglish(Auto,CultureInfo.CurrentUICulture);

    internal static string Normalize(string value){
        return value==English||value==Chinese?value:Auto;
    }
    internal static bool IsEnglish(string value,CultureInfo system){
        return value==English || (value!=Chinese && system.TwoLetterISOLanguageName!="zh");
    }
    internal static void Use(string value){
        En=IsEnglish(value,CultureInfo.CurrentUICulture);
    }
    internal static string T(string zh,string en){
        return En?en:zh;
    }
    internal static string T(string zh,string en,params object[] args){
        return String.Format(CultureInfo.InvariantCulture,T(zh,en),args);
    }
    internal static string Count(int count,string noun){
        return count.ToString(CultureInfo.InvariantCulture)+" "+noun+(count==1?"":"s");
    }
}

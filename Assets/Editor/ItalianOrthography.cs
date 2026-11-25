using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ItalianOrthography
    {
        [Serializable] public sealed class Rule { public string from,to; }
        [Serializable] private sealed class Rules { public Rule[] words,phrases; }
        private static readonly RegexOptions Options=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
        private static Rules rules;
        private static string Case(string previous,string corrected)=>previous.All(c=>!char.IsLetter(c)||char.IsUpper(c))?corrected.ToUpperInvariant():char.IsUpper(previous[0])?char.ToUpperInvariant(corrected[0])+corrected.Substring(1):corrected;
        public static string Correct(string value)
        {
            if(string.IsNullOrEmpty(value))return value;
            rules??=JsonUtility.FromJson<Rules>(File.ReadAllText("Tools/Localization/ItalianOrthography.json"));
            foreach(var r in rules.phrases)value=Regex.Replace(value,@"(?<![\p{L}\p{N}_])"+Regex.Escape(r.from),m=>Case(m.Value,r.to),Options);
            foreach(var r in rules.words)value=Regex.Replace(value,@"(?<![\p{L}\p{N}_])"+Regex.Escape(r.from)+@"'?(?![\p{L}\p{N}_])",m=>Case(m.Value,r.to),Options);
            foreach(var r in new[]{new Rule{from="e'",to="\u00e8"},new Rule{from="si'",to="s\u00ec"},new Rule{from="li'",to="l\u00ec"},new Rule{from="la'",to="l\u00e0"}})
                value=Regex.Replace(value,@"(?<![\p{L}\p{N}_])"+Regex.Escape(r.from)+@"(?![\p{L}\p{N}_])",m=>Case(m.Value,r.to),Options);
            return value;
        }
    }
}

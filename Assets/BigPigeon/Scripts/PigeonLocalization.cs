using System;
using System.Collections.Generic;
using System.Globalization;
namespace BigPigeon
{
    public static partial class L
    {
        // The JSON resource is the single source for all three languages.
        static readonly Dictionary<string,string[]> catalog=new Dictionary<string,string[]>();
        public static string T(string key)
        {
            string[] values;
            return catalog.TryGetValue(key,out values)?values[UnityEngine.Mathf.Clamp(PigeonOptions.Current.language,0,2)]:"["+key+"]";
        }
        public static string F(string key,params object[] args){return string.Format(CultureInfo.InvariantCulture,T(key),args);}
        public static IEnumerable<KeyValuePair<string,string[]>> Entries {get{return catalog;}}
        public static bool Contains(string key){return catalog.ContainsKey(key);}
        public static string Sector(int i){return T("sector"+UnityEngine.Mathf.Clamp(i,0,2));}
    }
    [Serializable] public class AgencyLog
    {
        public string time,key;public string[] args;
        public string Render()
        {
            object[] values=new object[args.Length];for(int i=0;i<args.Length;i++)values[i]=args[i];
            if((key=="log.sector")&&values.Length>1){int sector;if(int.TryParse(args[1],out sector))values[1]=L.Sector(sector);}
            if(key=="s.log.active"&&args.Length>1){values[0]=L.T("s.name."+args[0]);values[1]=L.Sector(int.Parse(args[1]));}
            if(key=="s.log.cache"&&args.Length>0)values[0]=L.Sector(int.Parse(args[0]));
            if(key=="s.log.discovered"&&args.Length>0)values[0]=L.T("s.name."+args[0]);
            if(key=="b.log.choice"&&args.Length>0)values[0]=L.T("b.approach."+args[0]);
            if(key=="ct.log.build"&&args.Length>0)values[0]=L.T("ct.name."+args[0]);
            if((key=="ct.log.gear"||key=="ct.log.shot")&&args.Length>1)values[1]=L.T("ct.gear."+args[1]);
            return time+"  "+L.F(key,values);
        }
    }
}







using System;
using System.Collections.Generic;
using UnityEngine;
namespace BigPigeon
{
    public enum InterfaceAction { Recall,Choice0,Choice1,Choice2 }
    public sealed class ActionReadiness
    {
        public bool allowed;public string key;public object[] args;
        public string Message {get{return string.IsNullOrEmpty(key)?"":L.F(key,args??new object[0]);}}
        public static ActionReadiness Yes(){return new ActionReadiness{allowed=true};}
        public static ActionReadiness No(string key,params object[] args){return new ActionReadiness{key=key,args=args};}
    }
    public sealed class InterfaceRequirement
    {
        public bool met;public string text;
        public InterfaceRequirement(bool ok,string key,params object[] args){met=ok;text=L.F(key,args);}
    }
    public sealed partial class CampaignDirector
    {
        public ActionReadiness Check(InterfaceAction action)
        {
            if(!g.running)return ActionReadiness.No("ui.startFirst");
            if(g.InputBlocked)return ActionReadiness.No("ui.resumeFirst");
            if(action==InterfaceAction.Recall)
            {
                var b=g.birds[g.selected];
                if(b.caught>0)return ActionReadiness.No(b.caught>900?"ui.agentHeld":"ui.agentCaptured",b.caught);
                return b.recall>0?ActionReadiness.No("ui.alreadyReturning",b.recall):ActionReadiness.Yes();
            }
            return Current!=null&&Current.kind==TaskKind.Choice?ActionReadiness.Yes():ActionReadiness.No("ui.notChoice");
        }
        public List<InterfaceRequirement> Requirements()
        {
            var list=new List<InterfaceRequirement>();if(Current==null)return list;
            var s=Current;
            list.Add(new InterfaceRequirement(Value(index)>=s.count,"b.progress",Mathf.Min(s.count,Value(index)),s.count));
            if(g.comic!=null&&g.comic.Enabled&&g.comic.Handles(s.kind))
            {
                list.Add(new InterfaceRequirement(g.birds.Exists(b=>b.sector==g.comic.Sector),"j.require.zone",L.T("ct.zone."+g.comic.Sector)));
                list.Add(new InterfaceRequirement(true,"j.require.behavior"));
            }
            if(s.kind==TaskKind.Combo)
            {
                list.Add(new InterfaceRequirement(g.synergies.active[s.sector,s.target],"b.workingTogether",L.Sector(s.sector)));
                list.Add(new InterfaceRequirement(true,"b.physicalRange",g.city.CooperationRange));
            }
            if(s.kind==TaskKind.Photo||s.kind==TaskKind.Identify||s.kind==TaskKind.Angles||s.kind==TaskKind.Follow)
                list.Add(new InterfaceRequirement(false,"b.manualEvidence"));
            if(s.kind==TaskKind.Rescue)list.Add(new InterfaceRequirement(true,"b.rescueWays"));
            if(s.kind==TaskKind.Spread)list.Add(new InterfaceRequirement(true,"b.spreadHelp",s.target));
            if(s.kind==TaskKind.Calm)list.Add(new InterfaceRequirement(g.threat<=.4f,"b.calmNow",Mathf.RoundToInt(g.threat*100)));
            return list;
        }
    }
}




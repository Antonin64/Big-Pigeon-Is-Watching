using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public enum InterfaceAction { Relay,Recharge,Decoy,Jam,Recall,Execute,Choice0,Choice1,Choice2,BuyKit,BuyCharge,BuyBattery,BuyFood }
    public sealed class ActionReadiness
    {
        public bool allowed; public string key;public object[] args;
        public string Message {get{return string.IsNullOrEmpty(key)?"":L.F(key,args??new object[0]);}}
        public static ActionReadiness Yes(){return new ActionReadiness{allowed=true};}
        public static ActionReadiness No(string k,params object[] a){return new ActionReadiness{allowed=false,key=k,args=a};}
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
            var b=g.birds[g.selected];var s=Current;
            int a=(int)action;
            if(a>=(int)InterfaceAction.BuyKit)
            {
                int item=a-(int)InterfaceAction.BuyKit;int[] price={20,12,15,18};
                int stock=item==0?g.story.kits:item==1?g.story.charges:item==2?g.story.batteries:g.stock;
                int cap=item==0?6:item==1?8:item==2?6:60;
                if(stock+(item==3?6:1)>cap)return ActionReadiness.No("ui.stockFull",stock,cap);
                return g.funds<price[item]?ActionReadiness.No("ui.needCredits",g.funds,price[item]):ActionReadiness.Yes();
            }
            if(!g.running)return ActionReadiness.No("ui.startFirst");
            if(g.InputBlocked)return ActionReadiness.No("ui.resumeFirst");
            if(action==InterfaceAction.Execute)
            {
                if(s==null)return ActionReadiness.No("ui.completed");
                if(s.kind==TaskKind.Relay)return b.sector==s.sector?Check(InterfaceAction.Relay):ActionReadiness.No("ui.needSector",L.Sector(s.sector));
                if(s.kind==TaskKind.Recharge)return Check(InterfaceAction.Recharge);
                if(s.kind==TaskKind.Jam)return Check(InterfaceAction.Jam);
                if(s.kind==TaskKind.Synchronize)return hold>=6?ActionReadiness.Yes():ActionReadiness.No("ui.needCoverage",Enumerable.Range(0,3).Count(i=>g.birds.Any(v=>Scout(v,i))),s.count,Mathf.Min(6,hold));
                if(s.kind==TaskKind.Transmit)
                {
                    if(RelayCount<1)return ActionReadiness.No("ui.needRelay");
                    if(g.story.intel<s.count)return ActionReadiness.No("ui.needIntel",g.story.intel,s.count);
                    if(s.window&&safeWindow<=0)return ActionReadiness.No("ui.needWindow");
                    return ActionReadiness.Yes();
                }
                if(s.kind==TaskKind.Sabotage)
                {
                    if(b.caught>0)return ActionReadiness.No("ui.agentUnavailable");
                    if(b.spy<.55f)return ActionReadiness.No("ui.needSpy",Mathf.RoundToInt(b.spy*100),55);
                    if(b.risk<.7f)return ActionReadiness.No("ui.needRisk",Mathf.RoundToInt(b.risk*100),70);
                    if(b.sector!=s.sector)return ActionReadiness.No("ui.needSector",L.Sector(s.sector));
                    if(Vector3.Distance(b.body.position,Focus)>8)return ActionReadiness.No("ui.tooFar",Vector3.Distance(b.body.position,Focus),8);
                    if(!g.birds.Any(other=>other!=b&&Scout(other,s.sector,true)))return ActionReadiness.No("ui.needGuard");
                    if(g.story.charges<1)return ActionReadiness.No("ui.needCharges",g.story.charges,1);
                    return ActionReadiness.Yes();
                }
                return ActionReadiness.No("ui.automatic");
            }
            if(a>=(int)InterfaceAction.Choice0&&a<=(int)InterfaceAction.Choice2)
            {
                if(s==null||s.kind!=TaskKind.Choice)return ActionReadiness.No("ui.notChoice");
                int option=a-(int)InterfaceAction.Choice0;int credits=0,food=0,intel=0,charges=0,trust=0;
                if(g.day==4){if(option==0)intel=2;if(option==1)food=6;}
                if(g.day==8){if(option==0)food=8;if(option==1)credits=30;}
                if(g.day==13){if(option==0)food=10;if(option==1)credits=24;if(option==2)intel=2;}
                if(g.day==14){if(option==0)credits=90;if(option==1)food=20;if(option==2)intel=5;}
                if(g.day==17){if(option==0)intel=3;if(option==1){trust=1;food=6;}if(option==2)credits=45;}
                if(g.day==20){if(option==0)intel=4;if(option==1){trust=1;food=8;}if(option==2)charges=2;}
                if(trust>0&&g.story.duckTrust<trust)return ActionReadiness.No("ui.needTrust",g.story.duckTrust,trust);
                if(credits>0&&g.funds<credits)return ActionReadiness.No("ui.needCredits",g.funds,credits);
                if(g.stock<food)return ActionReadiness.No("ui.needFood",g.stock,food);
                if(g.story.intel<intel)return ActionReadiness.No("ui.needIntel",g.story.intel,intel);
                if(g.story.charges<charges)return ActionReadiness.No("ui.needCharges",g.story.charges,charges);
                return ActionReadiness.Yes();
            }
            if(action==InterfaceAction.Decoy)
            {
                if(safeWindow>0)return ActionReadiness.No("ui.decoyActive",safeWindow);
                if(g.stock<6)return ActionReadiness.No("ui.needFood",g.stock,6);
                return ActionReadiness.Yes();
            }
            if(action==InterfaceAction.Jam)
            {
                if(g.interventionCooldown>0)return ActionReadiness.No("ui.cooldown",g.interventionCooldown);
                if(g.threat<.25f)return ActionReadiness.No("ui.needThreat",Mathf.RoundToInt(g.threat*100),25);
                if(g.story.charges<1)return ActionReadiness.No("ui.needCharges",g.story.charges,1);
                if(g.funds<5)return ActionReadiness.No("ui.needCredits",g.funds,5);
                return ActionReadiness.Yes();
            }
            if(b.caught>0)return ActionReadiness.No(b.caught>900?"ui.agentHeld":"ui.agentCaptured",b.caught);
            if(action==InterfaceAction.Recall)return b.recall>0?ActionReadiness.No("ui.alreadyReturning",b.recall):ActionReadiness.Yes();
            if(action==InterfaceAction.Recharge)
            {
                if(g.story.batteries<1)return ActionReadiness.No("ui.needBattery");
                if(b.energy>.95f)return ActionReadiness.No("ui.energyHigh",b.energy*100);
                return ActionReadiness.Yes();
            }
            if(action==InterfaceAction.Relay)
            {
                if((g.story.relayMask&(1<<b.sector))!=0)return ActionReadiness.No("ui.relayConnected",L.Sector(b.sector));
                if(g.story.kits<1)return ActionReadiness.No("ui.needKit");
                if(b.energy<.2f)return ActionReadiness.No("ui.lowEnergy",Mathf.RoundToInt(b.energy*100),20);
                float distance=Vector3.Distance(b.body.position,g.SectorPoint(b.sector));
                if(distance>8)return ActionReadiness.No("ui.tooFar",distance,8);
                return ActionReadiness.Yes();
            }
            return ActionReadiness.Yes();
        }
        public string PrimaryKey
        {
            get
            {
                if(Current==null)return "ui.completed";
                switch(Current.kind)
                {
                    case TaskKind.Relay:return "ui.deploy";
                    case TaskKind.Recharge:return "ui.recharge";
                    case TaskKind.Jam:return "ui.jam";
                    case TaskKind.Synchronize:return "ui.synchronize";
                    case TaskKind.Transmit:return "ui.transmit";
                    case TaskKind.Sabotage:return "ui.sabotage";
                    default:return "ui.seeCameras";
                }
            }
        }
        public List<InterfaceRequirement> Requirements()
        {
            var list=new List<InterfaceRequirement>();var s=Current;var b=g.birds[g.selected];if(s==null)return list;
            if(s.kind==TaskKind.Sabotage)
            {
                list.Add(new InterfaceRequirement(b.spy>=.55f,"ui.reqSpy",Mathf.RoundToInt(b.spy*100)));
                list.Add(new InterfaceRequirement(b.risk>=.7f,"ui.reqRisk",Mathf.RoundToInt(b.risk*100)));
                list.Add(new InterfaceRequirement(b.sector==s.sector&&Vector3.Distance(b.body.position,Focus)<=8,"ui.reqApproach",L.Sector(s.sector),Vector3.Distance(b.body.position,Focus)));
                list.Add(new InterfaceRequirement(g.birds.Any(other=>other!=b&&Scout(other,s.sector,true)),"ui.reqGuard"));
                list.Add(new InterfaceRequirement(g.story.charges>=1,"ui.reqCharges",g.story.charges,1));
            }
            else if(s.kind==TaskKind.Synchronize)
            {
                int n=Enumerable.Range(0,3).Count(i=>g.birds.Any(v=>Scout(v,i)));
                list.Add(new InterfaceRequirement(n>=s.count,"ui.reqCoverage",n,s.count));
                list.Add(new InterfaceRequirement(hold>=6,"ui.reqHold",Mathf.Min(6,hold)));
            }
            else if(s.kind==TaskKind.Transmit)
            {
                list.Add(new InterfaceRequirement(RelayCount>0,"ui.reqRelay",RelayCount));
                list.Add(new InterfaceRequirement(g.story.intel>=s.count,"ui.reqIntel",g.story.intel,s.count));
                if(s.window)list.Add(new InterfaceRequirement(safeWindow>0,"ui.reqWindow",safeWindow));
            }
            else if(s.kind==TaskKind.Recall)
            {
                if(s.target==1)list.Add(new InterfaceRequirement(recalled.Count>0||g.threat>=.35f,"ui.reqFollower",Mathf.RoundToInt(g.threat*100)));
                list.Add(new InterfaceRequirement(recalled.Count>=s.count,"ui.reqRecall",recalled.Count,s.count));
                list.Add(new InterfaceRequirement(stepValue>=s.count,"ui.reqArrival",stepValue,s.count));
            }
            else if(s.kind==TaskKind.Refocus)
            {
                list.Add(new InterfaceRequirement(g.birds[0].spy>.6f,"ui.reqRefocusSpy"));
                list.Add(new InterfaceRequirement(g.birds[0].curiosity<.25f,"ui.reqRefocusCuriosity"));
                list.Add(new InterfaceRequirement(hold>=8,"ui.reqRefocusTime",Mathf.Min(8,hold)));
            }
            else if(s.kind==TaskKind.Observe)
            {
                if(s.target!=2)list.Add(new InterfaceRequirement(g.birds.Any(v=>Scout(v,s.sector,s.target==1)),"ui.reqScout",L.Sector(s.sector)));
                if(s.target==1)list.Add(new InterfaceRequirement(g.birds.Any(v=>Scout(v,s.sector,true)),"ui.reqCovert"));
                list.Add(new InterfaceRequirement(stepValue>=s.count,"c.progress",stepValue,s.count));
            }
            else if(s.kind==TaskKind.Follow)
            {
                list.Add(new InterfaceRequirement(stepValue>=s.count,"c.progress",stepValue,s.count));
                list.Add(new InterfaceRequirement(PhotoWait<=0,"c.photoNext",PhotoWait));
            }
            else list.Add(new InterfaceRequirement(stepValue>=s.count,"c.progress",stepValue,s.count));
            return list;
        }
    }
}

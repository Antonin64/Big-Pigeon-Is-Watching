using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public enum TaskKind { Identify,Observe,Collect,Photo,Follow,Angles,Decode,Deduce,Relay,Synchronize,Sabotage,Jam,Recall,Refocus,Choice,Transmit,Recharge,Explore,Prepare }
    [Serializable] public class SeagullStory
    {
        public int intel,kits=2,charges=3,batteries=2,duckTrust,support,pressure,relayMask,ending,failedDays;
    }
    public sealed class OperationTask
    {
        public TaskKind kind;public int count,sector,target;public bool window;
        public OperationTask(TaskKind k,int n=1,int s=0,int t=0,bool w=false){kind=k;count=n;sector=s;target=t;window=w;}
    }
    public static class SeagullCampaign
    {
        static OperationTask T(TaskKind k,int n=1,int s=0,int t=0,bool w=false){return new OperationTask(k,n,s,t,w);}
        public static OperationTask[] Day(int d)
        {
            switch(d)
            {
                case 1:return new[]{T(TaskKind.Identify,1,0,0),T(TaskKind.Observe,2,0),T(TaskKind.Deduce,1,0,1)};
                case 2:return new[]{T(TaskKind.Collect,12,1),T(TaskKind.Prepare,1,0,0),T(TaskKind.Relay,1,0)};
                case 3:return new[]{T(TaskKind.Synchronize,2,0),T(TaskKind.Photo,1,1,1),T(TaskKind.Deduce,1,0,2)};
                case 4:return new[]{T(TaskKind.Follow,2,2,3),T(TaskKind.Transmit,2,2),T(TaskKind.Choice)};
                case 5:return new[]{T(TaskKind.Collect,6,1),T(TaskKind.Recall,1,0,1),T(TaskKind.Identify,1,1,4)};
                case 6:return new[]{T(TaskKind.Prepare,2,0,1),T(TaskKind.Synchronize,2,0),T(TaskKind.Transmit,3,0)};
                case 7:return new[]{T(TaskKind.Refocus,8,0),T(TaskKind.Photo,1,0,0),T(TaskKind.Decode,3)};
                case 8:return new[]{T(TaskKind.Identify,1,2,3),T(TaskKind.Choice),T(TaskKind.Photo,1,2,3)};
                case 9:return new[]{T(TaskKind.Observe,2,1),T(TaskKind.Photo,1,1,2),T(TaskKind.Sabotage,1,1)};
                case 10:return new[]{T(TaskKind.Jam,2),T(TaskKind.Recharge),T(TaskKind.Recall,2)};
                case 11:return new[]{T(TaskKind.Identify,1,0,0),T(TaskKind.Angles,2,0,0),T(TaskKind.Deduce,1,0,0)};
                case 12:return new[]{T(TaskKind.Relay,1,2),T(TaskKind.Observe,2,2,1),T(TaskKind.Transmit,3,2,0,true)};
                case 13:return new[]{T(TaskKind.Collect,16,1),T(TaskKind.Choice),T(TaskKind.Photo,1,1,1)};
                case 14:return new[]{T(TaskKind.Choice,1,2,1),T(TaskKind.Recall,2),T(TaskKind.Photo,1,2,3)};
                case 15:return new[]{T(TaskKind.Observe,3,0,2),T(TaskKind.Decode,3),T(TaskKind.Synchronize,3),T(TaskKind.Transmit,3)};
                case 16:return new[]{T(TaskKind.Prepare,2,0,1),T(TaskKind.Jam,2),T(TaskKind.Relay,1,1),T(TaskKind.Recharge)};
                case 17:return new[]{T(TaskKind.Choice),T(TaskKind.Explore,3),T(TaskKind.Photo,1,1,2),T(TaskKind.Transmit,3)};
                case 18:return new[]{T(TaskKind.Observe,2,0,1),T(TaskKind.Recall,1,0,1),T(TaskKind.Decode,3)};
                case 19:return new[]{T(TaskKind.Collect,12,1),T(TaskKind.Relay,1,1),T(TaskKind.Synchronize,3),T(TaskKind.Transmit,4,1,0,true)};
                default:return new[]{T(TaskKind.Identify,1,0,5),T(TaskKind.Synchronize,3),T(TaskKind.Choice),T(TaskKind.Recall,2)};
            }
        }
    }
    public sealed partial class CampaignDirector
    {
        readonly PigeonGame g;
        public OperationTask[] tasks;
        public int index,stepValue;public float safeWindow,hold,actionCooldown;
        public float PhotoWait {get{return Mathf.Max(0,8-(g.elapsed-followAt));}}
        public int[] scans=new int[3],explored=new int[3];int[] covertScans=new int[3],covertStart=new int[3];
        int foodStart;int[] scanStart=new int[3];float followAt=-100;
        readonly HashSet<int> photographers=new HashSet<int>(),recalled=new HashSet<int>();
        public readonly List<Transform> props=new List<Transform>();
        public string lastMessageKey="";
        public string lastMessage {get{return string.IsNullOrEmpty(lastMessageKey)?"":L.T(lastMessageKey);}}
        public bool Complete {get{return tasks!=null&&index>=tasks.Length;}}
        public OperationTask Current {get{return tasks==null||Complete?null:tasks[index];}}
        public int Total {get{return tasks==null?3:tasks.Length;}}
        public bool Hostile {get{return g.day==3||g.day==5||g.day>=9;}}
        public int RequiredSector {get{return Current==null?0:Current.sector;}}
        public int Npc {get{return Current!=null&&(Current.kind==TaskKind.Identify||Current.kind==TaskKind.Follow||Current.kind==TaskKind.Angles)?Current.target:-1;}}
        public int RelayCount {get{return ((g.story.relayMask&1)>0?1:0)+((g.story.relayMask&2)>0?1:0)+((g.story.relayMask&4)>0?1:0);}}
        public CampaignDirector(PigeonGame game){g=game;BuildProps();}
        void BuildProps()
        {
            var root=g.dynamicRoot;
            props.Add(GameObject.Find("BIN_07")!=null?GameObject.Find("BIN_07").transform:Marker("Bin evidence",new Vector3(-11,0,-.5f),"B8D6A2",1.4f));
            props.Add(Marker("SEALED CRATE",new Vector3(10,.1f,2),"CA9C54",1.4f));
            var mast=Marker("SEAGULL TRANSMITTER",new Vector3(12,.1f,8),"677E80",3);
            PigeonWorld.Part("Antenna arm",mast,new Vector3(0,3,0),new Vector3(2,.13f,.15f),"D9C57C");props.Add(mast);
            props.Add(Marker("DUCK ARCHIVE",new Vector3(-6,.1f,8),"739A89",1.4f));
        }
        Transform Marker(string name,Vector3 p,string color,float h)
        {
            var t=PigeonWorld.Group(name,g.dynamicRoot,p).transform;
            PigeonWorld.Part("Case",t,new Vector3(0,h*.5f,0),new Vector3(.75f,h,.65f),color);
            PigeonWorld.Part("Signal",t,new Vector3(0,h+.12f,0),new Vector3(.3f,.25f,.3f),"E8C267",PrimitiveType.Sphere);
            return t;
        }
        public Vector3 Focus
        {
            get
            {
                var s=Current;if(s==null)return new Vector3(-5,1,-1);
                if(Npc>=0)return Npc==5?new Vector3(-5,.8f,-1):g.humans[Npc].position;
                if(s.kind==TaskKind.Photo)return props[s.target].position;
                if(s.kind==TaskKind.Sabotage)return props[2].position;
                return g.SectorPoint(s.sector);
            }
        }
        public string Describe(OperationTask s)
        {
            if(s==null)return L.T("c.done");
            if(s.kind==TaskKind.Prepare)return L.F(s.target==0?"c.prepareKit":"c.prepareCell",s.count);
            if(s.kind==TaskKind.Observe&&s.target==2)return L.T("c.observeAll");
            return L.F("c.task."+s.kind,s.count,L.Sector(s.sector),L.T((s.kind==TaskKind.Photo?"c.object.":"c.subject.")+s.target));
        }
        public string Objective {get{return Complete?L.T("c.done"):Describe(Current);}}
        public string Hint
        {
            get
            {
                if(Complete)return L.T("tip.done");
                string hint=L.T("c.hint."+Current.kind);
                if(Current.kind==TaskKind.Observe&&Current.target==1)hint+=" "+L.T("c.covert");
                if(Current.kind==TaskKind.Transmit&&Current.window)hint+=" "+L.T("c.windowHint");
                if(Current.kind==TaskKind.Decode)hint+=" "+L.T(g.day==18?"c.cipher2":"c.cipher1");
                return hint;
            }
        }
        public void Reset()
        {
            tasks=SeagullCampaign.Day(g.day);index=0;safeWindow=0;actionCooldown=0;lastMessageKey="";
            scans=new int[3];covertScans=new int[3];explored=new int[3];
            if(g.day==16)g.story.relayMask&=~2;
            Enter();
        }
        void Enter()
        {
            lastMessageKey="";stepValue=0;hold=0;photographers.Clear();recalled.Clear();followAt=-100;
            foodStart=g.todayFries;scanStart=(int[])scans.Clone();covertStart=(int[])covertScans.Clone();g.progress=index;
            foreach(var b in g.birds)b.decision=0;
        }
        void Advance()
        {
            g.AddLog("c.log.step",index+1,tasks.Length);g.story.intel=Mathf.Min(24,g.story.intel+1);
            index++;g.progress=index;Enter();
        }
        public void Scan(BirdState b){scans[Mathf.Clamp(b.sector,0,2)]++;if(b.risk<=.3f)covertScans[b.sector]++;g.story.intel=Mathf.Min(24,g.story.intel+1);}
        public void Moved(BirdState b,float distance){if(b.action==2&&b.caught<=0)explored[b.sector]+=Mathf.RoundToInt(distance*100);}
        bool Scout(BirdState b,int sector,bool covert=false)
        {
            return b.caught<=0&&b.recall<=0&&b.sector==sector&&b.action==0&&b.spy>=.55f&&b.energy>.2f&&(!covert||b.risk<=.3f)&&Vector3.Distance(b.body.position,g.SectorPoint(sector))<14;
        }
        public bool Covered(int sector,BirdState except=null){return g.birds.Any(b=>b!=except&&Scout(b,sector,true));}
        public void Tick(float dt)
        {
            safeWindow=Mathf.Max(0,safeWindow-dt);actionCooldown=Mathf.Max(0,actionCooldown-dt);
            if(Complete)return;
            var s=Current;
            if(s.kind==TaskKind.Collect){stepValue=Mathf.Max(0,g.todayFries-foodStart);if(stepValue>=s.count)Advance();}
            else if(s.kind==TaskKind.Observe)
            {
                if(s.target==2){stepValue=Enumerable.Range(0,3).Count(i=>scans[i]>scanStart[i]);}
                else
                {
                    bool active=g.birds.Any(b=>Scout(b,s.sector,s.target==1));
                    stepValue=active?(s.target==1?covertScans[s.sector]-covertStart[s.sector]:scans[s.sector]-scanStart[s.sector]):0;
                }
                if(stepValue>=s.count)Advance();
            }
            else if(s.kind==TaskKind.Prepare){stepValue=s.target==0?g.story.kits:g.story.charges;if(stepValue>=s.count)Advance();}
            else if(s.kind==TaskKind.Relay){stepValue=(g.story.relayMask&(1<<s.sector))!=0?1:0;if(stepValue>0)Advance();}
            else if(s.kind==TaskKind.Synchronize)
            {
                int n=Enumerable.Range(0,3).Count(i=>g.birds.Any(b=>Scout(b,i)));
                hold=n>=s.count?hold+dt:0;stepValue=Mathf.FloorToInt(hold);
            }
            else if(s.kind==TaskKind.Refocus)
            {
                var b=g.birds[0];hold=b.spy>.6f&&b.curiosity<.25f&&b.caught<=0?hold+dt:0;stepValue=Mathf.FloorToInt(hold);
                if(hold>=s.count){b.obsession=0;g.AddLog("log.bin");Advance();}
            }
            else if(s.kind==TaskKind.Explore){stepValue=explored.Count(n=>n>=1000);if(stepValue>=s.count)Advance();}
            else if(s.kind==TaskKind.Recall)
            {
                stepValue=recalled.Count(i=>i<g.birds.Count&&g.birds[i].caught<=0&&Vector3.Distance(g.birds[i].body.position,new Vector3(0,.12f,-10))<2);
                if(stepValue>=s.count)Advance();
            }
        }
        public void OnRecall(int bird,float oldThreat)
        {
            if(Current!=null&&Current.kind==TaskKind.Recall&&(Current.target!=1||oldThreat>=.35f))recalled.Add(bird);
        }
        public void OnJam(){if(Current!=null&&Current.kind==TaskKind.Jam){stepValue++;if(stepValue>=Current.count)Advance();}}
        public void OnRescue(){if(g.day==14&&Current!=null&&Current.kind==TaskKind.Choice)Advance();}
        public bool Confirm(int npc,int bird)
        {
            var s=Current;if(s==null||Npc<0)return false;
            if(npc!=Npc){g.funds-=15;g.penalties+=15;g.story.pressure=Mathf.Min(6,g.story.pressure+1);g.AddLog("log.false");return false;}
            if(s.kind==TaskKind.Identify){Advance();return true;}
            if(s.kind==TaskKind.Follow)
            {
                if(g.elapsed-followAt<8){lastMessageKey="c.waitPhoto";g.AddLog("c.waitPhoto");return false;}
                followAt=g.elapsed;stepValue++;if(stepValue>=s.count)Advance();return true;
            }
            if(s.kind==TaskKind.Angles){photographers.Add(bird);stepValue=photographers.Count;if(stepValue>=s.count)Advance();return true;}
            return false;
        }
        public bool Photo(int objectIndex)
        {
            if(Current==null||Current.kind!=TaskKind.Photo||Current.target!=objectIndex)return false;
            var b=g.birds[g.selected];var p=props[objectIndex].position+Vector3.up;
            var v=b.camera.WorldToViewportPoint(p);
            if(b.caught>0||Vector3.Distance(b.body.position,p)>24+g.lens*6||v.z<0||v.x<0||v.x>1||v.y<.05f||v.y>.95f){lastMessageKey="c.frame";return false;}
            Advance();return true;
        }
        public bool SpendFood(int amount)
        {
            if(g.stock<amount)return false;g.stock-=amount;g.foodSpentToday+=amount;return true;
        }
        public bool Resupply(int item)
        {
            int[] costs={20,12,15,18};if(g.funds<costs[item])return false;
            if(item==0&&g.story.kits>=6||item==1&&g.story.charges>=8||item==2&&g.story.batteries>=6||item==3&&g.stock>54)return false;
            g.funds-=costs[item];if(item==0)g.story.kits++;if(item==1)g.story.charges++;if(item==2)g.story.batteries++;if(item==3)g.stock+=6;
            g.AddLog("c.log.supply",item);return true;
        }
        public bool Decoy()
        {
            if(safeWindow>0||!SpendFood(6))return false;
            safeWindow=16;g.threat=Mathf.Max(.05f,g.threat-.25f);foreach(var b in g.birds)b.exposure=Mathf.Max(0,b.exposure-.25f);
            g.AddLog("c.log.decoy");return true;
        }
        public bool Battery()
        {
            var b=g.birds[g.selected];if(g.story.batteries<1||b.caught>0||b.energy>.95f)return false;
            g.story.batteries--;b.energy=Mathf.Min(1,b.energy+.45f);b.exposure=Mathf.Max(0,b.exposure-.25f);g.AddLog("c.log.battery",b.name);
            if(Current!=null&&Current.kind==TaskKind.Recharge)Advance();return true;
        }
        public bool DeployRelay()
        {
            var b=g.birds[g.selected];int mask=1<<b.sector;
            if((g.story.relayMask&mask)!=0||g.story.kits<1||b.caught>0||b.energy<.2f||Vector3.Distance(b.body.position,g.SectorPoint(b.sector))>8)return false;
            g.story.kits--;g.story.relayMask|=mask;b.energy-=.1f;g.AddLog("c.log.relay",b.sector);
            if(Current!=null&&Current.kind==TaskKind.Relay&&Current.sector==b.sector)Advance();return true;
        }
        public bool Execute()
        {
            if(Current==null||g.InputBlocked||!g.running)return false;var s=Current;var b=g.birds[g.selected];
            if(s.kind==TaskKind.Relay)return DeployRelay();
            if(s.kind==TaskKind.Recharge)return Battery();
            if(s.kind==TaskKind.Jam){g.Jam();return true;}
            if(s.kind==TaskKind.Synchronize)
            {
                if(hold<6){lastMessageKey="c.syncWait";return false;}Advance();return true;
            }
            if(s.kind==TaskKind.Transmit)
            {
                if(RelayCount<1||g.story.intel<s.count||s.window&&safeWindow<=0){lastMessageKey="c.transmitWait";return false;}
                g.story.intel-=s.count;g.story.support++;Advance();return true;
            }
            if(s.kind==TaskKind.Sabotage)
            {
                bool cover=g.birds.Any(other=>other!=b&&Scout(other,s.sector,true));
                if(b.caught>0||b.risk<.7f||b.spy<.55f||b.sector!=s.sector||!cover||g.story.charges<1||Vector3.Distance(b.body.position,Focus)>8){lastMessageKey="c.sabotageWait";return false;}
                g.story.charges--;b.exposure=Mathf.Clamp01(b.exposure+.35f);g.story.pressure=Mathf.Max(0,g.story.pressure-2);g.threat=Mathf.Max(.1f,g.threat-.35f);Advance();return true;
            }
            return false;
        }
        public bool Deduce(int answer)
        {
            if(Current==null||actionCooldown>0)return false;
            if(Current.kind==TaskKind.Decode)
            {
                int[] sequence=g.day==18?new[]{0,2,1}:new[]{2,0,1};
                if(answer!=sequence[stepValue]){stepValue=0;g.funds-=8;actionCooldown=3;lastMessageKey="c.wrong";return false;}
                stepValue++;if(stepValue==3)Advance();return true;
            }
            if(Current.kind!=TaskKind.Deduce)return false;
            if(answer!=Current.target){g.funds-=8;actionCooldown=3;lastMessageKey="c.wrong";return false;}
            g.story.support++;Advance();return true;
        }
        public string ChoiceText(int option){return L.T("c.choice."+g.day+"."+option);}
        public bool Choose(int option)
        {
            if(Current==null||Current.kind!=TaskKind.Choice||g.InputBlocked)return false;
            bool paid=false;
            if(g.day==14)
            {
                if(option==0&&g.funds>=90){g.funds-=90;paid=true;}
                if(option==1)paid=SpendFood(20);
                if(option==2&&g.story.intel>=5){g.story.intel-=5;g.story.duckTrust--;paid=true;}
                if(!paid)return false;
                g.RescueFromStory();return true;
            }
            if(g.day==4)
            {
                if(option==0&&g.story.intel>=2){g.story.intel-=2;g.story.support++;g.story.pressure++;paid=true;}
                if(option==1&&SpendFood(6)){g.story.duckTrust++;g.story.pressure--;paid=true;}
                if(option==2){g.story.intel=Mathf.Min(24,g.story.intel+1);paid=true;}
            }
            if(g.day==8)
            {
                if(option==0&&SpendFood(8)){g.story.duckTrust+=2;paid=true;}
                if(option==1&&g.funds>=30){g.funds-=30;g.story.support++;paid=true;}
                if(option==2){g.story.intel=Mathf.Min(24,g.story.intel+2);g.story.duckTrust--;g.story.pressure++;paid=true;}
            }
            if(g.day==13)
            {
                if(option==0&&SpendFood(10)){g.story.pressure-=2;paid=true;}
                if(option==1&&g.funds>=24){g.funds-=24;g.story.pressure--;paid=true;}
                if(option==2&&g.story.intel>=2){g.story.intel-=2;g.story.support++;g.story.pressure--;paid=true;}
            }
            if(g.day==17)
            {
                if(option==0&&g.story.intel>=3){g.story.intel-=3;g.story.support+=2;paid=true;}
                if(option==1&&g.story.duckTrust>=1&&SpendFood(6)){g.story.pressure-=2;paid=true;}
                if(option==2&&g.funds>=45){g.funds-=45;g.story.support++;paid=true;}
            }
            if(g.day==20)
            {
                if(option==0&&g.story.intel>=4){g.story.intel-=4;g.story.ending=g.story.support>=2?1:2;paid=true;}
                if(option==1&&g.story.duckTrust>=1&&SpendFood(8)){g.story.ending=3;paid=true;}
                if(option==2&&g.story.charges>=2){g.story.charges-=2;g.story.ending=4;paid=true;}
            }
            if(!paid){lastMessageKey="c.resourcesMissing";return false;}
            g.story.pressure=Mathf.Clamp(g.story.pressure,0,6);g.story.duckTrust=Mathf.Clamp(g.story.duckTrust,-3,6);g.story.support=Mathf.Clamp(g.story.support,0,12);
            g.AddLog("c.log.choice",option+1);Advance();return true;
        }
        public void Settle(bool success)
        {
            g.story.pressure=Mathf.Clamp(g.story.pressure+(success?-1:1),0,6);
            if(!success)g.story.failedDays++;
        }
    }
}


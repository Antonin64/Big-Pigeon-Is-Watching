using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public enum TaskKind { Identify,Observe,Collect,Photo,Follow,Angles,Recall,Choice,Explore,Combo,Discover,CacheHarvest,CoveredHarvest,SafeHarvest,Nourish,Calm,SafeIntel,Spread,Rescue,Survive,Escort,RepelDucks,Unmask,CatchDuck,BribeDuck,Construct,Assist,Project }
    [Serializable] public class SeagullStory
    {
        public int technologies;public int version=2,intel,duckTrust,support,pressure,ending,failedDays,discoveredCombos;
        public int approach=-1;public int[] routes=new int[PigeonGame.LastDay+1];
    }
    public sealed class OperationTask
    {
        public TaskKind kind;public int count,sector,target;
        public OperationTask(TaskKind k,int n=1,int s=-1,int t=0){kind=k;count=n;sector=s;target=t;}
    }
    public static class SeagullCampaign
    {
        static OperationTask T(TaskKind k,int n=1,int s=-1,int t=0){return new OperationTask(k,n,s,t);}
        public static OperationTask[] Day(int d){return Day(d,0);}
        public static OperationTask[] Day(int d,int route)
        {
            if(d<1||d>PigeonGame.LastDay)throw new ArgumentOutOfRangeException("d");
            if(d>=21)return Enumerable.Range(0,3).Select(i=>T(TaskKind.Project,ExpansionCampaign.GoalRequirement(d,i),-1,i)).ToArray();
            if(d==8||d==12||d==17)
            {
                if(route==1)return new[]{T(TaskKind.Choice),T(TaskKind.Discover,d==8?1:2),T(TaskKind.SafeIntel,d==8?4:6)}.Concat(d==12?new[]{T(TaskKind.Assist)}:new OperationTask[0]).ToArray();
                if(route==2)return new[]{T(TaskKind.Choice),T(TaskKind.Calm,d==8?10:16),T(TaskKind.SafeHarvest,d==8?12:18)}.Concat(d==12?new[]{T(TaskKind.Assist)}:new OperationTask[0]).ToArray();
                return new[]{T(TaskKind.Choice),T(TaskKind.Spread,2,-1,d==8?4:7),T(TaskKind.Survive,d==8?12:20)}.Concat(d==12?new[]{T(TaskKind.Assist)}:new OperationTask[0]).ToArray();
            }
            switch(d)
            {
                case 1:return new[]{T(TaskKind.Observe,1,0),T(TaskKind.Identify,1,0,0)};
                case 2:return new[]{T(TaskKind.Collect,8,1),T(TaskKind.Explore,10,0)};
                case 3:return new[]{T(TaskKind.Combo,6,1,0),T(TaskKind.CoveredHarvest,8,1)};
                case 4:return new[]{T(TaskKind.Discover,1),T(TaskKind.CacheHarvest,6),T(TaskKind.Construct,1,0,0)};
                case 5:return new[]{T(TaskKind.Combo,6,1,2),T(TaskKind.SafeHarvest,8,1)};
                case 6:return new[]{T(TaskKind.Combo,6,0,3),T(TaskKind.Calm,6)};
                case 7:return new[]{T(TaskKind.Escort),T(TaskKind.RepelDucks,3)};
                case 9:return new[]{T(TaskKind.Unmask),T(TaskKind.CatchDuck)};
                case 10:return new[]{T(TaskKind.Calm,12),T(TaskKind.SafeHarvest,14),T(TaskKind.Construct,1,1,1)};
                case 11:return new[]{T(TaskKind.CatchDuck),T(TaskKind.Collect,8)};
                case 13:return new[]{T(TaskKind.BribeDuck,3),T(TaskKind.CatchDuck),T(TaskKind.Recall)};
                case 14:return new[]{T(TaskKind.Rescue,10,2),T(TaskKind.Recall,2)};
                case 15:return new[]{T(TaskKind.Discover,2),T(TaskKind.Angles,2,0,0),T(TaskKind.Calm,10)};
                case 16:return new[]{T(TaskKind.Nourish,2),T(TaskKind.Collect,16),T(TaskKind.Survive,12)};
                case 18:return new[]{T(TaskKind.Escort),T(TaskKind.RepelDucks,6),T(TaskKind.SafeHarvest,10)};
                case 19:return new[]{T(TaskKind.Discover,2),T(TaskKind.SafeHarvest,20),T(TaskKind.Calm,12)};
                default:
                    if(route==1)return new[]{T(TaskKind.Choice),T(TaskKind.Spread,3,-1,6),T(TaskKind.Nourish,2),T(TaskKind.Survive,18)};
                    if(route==2)return new[]{T(TaskKind.Choice),T(TaskKind.Calm,18),T(TaskKind.Discover,3),T(TaskKind.SafeHarvest,18)};
                    return new[]{T(TaskKind.Choice),T(TaskKind.Angles,2,0,5),T(TaskKind.SafeIntel,8),T(TaskKind.Calm,12)};
            }
        }
    }
    public sealed partial class CampaignDirector
    {
        readonly PigeonGame g;
        public OperationTask[] tasks;public int index;public int stepValue {get{return Current==null?0:Mathf.FloorToInt(Value(index));}}
        public readonly List<Transform> props=new List<Transform>();
        public int[] scans=new int[3],explored=new int[3];public int safeIntel;
        bool[] done;float[] baseline,manual,followAt;HashSet<int>[] photographers;
        readonly HashSet<int> recalled=new HashSet<int>();
        string messageKey="";
        public string lastMessage {get{return string.IsNullOrEmpty(messageKey)?"":L.T(messageKey);}}
        public bool Parallel {get{return g.day>=7&&g.day<=20;}}
        public bool Complete {get{return done!=null&&done.All(v=>v);}}
        public int Total {get{return tasks==null?1:tasks.Length;}}
        public int CompletedCount {get{return done==null?0:done.Count(v=>v);}}
        public OperationTask Current {get{return Complete||tasks==null?null:tasks[Mathf.Clamp(index,0,tasks.Length-1)];}}
        public bool Hostile {get{return g.day>=6;}}
        public int RequiredSector {get{return g.extension!=null&&g.extension.Enabled?g.extension.Sector:g.comic!=null&&g.comic.Enabled&&Current!=null&&g.comic.Handles(Current.kind)?g.comic.Sector:Current==null||Current.sector<0?g.birds[g.selected].sector:Current.sector;}}
        public int Npc {get{return Current!=null&&(Current.kind==TaskKind.Identify||Current.kind==TaskKind.Follow||Current.kind==TaskKind.Angles)?Current.target:-1;}}
        public CampaignDirector(PigeonGame game){g=game;BuildProps();}
        void BuildProps()
        {
            props.Add(GameObject.Find("BIN_07")!=null?GameObject.Find("BIN_07").transform:Marker("Bin evidence",new Vector3(-11,0,-.5f),"B8D6A2",1.4f));
            props.Add(Marker("SEALED CRATE",new Vector3(10,.1f,2),"CA9C54",1.4f));
            var mast=Marker("SEAGULL ANTENNA",new Vector3(12,.1f,8),"677E80",4.9f);
            PigeonWorld.Part("Antenna arm",mast,new Vector3(0,4.6f,0),new Vector3(2,.09f,.1f),"D9C57C");props.Add(mast);
            props.Add(Marker("DUCK ARCHIVE",new Vector3(-6,.1f,8),"739A89",1.4f));
        }
        Transform Marker(string name,Vector3 p,string color,float h)
        {
            var t=PigeonWorld.Group(name,g.dynamicRoot,p).transform;
            // Evidence keeps the size of its photo frame: a crate, a filing cabinet or a lattice mast.
            var m=new Mason();string paint="#"+color;
            if(h>2)
            {
                m.Box("Concrete",0,.15f,0,.9f,.3f,.9f);
                for(int k=0;k<4;k++)
                {
                    float x=k%2==0?-1:1,z=k<2?-1:1;m.Bar(paint,new Vector3(x*.3f,.3f,z*.3f),new Vector3(x*.08f,h,z*.08f),.035f);
                    for(int n=0;n<5;n++){float a=Mathf.Lerp(.3f,.08f,n/5f),c=Mathf.Lerp(.3f,.08f,(n+1)/5f);float y=.3f+(h-.3f)*n/5,top=.3f+(h-.3f)*(n+1)/5;m.Push(Vector3.zero,k*90);m.Bar(paint,new Vector3(-a,y,-a),new Vector3(c,top,-c),.018f);m.Pop();}
                }
            }
            else if(name=="DUCK ARCHIVE")
            {
                m.Box(paint,0,h*.5f,0,.75f,h,.65f);
                for(int k=0;k<4;k++){float y=.2f+k*(h-.1f)/4;m.Box("Iron",0,y,-.33f,.69f,.3f,.02f);m.Box(paint,0,y,-.345f,.65f,.27f,.03f);m.Box("Cream",0,y+.05f,-.365f,.22f,.08f,.01f);m.Box("Brass",0,y-.06f,-.38f,.2f,.03f,.04f);}
            }
            else
            {
                m.Box("WoodDark",0,h*.5f,0,.68f,h-.04f,.58f);
                for(int side=0;side<4;side++)
                {
                    float w=side%2==0?.75f:.65f,d=side%2==0?-.31f:-.36f;m.Push(Vector3.zero,side*90);
                    for(int k=0;k<5;k++)m.Box("WoodLight",0,.14f+k*(h-.02f)/5,d,w-.04f,h/5-.035f,.04f);
                    for(int e=-1;e<=1;e+=2)m.Box("WoodLight",e*(w*.5f-.05f),h*.5f,d-.02f,.09f,h,.05f);
                    m.Bar("WoodLight",new Vector3(-w*.4f,.1f,d-.025f),new Vector3(w*.4f,h-.1f,d-.025f),.04f);m.Pop();
                }
                for(int k=0;k<4;k++)m.Box("WoodLight",-.27f+k*.18f,h,0,.165f,.04f,.65f);
                m.Box("Red",0,h*.62f,-.37f,.3f,.2f,.02f);
            }
            m.Ball("Lamp",new Vector3(0,h+.08f,0),.09f,10);m.Finish("Case",t);return t;
        }
        public Vector3 Focus
        {
            get
            {
                var s=Current;if(g.extension!=null&&g.extension.Enabled)return g.extension.Focus;if(s==null)return g.SectorPoint(g.birds[g.selected].sector);
                if(g.comic!=null&&g.comic.Enabled&&g.comic.Handles(s.kind))return g.comic.Focus;
                if(Npc>=0)return Npc==5?new Vector3(-5,.8f,-1):g.humans[Npc].position;
                if(s.kind==TaskKind.Photo)return props[s.target].position;
                return g.SectorPoint(RequiredSector);
            }
        }
        public bool Done(int i){return done!=null&&i>=0&&i<done.Length&&done[i];}
        public bool Active(int i)
        {
            if(Done(i)||i<0||i>=Total)return false;
            if(tasks[0].kind==TaskKind.Choice&&!done[0])return i==0;
            return Parallel||i==Array.FindIndex(done,v=>!v);
        }
        public void FocusTask(int i){if(Active(i)&&i!=index){index=i;messageKey="";foreach(var b in g.birds)b.decision=0;}}
        public string Describe(OperationTask s)
        {
            if(s==null)return L.T("c.done");
            if(s.kind==TaskKind.Project)return L.F("x.d"+g.day+".goal."+s.target,s.count);
            return L.F("b.task."+s.kind,s.count,s.sector<0?L.T("b.anySector"):L.Sector(s.sector),
                s.kind==TaskKind.Construct?L.T("t.plan."+s.target):s.kind==TaskKind.Combo?L.T("s.name."+s.target):s.kind==TaskKind.Photo?L.T("c.object."+s.target):L.T("c.subject."+s.target),s.target);
        }
        public string Objective {get{return Complete?L.T("c.done"):Describe(Current);}}
        public string ShortHint {get{return g.extension!=null&&g.extension.Enabled?L.T("x.shortHint"):g.comic!=null&&g.comic.Enabled?L.T("j.shortHint"):Current!=null&&(Current.kind==TaskKind.Identify||Current.kind==TaskKind.Follow||Current.kind==TaskKind.Angles||Current.kind==TaskKind.Photo)?L.T("b.manualShort"):L.T(g.day<=6?"b.short."+g.day:"b.problemShort");}}
        public string Hint
        {
            get
            {
                if(Complete)return L.T("tip.done");
                if(g.extension!=null&&g.extension.Enabled)return L.T(g.extension.HintKey);
                return L.T(g.day<=6?"b.lesson."+g.day:"b.problem."+g.day);
            }
        }
        public void Reset()
        {
            if(g.story.routes==null)g.story.routes=new int[PigeonGame.LastDay+1];else if(g.story.routes.Length<PigeonGame.LastDay+1)Array.Resize(ref g.story.routes,PigeonGame.LastDay+1);
            if(g.story.version<2){g.story.version=2;g.story.approach=-1;}
            tasks=SeagullCampaign.Day(g.day,Mathf.Clamp(g.story.routes[g.day],0,2));
            scans=new int[3];explored=new int[3];safeIntel=0;recalled.Clear();messageKey="";
            g.synergies.Reset();Initialize();
            if(g.day==6||g.day==10||g.day==19)g.threat=.68f;
            if(g.day==12||g.day==16||g.day==20)foreach(var b in g.birds)b.energy=.44f;
        }
        void Initialize()
        {
            done=new bool[tasks.Length];baseline=new float[tasks.Length];manual=new float[tasks.Length];followAt=Enumerable.Repeat(-100f,tasks.Length).ToArray();
            photographers=Enumerable.Range(0,tasks.Length).Select(i=>new HashSet<int>()).ToArray();index=0;g.progress=0;
            if(!Parallel)baseline[0]=Metric(tasks[0]);
        }
        float Metric(OperationTask s)
        {
            if(s.kind==TaskKind.Project)return g.extension.Value(s.target);
            if(g.comic!=null&&g.comic.Handles(s.kind))return g.comic.Metric(s.kind);
            if(s.kind==TaskKind.Construct||s.kind==TaskKind.Assist)return g.tech.Metric(s.kind,s.target,s.sector);
            var x=g.synergies;int z=s.sector;
            switch(s.kind)
            {
                case TaskKind.Observe:return z<0?scans.Sum():scans[z];
                case TaskKind.Collect:return z<0?x.harvest.Sum():x.harvest[z];
                case TaskKind.Explore:return (z<0?explored.Sum():explored[z])/100f;
                case TaskKind.Combo:return x.Time(s.target,z);
                case TaskKind.Discover:return x.CacheCount;
                case TaskKind.CacheHarvest:return z<0?x.cacheHarvest.Sum():x.cacheHarvest[z];
                case TaskKind.CoveredHarvest:return z<0?x.coveredHarvest.Sum():x.coveredHarvest[z];
                case TaskKind.SafeHarvest:return z<0?x.safeHarvest.Sum():x.safeHarvest[z];
                case TaskKind.Nourish:return x.sharedMeals;
                case TaskKind.Calm:return x.calmSeconds;
                case TaskKind.SafeIntel:return safeIntel;
                case TaskKind.Spread:return x.harvest.Count(n=>n>=s.target);
                case TaskKind.Rescue:return x.duckCase;
                case TaskKind.Survive:return x.safeSeconds;
                case TaskKind.Recall:return recalled.Count(i=>i<g.birds.Count&&g.birds[i].caught<=0&&Vector3.Distance(g.birds[i].body.position,new Vector3(0,.12f,-10))<2);
                default:return 0;
            }
        }
        public float Value(int i)
        {
            if(Done(i))return tasks[i].count;
            var s=tasks[i];
            if(s.kind==TaskKind.Identify||s.kind==TaskKind.Photo||s.kind==TaskKind.Follow||s.kind==TaskKind.Angles||s.kind==TaskKind.Choice)return manual[i];
            if(s.kind==TaskKind.Survive)return Metric(s);
            // Cache discoveries and social trust are durable facts, not consumable counters.
            return Mathf.Max(0,Metric(s)-baseline[i]);
        }
        void FinishTask(int i)
        {
            if(done[i])return;done[i]=true;if(Complete)PigeonSound.Success();g.progress=CompletedCount;g.AddLog("c.log.step",CompletedCount,Total);
            if(!Complete)
            {
                int next=Array.FindIndex(done,v=>!v);if(!Parallel)baseline[next]=(tasks[next].kind==TaskKind.Project||tasks[next].kind==TaskKind.Construct||tasks[next].kind==TaskKind.Discover||tasks[next].kind==TaskKind.CacheHarvest)?0:Metric(tasks[next]);
                if(index==i||!Active(index))index=next;
            }
            else if(g.day==20)g.story.ending=g.story.routes[20]==1?3:g.story.routes[20]==2?4:g.story.support>=3?1:2;
            else if(g.day==PigeonGame.LastDay&&g.story.ending==0)g.story.ending=g.story.support>=3?1:2;
        }
        public void Tick(float dt)
        {
            if(Complete)return;
            for(int i=0;i<Total;i++)if(Active(i)&&tasks[i].kind!=TaskKind.Choice&&Value(i)>=tasks[i].count)FinishTask(i);
        }
        public void Scan(BirdState b)
        {
            scans[b.sector]++;int n=1+g.synergies.ScanBonus(b)+(g.tech.NearPlan(b,2)?1:0);g.story.intel=Mathf.Min(99,g.story.intel+n);
            if(b.exposure<.65f&&g.threat<=.5f)safeIntel+=n;g.synergies.OnScan(b);
        }
        public void Moved(BirdState b,float distance){if(b.action==2&&b.caught<=0)explored[b.sector]+=Mathf.RoundToInt(distance*100);}
        public bool Covered(int sector,BirdState except=null){return g.synergies.Covered(sector,except);}
        public void OnRecall(int bird,float oldThreat){recalled.Add(bird);}
        public void OnRescue(){g.story.duckTrust++;g.AddLog("b.log.rescue");}
        public bool Confirm(int npc,int bird)
        {
            var s=Current;if(s==null||Npc<0||!Active(index)||g.InputBlocked||!g.running)return false;
            if(npc!=Npc){g.funds-=15;g.penalties+=15;g.story.pressure=Mathf.Min(6,g.story.pressure+1);g.AddLog("log.false");PigeonSound.Mistake();return false;}
            if(s.kind==TaskKind.Follow)
            {
                if(g.elapsed-followAt[index]<8){messageKey="c.waitPhoto";return false;}
                followAt[index]=g.elapsed;manual[index]++;
            }
            else if(s.kind==TaskKind.Angles){photographers[index].Add(bird);manual[index]=photographers[index].Count;}
            else manual[index]=1;
            if(manual[index]>=s.count)FinishTask(index);return true;
        }
        public bool Photo(int objectIndex)
        {
            var s=Current;if(s==null||s.kind!=TaskKind.Photo||s.target!=objectIndex||g.InputBlocked||!g.running)return false;
            var b=g.birds[g.selected];var p=props[objectIndex].position+Vector3.up;
            var v=b.camera.WorldToViewportPoint(p);
            if(b.caught>0||Vector3.Distance(b.body.position,p)>24+g.lens*6||v.z<0||v.x<0||v.x>1||v.y<.05f||v.y>.95f){messageKey="c.frame";return false;}
            FinishTask(index);return true;
        }
        public string ChoiceText(int option){return L.T(g.day==20?"b.finale."+option:"b.choice."+option);}
        public bool Choose(int option)
        {
            if(option<0||option>2||Current==null||Current.kind!=TaskKind.Choice||g.InputBlocked||!g.running)return false;
            g.story.routes[g.day]=option;g.story.approach=option;tasks=SeagullCampaign.Day(g.day,option);
            Initialize();done[0]=true;g.progress=1;index=1;
            // Parallel problems accept everything genuinely achieved during this day.
            g.AddLog("b.log.choice",option);return true;
        }
        public void Settle(bool success)
        {
            g.story.pressure=Mathf.Clamp(g.story.pressure+(success?-1:1),0,6);
            if(success)g.story.support=Mathf.Min(12,g.story.support+1);else g.story.failedDays++;
        }
    }
}


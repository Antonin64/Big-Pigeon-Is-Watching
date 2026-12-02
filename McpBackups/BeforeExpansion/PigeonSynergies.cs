using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    // Effects depend on distinct, available agents physically working in the same sector.
    public sealed class PigeonSynergies
    {
        readonly PigeonGame g;
        public const int ComboCount=7;
        bool truceAwarded;
        public readonly bool[,] active=new bool[3,ComboCount];
        public readonly float[,] seconds=new float[3,ComboCount];
        public readonly float[] discovery=new float[3];
        public readonly int[] cacheLeft=new int[3],harvest=new int[3],coveredHarvest=new int[3],safeHarvest=new int[3],cacheHarvest=new int[3];
        public readonly bool[] discovered=new bool[3];
        public readonly Transform[] caches=new Transform[3];
        readonly string[,] partners=new string[3,ComboCount];
        public int sharedMeals;public float calmSeconds,safeSeconds,duckCase;
        int previousCaptures;
        public PigeonSynergies(PigeonGame game)
        {
            g=game;
            for(int z=0;z<3;z++)
            {
                var root=PigeonWorld.Group("DISCOVERABLE FOOD "+z,g.dynamicRoot,CachePoint(z)).transform;
                PigeonWorld.Part("Hidden hamper",root,new Vector3(0,.18f,0),new Vector3(.9f,.35f,.65f),"9E794D");
                for(int i=0;i<5;i++)PigeonWorld.Part("Fries",root,new Vector3((i-2)*.14f,.47f,.03f*(i%2)),new Vector3(.09f,.4f,.1f),"F1C465");
                root.gameObject.SetActive(false);caches[z]=root;
            }
        }
        public Vector3 CachePoint(int z){return g.SectorPoint(z)+new Vector3(z==1?3:-2,.1f,2);}
        public void Reset()
        {
            Array.Clear(active,0,active.Length);Array.Clear(seconds,0,seconds.Length);Array.Clear(discovery,0,3);
            Array.Clear(cacheLeft,0,3);Array.Clear(harvest,0,3);Array.Clear(coveredHarvest,0,3);Array.Clear(safeHarvest,0,3);Array.Clear(cacheHarvest,0,3);Array.Clear(discovered,0,3);
            truceAwarded=false;sharedMeals=0;calmSeconds=0;safeSeconds=0;duckCase=0;previousCaptures=0;
            for(int z=0;z<3;z++)caches[z].gameObject.SetActive(false);
        }
        public bool Available(BirdState b,int z)
        {
            return b.body!=null&&b.sector==z&&b.caught<=0&&b.recall<=0&&b.energy>.15f&&Vector3.Distance(b.body.position,g.SectorPoint(z))<14;
        }
        public bool Scout(BirdState b,int z,bool cautious=false){return Available(b,z)&&b.action==0&&b.spy>=.55f&&(!cautious||b.risk<=.35f);}
        public bool Explorer(BirdState b,int z,bool bold=false){return Available(b,z)&&b.action==2&&b.curiosity>=.55f&&(!bold||b.risk>=.65f);}
        public bool Forager(BirdState b,int z,bool cautious=false){return Available(b,z)&&b.action==1&&b.steal>=.55f&&(!cautious||b.risk<=.5f);}
        bool Pair(BirdState a,BirdState b){return a!=null&&b!=null&&a!=b&&Vector3.Distance(a.body.position,b.body.position)<=g.city.CooperationRange;}
        void Set(int z,int combo,bool on,IEnumerable<BirdState> agents,float dt)
        {
            bool before=active[z,combo];active[z,combo]=on;
            partners[z,combo]=on?string.Join(" + ",agents.Select(b=>b.name).ToArray()):"";
            if(!on)return;seconds[z,combo]+=dt;
            if(!before)g.AddLog("s.log.active",combo,z,partners[z,combo]);
            if((g.story.discoveredCombos&(1<<combo))==0){g.story.discoveredCombos|=1<<combo;PigeonSound.Coo();g.AddLog("s.log.discovered",combo);}
        }
        public void Tick(float dt)
        {
            for(int z=0;z<3;z++)
            {
                var scout=g.birds.FirstOrDefault(b=>Scout(b,z));
                var guard=g.birds.FirstOrDefault(b=>Scout(b,z,true));
                var collector=g.birds.FirstOrDefault(b=>Forager(b,z));
                var quiet=g.birds.FirstOrDefault(b=>Forager(b,z,true));
                var explorer=g.birds.FirstOrDefault(b=>Explorer(b,z));
                var bold=g.birds.Where(b=>Explorer(b,z,true)).ToArray();
                var daring=bold.FirstOrDefault();
                Set(z,0,Pair(guard,collector),new[]{guard,collector},dt);
                Set(z,1,Pair(scout,explorer),new[]{scout,explorer},dt);
                Set(z,2,Pair(daring,quiet),new[]{daring,quiet},dt);
                bool flock=guard!=null&&bold.Length>=2&&Pair(guard,bold[0])&&Pair(guard,bold[1]);
                Set(z,3,flock,flock?new[]{guard,bold[0],bold[1]}:new BirdState[0],dt);
                var guards=g.birds.Where(b=>Scout(b,z,true)).ToArray();
                bool circle=g.city.ComboUnlocked(4)&&guards.Length>=2&&Pair(guards[0],guards[1]);
                Set(z,4,circle,circle?new[]{guards[0],guards[1]}:new BirdState[0],dt);
                var foragers=g.birds.Where(b=>Forager(b,z)).ToArray();
                bool picnic=g.city.ComboUnlocked(5)&&guard!=null&&foragers.Length>=2&&Pair(guard,foragers[0])&&Pair(guard,foragers[1]);
                Set(z,5,picnic,picnic?new[]{guard,foragers[0],foragers[1]}:new BirdState[0],dt);
                bool truce=g.city.ComboUnlocked(6)&&z==2&&Pair(guard,explorer);
                Set(z,6,truce,new[]{guard,explorer},dt);
                if(circle)foreach(var agent in guards)agent.exposure=Mathf.Max(0,agent.exposure-dt*.025f);
                if(truce){duckCase+=dt*.4f;if(seconds[z,6]>=10&&!truceAwarded){truceAwarded=true;g.story.duckTrust++;g.AddLog("ct.log.truce");}}
                if(g.city.Level(5)>0&&guard!=null)g.threat=Mathf.Max(.02f,g.threat-dt*.002f*g.city.Level(5));
                if(active[z,1]&&!discovered[z])
                {
                    discovery[z]+=dt;float needed=g.story.approach==1?6:8;
                    if(discovery[z]>=needed)
                    {
                        discovered[z]=true;cacheLeft[z]=(g.story.approach==2?12:8)+g.city.BonusCache;caches[z].gameObject.SetActive(true);
                        g.story.intel=Mathf.Min(99,g.story.intel+2);PigeonSound.Coo();g.AddLog("s.log.cache",z);
                    }
                }
                if(active[z,3])g.threat=Mathf.Max(.02f,g.threat-dt*.055f);
                else if(active[z,2])g.threat=Mathf.Max(.02f,g.threat-dt*.009f);
            }
            if(g.threat<=.4f)calmSeconds+=dt;
            int captures=g.birds.Sum(b=>b.captures);
            safeSeconds=captures==previousCaptures?safeSeconds+dt:0;previousCaptures=captures;
            if(g.day==14&&g.birds.Any(b=>b.caught>900)&&duckCase>=10)g.RescueFromStory();
        }
        public bool Covered(int z,BirdState except)
        {
            return g.birds.Any(b=>b!=except&&Scout(b,z,true));
        }
        public float WorkRate(BirdState b){return b.action==1&&(active[b.sector,0]||active[b.sector,2])?1.3f:1;}
        public float ExposureFactor(BirdState b)
        {
            float value=g.story.approach==0?.85f:1;
            if(b.action==1&&active[b.sector,2])value*=.35f;
            if(active[b.sector,3])value*=.65f;
            return value;
        }
        public int ScanBonus(BirdState b){return active[b.sector,1]?1:0;}
        public int Collect(BirdState b,int baseYield)
        {
            int z=b.sector,n=baseYield;
            if(z!=1||g.day==13)n=Mathf.Max(1,n-1);
            if(g.story.approach==0)n=Mathf.Max(1,n-1);
            if(active[z,2])n++;
            if(cacheLeft[z]>0&&Vector3.Distance(b.body.position,CachePoint(z))<3)
            {
                int bonus=Mathf.Min(cacheLeft[z],2+(g.story.approach==2?1:0));
                cacheLeft[z]-=bonus;cacheHarvest[z]+=bonus;n+=bonus;
                if(cacheLeft[z]==0)caches[z].gameObject.SetActive(false);
            }
            harvest[z]+=n;
            if(Covered(z,b))coveredHarvest[z]+=n;
            if(b.exposure<.65f)safeHarvest[z]+=n;
            if(z==2&&g.day==14&&(Covered(z,b)||active[z,2]))duckCase+=n;
            var hungry=g.birds.Where(a=>a!=b&&Available(a,z)&&a.energy<.72f&&Vector3.Distance(a.body.position,b.body.position)<=12).OrderBy(a=>a.energy).FirstOrDefault();
            if(hungry!=null&&n>1)
            {
                hungry.energy=Mathf.Min(1,hungry.energy+(active[z,5]?.2f:.14f));hungry.exposure=Mathf.Max(0,hungry.exposure-.08f);
                sharedMeals++;g.foodSpentToday++;n--;g.AddLog("s.log.share",b.name,hungry.name,active[z,5]?20:14);
            }
            return n;
        }
        public void OnScan(BirdState b)
        {
            if(g.day==14&&b.sector==2&&b.risk<=.35f)duckCase+=1+ScanBonus(b)+g.city.Level(8)*.5f;
        }
        public int CacheCount {get{return discovered.Count(v=>v);}}
        public int Total(int[] values){return values.Sum();}
        public float Time(int combo,int sector=-1)
        {
            if(sector>=0)return seconds[sector,combo];
            return Enumerable.Range(0,3).Sum(z=>seconds[z,combo]);
        }
        public int ActiveCount {get{return Enumerable.Range(0,3).Sum(z=>Enumerable.Range(0,ComboCount).Count(i=>active[z,i]));}}
        public string Partners(int z,int combo){return partners[z,combo]??"";}
        public int SelectedCombo(BirdState b)
        {
            for(int i=ComboCount-1;i>=0;i--)if(active[b.sector,i])return i;return -1;
        }
        public BirdState Attention(int z)
        {
            return g.birds.FirstOrDefault(b=>Explorer(b,z,true)&&(active[z,2]||active[z,3]));
        }
    }
}



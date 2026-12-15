using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public sealed class FieldSite
    {
        public int id,zone,plan=-1;public Vector3 position;public float work,health=1;public bool paid,built;
        public Transform root,model;public float mealAt;
    }
    public sealed class PigeonTechnology
    {
        readonly PigeonGame g;
        public static readonly int[] Days={4,7,10,12,15,8,14,16};
        public static readonly int[] Prices={0,0,0,0,0,100,130,160};
        public readonly List<FieldSite> sites=new List<FieldSite>();
        readonly Dictionary<BirdState,float> cooldown=new Dictionary<BirdState,float>();
        public int materials,constructed,assists;public float builtWork;
        Transform root;float clock;
        public PigeonTechnology(PigeonGame game){g=game;}
        public bool Known(int id){return id>=0&&id<8&&g.day>=Days[id]&&(Prices[id]==0||(g.story.technologies&(1<<id))!=0);}
        public int NewlyAvailable {get{for(int i=0;i<Days.Length;i++)if(Days[i]==g.day&&Prices[i]==0)return i;return -1;}}
        public ActionReadiness CanResearch(int id)
        {
            if(id<0||id>=8)return ActionReadiness.No("t.invalid");
            if(Known(id))return ActionReadiness.No("t.known");
            if(g.day<Days[id])return ActionReadiness.No("t.arrives",Days[id]);
            if(!g.campaignActive||g.finished)return ActionReadiness.No("ct.campaign");
            if(g.running&&!g.paused)return ActionReadiness.No("ct.pauseBuild");
            return g.funds<Prices[id]?ActionReadiness.No("ui.needCredits",g.funds,Prices[id]):ActionReadiness.Yes();
        }
        public bool Research(int id)
        {
            if(!CanResearch(id).allowed)return false;
            int cost=Prices[id];g.funds-=cost;g.story.technologies|=1<<id;g.PersistCity(cost);g.AddLog("t.unlock."+id);PigeonSound.Coo();return true;
        }
        public bool PlanKnown(int plan){return plan==0?Known(0):plan>=1&&plan<=2&&Known(2);}
        public int Cost(int plan){return (plan==0?4:plan==1?5:6)-(Known(5)?1:0);}
        public void Normalize(BirdState b)
        {
            b.construction=Mathf.Clamp01(b.construction);b.combat=Mathf.Clamp01(b.combat);b.support=Mathf.Clamp01(b.support);
            b.buildPlan=Mathf.Clamp(b.buildPlan,0,2);b.buildSite=Mathf.Clamp(b.buildSite,0,9);
        }
        public int Decide(BirdState b,int core)
        {
            float best=Mathf.Max(b.spy,Mathf.Max(b.steal,b.curiosity));int action=core;
            if(Known(0)&&b.construction>best+.01f){best=b.construction;action=4;}
            if(Known(1)&&b.combat>best+.01f){best=b.combat;action=5;}
            if(Known(3)&&b.support>best+.01f)action=6;
            return action;
        }
        bool Available(BirdState b){return b.caught<=0&&b.recall<=0&&b.energy>=.18f&&b.obsession<=0;}
        public bool Fighter(BirdState b){return Known(1)&&Available(b)&&b.action==5;}
        public float AttackCooldown(BirdState b){return (Known(7)?2.1f:3.2f)*(NearPlan(b,2)? .8f:1);}
        public bool AssignSite(BirdState b,int site,int plan)
        {
            if(!Known(0)||site<0||site>=sites.Count||!PlanKnown(plan))return false;
            if(sites[site].built)return false;
            b.buildSite=site+1;b.buildPlan=sites[site].paid?sites[site].plan:plan;g.Select(g.birds.IndexOf(b));g.Sector(sites[site].zone);g.Preset(3);return true;
        }
        public FieldSite AssignedSite(BirdState b)
        {
            return b!=null&&b.buildSite>0&&b.buildSite<=sites.Count?sites[b.buildSite-1]:null;
        }
        public FieldSite NearestSite(BirdState b)
        {
            return sites.Where(s=>s.zone==b.sector&&!s.built).OrderBy(s=>s.paid?0:1).ThenBy(s=>Vector3.Distance(b.body.position,s.position)).FirstOrDefault();
        }
        public void PrepareBuilder(BirdState b)
        {
            var previous=AssignedSite(b);
            if(previous!=null&&(previous.built||previous.zone!=b.sector))b.buildSite=0;
        }
        public bool AssignNearest(BirdState b)
        {
            if(b==null||!Known(0))return false;var next=NearestSite(b);
            return next!=null&&AssignSite(b,next.id,b.buildPlan);
        }
        public FieldSite Job(BirdState b)
        {
            if(b==null||!Known(0))return null;
            if(b.buildSite>0)
            {
                var chosen=AssignedSite(b);return chosen!=null&&chosen.zone==b.sector&&!chosen.built?chosen:null;
            }
            return NearestSite(b);
        }
        FieldSite AcquireJob(BirdState b)
        {
            var site=Job(b);
            // A behavioral order selects exactly one fixed world site, including the journey to it.
            if(site!=null&&b.buildSite==0)b.buildSite=site.id+1;
            return site;
        }
        public bool NearPlan(BirdState b,int plan){return sites.Any(s=>s.built&&s.health>0&&s.plan==plan&&Vector3.Distance(b.body.position,s.position)<7);}
        BirdState Patient(BirdState healer)
        {
            return g.birds.Where(b=>b!=healer&&Available(b)&&b.sector==healer.sector&&(b.energy<.75f||b.exposure>.2f))
                .OrderBy(b=>b.energy-b.exposure*.3f).FirstOrDefault();
        }
        public Transform Enemy(BirdState b)
        {
            var expansion=g.extension!=null&&g.extension.Enabled?g.extension.Targets.Where(t=>PigeonTechnology.Flat(t.position,g.SectorPoint(b.sector))<20).OrderBy(t=>Flat(t.position,b.body.position)).FirstOrDefault():null;
            if(expansion!=null)return expansion;
            IEnumerable<Transform> targets=g.comic.Enabled&&!g.comic.Resolved&&b.sector==g.comic.Sector?g.comic.Targets:Enumerable.Empty<Transform>();
            var encounter=targets.OrderBy(t=>Flat(t.position,b.body.position)).FirstOrDefault();if(encounter!=null)return encounter;
            return g.gulls.Concat(g.rivals).Where(t=>t.gameObject.activeInHierarchy&&!g.city.IsScared(t)&&Vector3.Distance(t.position,g.SectorPoint(b.sector))<16&&Flat(t.position,b.body.position)<8+b.risk*10)
                .OrderBy(t=>Flat(t.position,b.body.position)).FirstOrDefault();
        }
        public static float Flat(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
        public bool Steer(BirdState b)
        {
            if(!Available(b))return false;
            Vector3 p=g.SectorPoint(b.sector);string status="";
            if(b.action==4&&Known(0))
            {
                var job=AcquireJob(b);var assigned=AssignedSite(b);
                if(job!=null){p=job.position;status=job.paid||materials>=Cost(PlanKnown(b.buildPlan)?b.buildPlan:0)?Flat(b.body.position,p)<1.8f?"t.action.build":"t.action.buildMove":"t.action.materials";b.activity=BirdActivity.Building;}
                else {p=b.body.position;status=assigned!=null&&assigned.built?"t.action.done":"t.action.noSite";b.activity=BirdActivity.Waiting;}
            }
            else if(Fighter(b))
            {
                var enemy=Enemy(b);
                if(enemy!=null){p=enemy.position;status=Flat(b.body.position,p)<2.2f?"j.action.peck":"j.action.chase";}
                else {if(g.comic.Enabled&&!g.comic.Resolved&&b.sector==g.comic.Sector)p=g.comic.Focus;status="t.action.patrol";}
                b.activity=enemy!=null&&Flat(b.body.position,p)<2.2f?BirdActivity.Brawling:BirdActivity.Pursuing;
            }
            else if(b.action==6&&Known(3))
            {
                var patient=Patient(b);var repair=sites.FirstOrDefault(s=>s.zone==b.sector&&s.built&&s.health<.8f);
                if(patient!=null){p=patient.body.position;status="t.action.help";}
                else if(repair!=null&&materials>0){p=repair.position;status="t.action.repair";}
                else status="t.action.waitHelp";
                b.activity=BirdActivity.Helping;
            }
            else return false;
            b.destination=new Vector3(p.x,.12f,p.z);b.focus=p+Vector3.up*.7f;b.status=status;return true;
        }
        // Painted sites: a row on the south-west lawn, the north edge of the café square, and the lawn east of the pond.
        static readonly Vector3[] SitePlaces={
            new Vector3(-12.2f,0,-6.9f),new Vector3(-9.65f,0,-6.9f),new Vector3(-7.1f,0,-6.9f),
            new Vector3(5,0,4.6f),new Vector3(8.6f,0,4.6f),new Vector3(12.2f,0,4.6f),
            new Vector3(1.5f,0,3),new Vector3(1.5f,0,5.2f),new Vector3(1.5f,0,7.4f)};
        public void Reset()
        {
            if(root!=null){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}
            sites.Clear();cooldown.Clear();clock=0;constructed=0;assists=0;builtWork=0;materials=Known(0)?12+g.city.Level(3)*2:0;
            if(!Known(0))return;
            root=PigeonWorld.Group("FIELD CONSTRUCTIONS",g.dynamicRoot,Vector3.zero).transform;
            for(int z=0;z<3;z++)for(int i=0;i<3;i++)
            {
                var pos=SitePlaces[z*3+i];
                var s=new FieldSite{id=sites.Count,zone=z,position=pos};s.root=PigeonWorld.Group("Construction site "+(s.id+1),root,pos).transform;sites.Add(s);
                // Empty sites are paint on the ground, never upright supports resembling completed perches.
                for(int x=-1;x<=1;x+=2)for(int cornerZ=-1;cornerZ<=1;cornerZ+=2)
                {
                    PigeonWorld.Part("Painted site corner",s.root,new Vector3(x*.79f,.14f,cornerZ*.7f),new Vector3(.32f,.008f,.055f),"A9BDB0");
                    PigeonWorld.Part("Painted site corner",s.root,new Vector3(x*.92f,.14f,cornerZ*.57f),new Vector3(.055f,.008f,.32f),"A9BDB0");
                }
            }
            if(NewlyAvailable>=0&&Prices[NewlyAvailable]==0&&g.campaignActive)g.AddLog("t.unlock."+NewlyAvailable);
        }
        void Model(FieldSite s)
        {
            if(s.model!=null){s.model.gameObject.SetActive(false);UnityEngine.Object.Destroy(s.model.gameObject);}
            s.model=PigeonWorld.Group(s.built?"Completed field installation":"Scaffolding",s.root,Vector3.zero).transform;
            var t=s.model;string wood=s.built?"B68E62":"D6BE8C";
            for(int a=-1;a<=1;a+=2)PigeonWorld.Part("Pillar",t,new Vector3(a*.6f,.6f,0),new Vector3(.14f,1.1f,.14f),wood);
            if(!s.built)return;
            if(s.plan==0)
            {
                PigeonWorld.Part("Roost canopy",t,new Vector3(0,1.35f,0),new Vector3(2,.15f,1.7f),"8DAA8C");
                PigeonWorld.Part("Resting perch",t,new Vector3(0,.8f,0),new Vector3(1.6f,.12f,.18f),wood);
            }
            else if(s.plan==1)
            {
                PigeonWorld.Part("Canteen",t,new Vector3(0,.65f,0),new Vector3(1.7f,.2f,1),wood);
                PigeonWorld.Part("Food bowl",t,new Vector3(0,.85f,0),new Vector3(.8f,.15f,.65f),"E3BD73",PrimitiveType.Cylinder);
                PigeonWorld.Part("Canteen roof",t,new Vector3(0,1.4f,0),new Vector3(2,.12f,1.6f),"C6A278");
            }
            else
            {
                PigeonWorld.Part("Lookout platform",t,new Vector3(0,1.3f,0),new Vector3(1.7f,.18f,1.3f),wood);
                PigeonWorld.Part("Lookout flag",t,new Vector3(.6f,1.9f,0),new Vector3(.12f,1.2f,.12f),"ADCFAB");
                PigeonWorld.Part("Lookout pennant",t,new Vector3(.8f,2.2f,0),new Vector3(.5f,.3f,.08f),"E3BD73");
            }
        }
        public float Metric(TaskKind kind,int plan,int zone=-1){return kind==TaskKind.Construct?sites.Count(s=>s.built&&(plan<0||s.plan==plan)&&(zone<0||s.zone==zone)):kind==TaskKind.Assist?assists:0;}
        public void Salvage(){if(Known(2))materials=Mathf.Min(30,materials+1);}
        public void Tick(float dt)
        {
            if(!g.running||g.InputBlocked||dt<=0)return;clock+=dt;
            foreach(var b in g.birds)
            {
                if(!Available(b)||g.extension!=null&&g.extension.Controls(b))continue;float ready;cooldown.TryGetValue(b,out ready);
                if(b.action==4&&Known(0))
                {
                    var s=AcquireJob(b);if(s==null||Flat(b.body.position,s.position)>1.8f)continue;
                    if(!s.paid)
                    {
                        int plan=PlanKnown(b.buildPlan)?b.buildPlan:0,cost=Cost(plan);if(materials<cost)continue;
                        materials-=cost;s.paid=true;s.plan=plan;Model(s);
                    }
                    bool survey=g.birds.Any(a=>a!=b&&Available(a)&&a.action==0&&a.sector==b.sector&&Flat(a.body.position,s.position)<7);
                    bool teamwork=Known(4)&&g.birds.Any(a=>a!=b&&Available(a)&&a.action==6&&Flat(a.body.position,s.position)<7);
                    float work=dt*(.6f+b.construction)*(Known(5)?1.4f:1)*(survey?1.3f:1)*(teamwork?1.4f:1);
                    s.work+=work;builtWork+=work;b.energy=Mathf.Max(.08f,b.energy-dt*.002f);
                    if(s.work>=12){s.built=true;constructed++;Model(s);g.AddLog("t.log.built",s.id+1);b.resultKey="t.result.built";b.resultTime=4;PigeonSound.Success();}
                }
                else if(Fighter(b)&&clock>=ready)
                {
                    var enemy=Enemy(b);if(enemy==null||g.comic.Targetable(enemy)||Flat(b.body.position,enemy.position)>2.2f)continue;
                    g.city.Scare(enemy,Known(7)?9:6);cooldown[b]=clock+AttackCooldown(b);g.threat=Mathf.Max(.02f,g.threat-.05f);
                    b.energy=Mathf.Max(.08f,b.energy-.025f);b.exposure=Mathf.Clamp01(b.exposure+.025f);b.resultKey="j.result.hit";b.resultTime=3;PigeonSound.Impact();
                }
                else if(b.action==6&&Known(3)&&clock>=ready)
                {
                    var patient=Patient(b);
                    if(patient!=null&&Flat(b.body.position,patient.body.position)<2.5f&&b.energy>.3f)
                    {
                        bool meal=g.stock>0;if(meal){g.stock--;g.foodSpentToday++;}
                        b.energy=Mathf.Max(.18f,b.energy-(meal?.04f:.08f));patient.energy=Mathf.Min(1,patient.energy+(Known(6)?.24f:meal?.2f:.12f));patient.exposure=Mathf.Max(0,patient.exposure-.12f);
                        cooldown[b]=clock+10;assists++;g.AddLog("t.log.help",b.name,patient.name);b.resultKey="t.result.help";b.resultTime=3;PigeonSound.Coo();
                    }
                    else if(patient==null&&materials>0)
                    {
                        var s=sites.FirstOrDefault(a=>a.zone==b.sector&&a.built&&a.health<.8f&&Flat(a.position,b.body.position)<2.5f);
                        if(s!=null){materials--;s.health=Mathf.Min(1,s.health+.35f);s.model.gameObject.SetActive(true);cooldown[b]=clock+8;g.AddLog("t.log.repair",s.id+1);}
                    }
                }
            }
            foreach(var s in sites.Where(a=>a.built&&a.health>0))
            {
                bool danger=g.threat>.65f&&g.gulls.Any(e=>e.gameObject.activeInHierarchy&&!g.city.IsScared(e)&&Flat(e.position,s.position)<9);
                s.health=Mathf.Max(0,s.health-(danger?dt*.003f:0));
                if(s.health<=0){s.model.gameObject.SetActive(false);g.AddLog("t.log.broken",s.id+1);continue;}
                var nearby=g.birds.Where(b=>Available(b)&&Flat(b.body.position,s.position)<7).ToArray();
                if(s.plan==0)foreach(var b in nearby){b.exposure=Mathf.Max(0,b.exposure-dt*.018f);b.energy=Mathf.Min(1,b.energy+dt*.003f);}
                if(s.plan==1&&clock>=s.mealAt&&g.stock>0)
                {
                    var hungry=nearby.OrderBy(b=>b.energy).FirstOrDefault(b=>b.energy<.8f);
                    if(hungry!=null){g.stock--;g.foodSpentToday++;hungry.energy=Mathf.Min(1,hungry.energy+.12f);s.mealAt=clock+10;}
                }
            }
        }
    }
}

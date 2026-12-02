#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
namespace BigPigeon
{
    public static class TechnologyValidation
    {
        static readonly System.Reflection.BindingFlags Flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        static void Fresh(PigeonGame g,int day)
        {
            g.NewCampaign();g.help=false;g.day=day;typeof(PigeonGame).GetMethod("ResetDay",Flags).Invoke(g,null);g.Launch();
            foreach(var b in g.birds){b.action=3;b.energy=1;b.decision=1000;b.destination=b.body.position;}
        }
        static BirdState Role(PigeonGame g,int i,int preset,int z,Vector3 p)
        {
            g.Select(i);g.Preset(preset);var b=g.birds[i];b.action=preset<3?preset:preset+1;b.sector=z;b.body.position=p;b.destination=p;b.energy=1;b.decision=100;return b;
        }
        static FieldSite Build(PigeonGame g,int plan)
        {
            var site=g.tech.sites[0];var b=Role(g,0,3,0,site.position);b.buildPlan=plan;g.tech.Tick(10);return site;
        }
        public static string Run()
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Play mode required");
            bool previous=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string production=PlayerPrefs.GetString(PigeonGame.SaveKey,""),productionOptions=PlayerPrefs.GetString("BigPigeon.Options.v2","");
            string save=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),options=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hasSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hasOptions=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            int count=0;var report=new StringBuilder("# Technologies v0.8\n\n");
            Action<bool,string> check=(ok,label)=>{count++;report.AppendLine((ok?"PASS":"FAIL")+" / "+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current=new AgencyOptions{tutorial=false,daySeconds=240,reduceMotion=true,master=0};
                Fresh(g,1);check(!g.tech.Known(0)&&!g.tech.Known(1)&&!g.tech.Known(3)&&g.tech.sites.Count==0,"day one retains only the original behaviors");
                var b=g.birds[0];b.construction=1;b.combat=1;b.support=1;check(g.tech.Decide(b,0)==0,"locked priorities cannot activate through raw saved values");
                Fresh(g,4);check(g.tech.Known(0)&&!g.tech.Known(1)&&g.tech.sites.Count==9&&g.tech.materials==12,"day four unlocks construction, nine sites and a finite daily budget");
                var site=g.tech.sites[0];b=Role(g,0,3,0,site.position+Vector3.left*20);g.tech.Tick(3);
                check(site.work==0&&!site.paid,"distant builder cannot progress a site or spend its budget");
                b.body.position=site.position;int money=g.funds;g.tech.Tick(1);float one=site.work;
                check(site.paid&&g.tech.materials==8&&one>0&&!site.built&&g.funds==money,"first physical contribution spends materials exactly once and creates scaffolding");
                Role(g,1,3,0,site.position);g.tech.Tick(1);check(site.work-one>one*1.9f&&g.tech.materials==8,"two colocated builders combine real work without double charging");
                g.tech.Tick(5);check(site.built&&g.tech.constructed==1&&site.model.gameObject.activeSelf,"completed work creates a physical field installation");
                check(g.tech.Metric(TaskKind.Construct,0,0)==1&&g.tech.Metric(TaskKind.Construct,0,1)==0,"construction mission validates the actual plan and district");
                b.action=3;b.energy=.5f;b.exposure=.5f;float energy=b.energy,exposure=b.exposure;g.tech.Tick(1);
                check(b.energy>energy&&b.exposure<exposure,"built roost changes nearby energy and exposure");
                check(!g.tech.AssignSite(b,0,0),"completed sites cannot be assigned and charged again");
                b.buildSite=1;g.Select(0);g.Sector(1);check(b.buildSite==0,"changing district releases an incompatible explicit construction assignment");
                Fresh(g,4);b=Role(g,0,3,0,g.tech.sites[0].position);g.tech.materials=0;g.tech.Tick(20);
                check(!g.tech.sites[0].built&&g.tech.sites[0].work==0,"insufficient resources cannot create buildings");
                bool same=true;for(int i=0;i<=10;i++){b.risk=i/10f;if(g.tech.Decide(b,2)!=4)same=false;}check(same,"risk changes execution without changing a dominant Construction goal");
                check(!g.tech.PlanKnown(1)&&!g.tech.Research(5),"advanced blueprints and early paid research remain locked");
                Fresh(g,8);check(g.tech.NewlyAvailable<0,"optional research is not falsely announced as already unlocked");g.funds=90;g.paused=true;check(!g.tech.Research(5),"research cannot overdraw the agency budget");
                g.funds=240;int checkpointStock=g.ReadSave().stock;g.stock+=15;g.todayFries=15;
                check(g.tech.Research(5)&&g.funds==140&&g.tech.Known(5)&&g.tech.Cost(0)==3,"paid prefabrication charges its exact price and changes construction costs");
                check(g.ReadSave().story.technologies==(1<<5)&&g.ReadSave().stock==checkpointStock,"research persists without banking the current day's harvest");
                check(!g.tech.Research(5)&&g.funds==140,"a known technology cannot be bought twice");
                Fresh(g,10);check(g.tech.PlanKnown(1)&&g.tech.PlanKnown(2),"recycling unlocks both additional construction plans");
                int material=g.tech.materials;g.tech.Salvage();check(g.tech.materials==material+1,"a harvest can supply one actual building material");
                for(int i=0;i<40;i++)g.tech.Salvage();check(g.tech.materials==30,"recovered material storage is capped");
                Fresh(g,10);site=Build(g,1);check(site.built&&site.plan==1&&g.tech.materials==7,"canteen uses its own blueprint and five materials");
                b=g.birds[0];b.action=3;b.energy=.4f;int stock=g.stock;g.tech.Tick(1);
                check(g.stock==stock-1&&b.energy>.5f,"canteen food is taken from real stock and restores energy");
                stock=g.stock;g.tech.Tick(.1f);check(g.stock==stock,"canteen cooldown prevents repeated meals every frame");
                Fresh(g,10);site=Build(g,2);b=Role(g,0,0,0,site.position);int intel=g.story.intel;g.campaign.Scan(b);
                check(g.tech.NearPlan(b,2)&&g.story.intel-intel>=2,"lookout adds real intelligence to a nearby scout's scan");
                Fresh(g,10);site=g.tech.sites[0];b=Role(g,0,3,0,site.position);g.tech.Tick(1);
                check(g.tech.AssignSite(b,0,1)&&b.buildPlan==0&&g.tech.materials==8,"joining an existing scaffold retains its paid blueprint instead of pretending to change it");
                Fresh(g,11);check(!g.tech.Known(3),"Assistance is still unavailable before its introduction");
                Fresh(g,12);b=Role(g,0,5,0,g.SectorPoint(0));var patient=g.birds[1];patient.energy=.4f;patient.sector=0;patient.body.position=b.body.position+Vector3.right*12;
                g.tech.Tick(1);check(g.tech.assists==0,"helpers cannot heal remote partners");
                patient.body.position=b.body.position+Vector3.right;stock=g.stock;g.tech.Tick(1);
                check(g.tech.assists==1&&patient.energy>=.59f&&g.stock==stock-1&&b.energy<1,"physical assistance spends food and helper energy to restore a partner");
                energy=patient.energy;g.tech.Tick(.1f);check(patient.energy==energy,"assistance has a real cooldown");
                b.recall=9;g.tech.Tick(11);check(g.tech.assists==1,"recalled helpers cannot keep assisting");
                Fresh(g,12);site=Build(g,0);foreach(var bird in g.birds)bird.energy=1;site.health=0;site.model.gameObject.SetActive(false);
                b=Role(g,0,5,0,site.position);material=g.tech.materials;g.tech.Tick(1);
                check(site.health>0&&site.model.gameObject.activeSelf&&g.tech.materials==material-1,"helper repairs and visibly restores a broken installation using one material");
                Fresh(g,15);site=g.tech.sites[0];Role(g,0,3,0,site.position);Role(g,1,5,0,site.position);Role(g,2,0,0,site.position);g.tech.Tick(1);
                check(site.work>2.8f,"late technology combines scout surveying and nearby helper coordination");
                g.paused=true;float work=site.work;material=g.tech.materials;g.Step(20);g.tech.Tick(20);
                check(site.work==work&&g.tech.materials==material,"pause freezes construction, repairs and resource costs");
                Fresh(g,7);b=Role(g,0,4,0,g.SectorPoint(0));b.risk=0;
                foreach(var t in g.gulls.Concat(g.rivals))t.gameObject.SetActive(false);var rival=g.rivals[0];rival.gameObject.SetActive(true);rival.position=b.body.position+Vector3.right;
                check(g.tech.Fighter(b)&&g.tech.Enemy(b)==rival,"Combat is a distinct role and can select a nearby rival even at zero risk");
                g.tech.Tick(1);check(g.city.IsScared(rival),"explicit combat actually repels a generic enemy");
                g.NewCampaign();g.help=false;check(!g.tech.Known(0)&&g.tech.sites.Count==0&&g.story.technologies==0,"new campaign clears field installations and researched technologies");
                check(PlayerPrefs.GetString(PigeonGame.SaveKey,"")==production&&PlayerPrefs.GetString("BigPigeon.Options.v2","")==productionOptions,"all technology tests preserve actual player preferences");
                report.AppendLine("\n"+count+" checks passed.");
            }
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/TechnologyValidation-v0.8.md",report.ToString());
                if(hasSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,save);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hasOptions)PlayerPrefs.SetString(PigeonOptions.ActiveKey,options);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);g.ReturnToMenu();PigeonGame.ValidationMode=previous;
            }
            return report.ToString();
        }
    }
}
#endif

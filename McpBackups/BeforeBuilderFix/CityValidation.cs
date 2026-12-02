#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEngine;
namespace BigPigeon
{
    public static class CityValidation
    {
        static readonly System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        static void Fresh(PigeonGame g){g.NewCampaign();g.help=false;g.funds=100000;}
        static void Place(PigeonGame g,int i,int role,int z,float risk=.25f)
        {
            g.Select(i);g.Preset(role);g.Sector(z);var b=g.birds[i];b.risk=risk;b.action=role;b.caught=0;b.recall=0;b.energy=1;b.body.position=g.SectorPoint(z)+new Vector3(i*.3f,.12f,0);b.destination=b.body.position;b.decision=100;
        }
        public static string Run()
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Enter Play mode.");
            bool priorMode=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string save=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),prefs=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hadSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hadPrefs=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            var report=new StringBuilder("# Interactive city validation v0.6\n\n");int checks=0;
            Action<bool,string> check=(ok,label)=>{checks++;report.AppendLine((ok?"PASS":"FAIL")+" / "+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current.master=0;Fresh(g);
                check(g.city.Level(0)==1&&g.city.Level(10)==0,"new campaign starts with HQ and locked armory");
                check(!g.city.Equip(g.birds[0],5)&&g.birds[0].weapon==0,"locked weapon cannot be equipped");
                g.funds=0;check(!g.city.Upgrade(1)&&g.birds.Count==3,"unaffordable recruitment cannot spend or add agents");
                g.funds=100000;check(!g.city.Upgrade(10)&&g.city.CanUpgrade(10).key=="ct.requires","armory requires its building chain");
                int upgrades=0;
                for(int id=0;id<12;id++)while(g.city.Level(id)<CitySystem.Max[id])
                {
                    int money=g.funds,cost=g.city.Cost(id);check(g.city.Upgrade(id)&&g.funds==money-cost,"building "+id+" charges its exact displayed price");upgrades++;
                }
                check(upgrades==25&&g.birds.Count==5&&g.lens==2&&g.bunker==2,"twelve buildings offer twenty-five permanent upgrades");
                check(!g.city.Upgrade(1)&&!g.city.Upgrade(0),"max levels cannot be bought again");
                check(GameObject.Find("CITY 10")!=null&&g.city.SalePrice==6&&Mathf.Abs(g.city.RestBonus-1.4f)<.001f,"buildings appear physically and change actual economy and recovery");
                check(g.city.CooperationRange==16&&Enumerable.Range(1,6).All(g.city.GearUnlocked),"academy and all six equipment unlocks apply");
                check(g.city.Equip(g.birds[0],1)&&g.city.Equip(g.birds[0],5)&&g.birds[0].utility==1&&g.birds[0].weapon==5&&g.birds[0].equipment.Find("PISTOL")!=null,"two equipment slots and visible pistol mount work");
                var stored=g.ReadSave();check(stored.city.levels[10]==2&&stored.birds[0].weapon==5,"city and loadout persist in checkpoint");
                Fresh(g);int initialStock=g.ReadSave().stock;g.Launch();g.OpenCity();g.stock+=9;g.todayFries+=9;int start=g.ReadSave().funds,costLens=g.city.Cost(2);
                check(g.city.Upgrade(2),"city pauses live play and allows planning purchases");
                stored=g.ReadSave();check(stored.funds==start-costLens&&stored.stock==initialStock&&stored.city.levels[2]==1,"live purchase patches durable progress without banking current-day food");
                float clock=g.elapsed;g.Step(3);check(g.elapsed==clock,"city planning freezes simulation");g.CloseCity();check(!g.paused&&!g.upgrades,"closing planning restores previous running state");
                Fresh(g);g.city.Upgrade(3);g.city.Equip(g.birds[0],2);Place(g,0,0,1);g.birds[0].energy=.4f;g.stock=1;g.Launch();g.city.Tick(.1f);
                check(g.stock==0&&g.foodSpentToday==1&&Mathf.Abs(g.birds[0].energy-.52f)<.001f,"seed dispenser spends real food and restores twelve energy");
                float energy=g.birds[0].energy;g.city.Tick(20);check(g.birds[0].energy==energy,"empty seed dispenser creates no free food");
                g.city.Equip(g.birds[0],1);g.birds[0].utilityCooldown=0;g.birds[0].exposure=.7f;g.city.Tick(.1f);
                check(Mathf.Abs(g.birds[0].exposure-.48f)<.001f&&g.birds[0].utilityCooldown==18,"vest reacts automatically at its threshold");
                g.city.Clear(g.birds[0],false);g.city.Equip(g.birds[0],1);check(g.birds[0].utilityCooldown==18,"unequipping cannot reset cooldown");
                g.paused=true;g.city.Upgrade(4);g.city.Upgrade(4);g.paused=false;g.city.Equip(g.birds[0],4);g.birds[0].utilityCooldown=0;g.birds[0].energy=.3f;g.city.Tick(.1f);
                check(Mathf.Abs(g.birds[0].energy-.52f)<.001f&&g.birds[0].utilityCooldown==25,"medical kit heals automatically and uses its own cooldown");
                Fresh(g);g.city.Upgrade(0);g.city.Upgrade(3);g.city.Upgrade(10);g.city.Equip(g.birds[0],5);g.day=6;
                typeof(PigeonGame).GetMethod("ResetDay",flags).Invoke(g,null);Place(g,0,0,0);g.Launch();
                foreach(var enemy in g.gulls.Concat(g.rivals))enemy.gameObject.SetActive(false);
                var target=g.gulls[0];target.gameObject.SetActive(true);target.position=g.birds[0].body.position+new Vector3(0,4,3);
                g.threat=.4f;g.city.Tick(.1f);check(g.birds[0].shots==0,"pistol does not fire without need");
                g.threat=.7f;g.city.Tick(.1f);var actor=g.birds[0];
                check(actor.shots==1&&actor.weaponCooldown==8&&actor.tracer.enabled&&actor.action==0,"pistol fires automatically, shows a tracer and preserves the scout role");
                check(actor.energy<1&&actor.exposure>=.08f&&g.threat<.7f&&Vector3.Distance(g.city.EnemyPosition(target,target.position),target.position)>5,"shot repels an enemy, lowers threat and pays energy/noise costs");
                g.city.Tick(.1f);check(actor.shots==1,"weapon cooldown prevents repeated instant fire");
                actor.caught=4;g.city.Tick(10);check(actor.shots==1,"captured agents cannot fire");
                actor.caught=0;actor.recall=3;g.city.Tick(1);check(actor.shots==1,"returning agents cannot fire");
                actor.recall=0;actor.energy=.2f;g.city.Tick(1);check(actor.shots==1,"exhausted agents cannot fire");
                actor.energy=1;actor.exposure=.8f;g.city.Tick(1);check(actor.shots==1,"overexposed agents hold fire");
                actor.exposure=0;target.gameObject.SetActive(false);g.humans[0].position=actor.body.position+Vector3.forward;
                g.city.Tick(1);check(actor.shots==1,"human evidence targets are not weapon targets");
                Fresh(g);Place(g,0,0,1);Place(g,1,0,1);g.synergies.Tick(1);
                check(!g.synergies.active[1,4],"special cooperation is locked before its building");
                g.city.Upgrade(2);g.city.Upgrade(5);g.birds[0].exposure=.5f;g.birds[1].exposure=.5f;g.synergies.Tick(2);
                check(g.synergies.active[1,4]&&g.birds[0].exposure<.5f,"watchtower unlocks exposure-reducing scout cooperation");
                g.city.Upgrade(9);Place(g,0,0,1);Place(g,1,1,1);Place(g,2,1,1);g.synergies.Tick(.1f);g.birds[0].energy=.5f;
                g.synergies.Collect(g.birds[1],2);check(g.synergies.active[1,5]&&Mathf.Abs(g.birds[0].energy-.7f)<.001f,"garden unlocks stronger shared meals");
                g.city.Upgrade(8);Place(g,0,0,2);Place(g,1,2,2);g.birds[2].caught=12;int trust=g.story.duckTrust;g.synergies.Tick(10);
                check(g.synergies.active[2,6]&&g.story.duckTrust==trust+1,"embassy unlocks the pond truce and real trust");
                foreach(bool wide in new[]{false,true})for(int z=0;z<3;z++)
                {
                    Rect r=new Rect(140,207,854,620);check(CityMapProjection.PickSector(r,CityMapProjection.Project(r,g.SectorPoint(z),wide),wide)==z,"map "+wide+" district "+z+" maps to its real sector");
                }
                report.AppendLine("\n"+checks+" checks passed.");
            }
            catch(Exception e){report.AppendLine("FAILED / "+e.Message);throw;}
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/CityValidation-v0.6.md",report.ToString());
                if(hadSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,save);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hadPrefs)PlayerPrefs.SetString(PigeonOptions.ActiveKey,prefs);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);PigeonGame.ValidationMode=priorMode;g.ReturnToMenu();
            }
            return report.ToString();
        }
    }
}
#endif


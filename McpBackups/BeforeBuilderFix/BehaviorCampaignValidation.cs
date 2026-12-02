#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;
namespace BigPigeon
{
    public static class BehaviorCampaignValidation
    {
        static readonly System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        static void Reset(PigeonGame g,int day)
        {
            g.NewCampaign();g.help=false;g.day=day;
            typeof(PigeonGame).GetMethod("ResetDay",flags).Invoke(g,null);g.Launch();g.opsOpen=false;
        }
        static void Place(PigeonGame g,int i,int role,int sector,float risk)
        {
            var b=g.birds[i];g.Select(i);g.Preset(role);g.Sector(sector);b.risk=risk;b.energy=1;b.caught=0;b.recall=0;
            b.action=role;b.body.position=g.SectorPoint(sector)+new Vector3(i*.4f,.12f,0);b.destination=b.body.position;b.decision=100;
        }
        public static string Run(int cameraMode=0)
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Enter Play mode first.");
            bool priorMode=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string saved=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),prefs=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hadSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hadOptions=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            var report=new StringBuilder("# Behavior campaign validation v0.9\n\n");int checks=0;
            Action<bool,string> check=(ok,label)=>{checks++;report.AppendLine((ok?"PASS":"FAIL")+" / "+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current=new AgencyOptions{tutorial=false,daySeconds=240,reduceMotion=true,cameraMode=cameraMode,master=0};
                foreach(var row in L.Entries)
                {
                    check(row.Value.Length==3&&row.Value.All(t=>!string.IsNullOrWhiteSpace(t)),"translations / "+row.Key);
                    string[] sig=row.Value.Select(v=>string.Join(",",Regex.Matches(v,@"\{(\d+)[^}]*\}").Cast<Match>().Select(m=>m.Groups[1].Value).OrderBy(s=>s))).ToArray();
                    if(sig.Any(s=>s!=sig[0]))throw new Exception("Placeholders: "+row.Key);
                }
                check(!Enum.GetNames(typeof(TaskKind)).Any(n=>new[]{"Relay","Jam","Transmit","Prepare","Sabotage","Recharge"}.Contains(n)),"equipment mission mechanics removed");
                check(typeof(SeagullStory).GetField("kits")==null&&typeof(SeagullStory).GetField("charges")==null&&typeof(SeagullStory).GetField("relayMask")==null,"equipment removed from campaign state");
                Reset(g,3);Place(g,0,0,1,.25f);Place(g,1,1,1,.4f);g.birds[2].caught=12;
                g.synergies.Tick(.1f);check(g.synergies.active[1,0],"distinct nearby scout and forager activate cover");
                g.birds[1].body.position+=Vector3.right*30;g.synergies.Tick(.1f);check(!g.synergies.active[1,0],"slider values cannot cover a distant agent");
                Place(g,1,1,2,.4f);g.birds[1].body.position=g.birds[0].body.position;g.synergies.Tick(.1f);check(!g.synergies.active[1,0],"assignment mismatch prevents cooperation");
                Reset(g,4);Place(g,0,0,0,.25f);Place(g,1,2,0,.35f);g.birds[2].caught=12;
                g.synergies.Tick(7);check(!g.synergies.discovered[0],"cache requires sustained cooperation");
                g.synergies.Tick(1);check(g.synergies.discovered[0]&&g.synergies.caches[0].gameObject.activeSelf&&g.synergies.cacheLeft[0]==8,"cooperation reveals a finite physical food cache");
                Place(g,1,1,0,.4f);g.birds[1].body.position=g.synergies.CachePoint(0);
                int delivered=g.synergies.Collect(g.birds[1],2);check(delivered>=3&&g.synergies.cacheLeft[0]==6&&g.synergies.cacheHarvest[0]==2,"foraging consumes actual cache stock and gives bonus fries");
                Reset(g,5);Place(g,0,2,1,.7f);Place(g,1,1,1,.4f);g.birds[2].caught=12;g.synergies.Tick(.1f);
                check(g.synergies.active[1,2]&&g.synergies.Attention(1)==g.birds[0],"daring explorer diverts attention from a cautious forager");
                check(g.synergies.ExposureFactor(g.birds[1])<.5f&&g.synergies.WorkRate(g.birds[1])>1,"distraction changes exposure and work speed");
                Reset(g,6);Place(g,0,0,0,.25f);Place(g,1,2,0,.7f);Place(g,2,2,0,.7f);g.threat=.8f;
                g.synergies.Tick(2);check(g.synergies.active[0,3]&&g.threat<.7f,"two daring explorers and a cautious scout reduce gull threat");
                g.Select(0);float threat=g.threat;g.Recall();g.synergies.Tick(1);check(!g.synergies.active[0,3]&&g.threat==threat,"recalling the scout immediately ends flock control");
                Reset(g,16);Place(g,0,1,1,.4f);Place(g,1,0,1,.25f);g.birds[1].energy=.5f;g.birds[2].caught=12;
                int foodSpent=g.foodSpentToday;int n=g.synergies.Collect(g.birds[0],2);
                check(n==1&&g.synergies.sharedMeals==1&&Mathf.Abs(g.birds[1].energy-.64f)<.001f&&g.foodSpentToday==foodSpent+1,"sharing trades one fry for fourteen partner energy points");
                for(int goal=0;goal<3;goal++)
                {
                    float[] x={goal==0?1:0,goal==1?1:0,goal==2?1:0,0,.7f,.8f,.4f,1,0,.8f,0};
                    bool same=true;for(int r=0;r<=10;r++){x[3]=r/10f;if(g.policy.DecideIntent(x)!=goal)same=false;}
                    check(same,"risk never changes strongly ordered role "+goal);
                }
                Reset(g,11);check(g.campaign.Parallel,"problems become parallel after the six lessons");
                g.campaign.FocusTask(0);Assign(g,0,1,1,.4f);Assign(g,1,0,1,.25f);Assign(g,2,2,1,.35f);
                for(int i=0;i<250;i++)g.Step(.1f);
                check(g.synergies.harvest.Sum()>0&&g.campaign.Value(1)>0,"unfocused goals still progress in parallel");
                g.paused=true;float t=g.elapsed,synergy=g.synergies.Time(0);g.Step(5);
                check(g.elapsed==t&&g.synergies.Time(0)==synergy,"pause freezes behavior effects and mission timers");g.paused=false;
                Reset(g,8);int bank=g.funds,stock=g.stock;check(g.campaign.Choose(1)&&g.funds==bank&&g.stock==stock&&!g.Success,"choosing a plan costs no consumable and cannot auto-win");
                check(g.story.approach==1&&g.campaign.tasks.Any(task=>task.kind==TaskKind.Discover),"plan changes actual behavior modifiers and problems");
                g.story.discoveredCombos=15;g.EndDay();check(g.ReadSave()!=null&&g.ReadSave().story.discoveredCombos==15&&g.ReadSave().story.approach==1,"learned combinations and plan persist in checkpoints");
                check(PigeonSound.EatingVariants==4&&PigeonSound.CooVariants==4&&PigeonSound.HasAlert&&PigeonSound.ReactionVariants==4,"all nine recordings and reaction variants loaded");
                check(Resources.Load<AudioClip>("PigeonAudio/SFX/Thud")!=null&&Resources.Load<AudioClip>("PigeonAudio/SFX/Laugh")!=null,"impact and laugh effects loaded");
                check(PigeonMusic.TrackCount==6,"all six background music tracks loaded");
                foreach(string guid in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/BigPigeon/Resources/PigeonAudio/Music"}))
                {
                    var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                    check(importer.defaultSampleSettings.loadType==AudioClipLoadType.Streaming,"music streams: "+System.IO.Path.GetFileNameWithoutExtension(importer.assetPath));
                }
                g.NewCampaign();g.help=false;
                for(int day=1;day<=PigeonGame.LastDay;day++)
                {
                    if(day>1)g.NextDay();g.help=false;g.Launch();g.opsOpen=false;
                    for(int tick=0;tick<4100&&g.running&&!g.Success;tick++){Solve(g);g.Step(.1f);}
                    check(g.Success,"day "+day.ToString("00")+" solved through behaviors / "+g.elapsed.ToString("F1")+"s / "+g.synergies.harvest.Sum()+" fries / "+g.birds.Sum(b=>b.captures)+" captures");
                    int before=g.funds;g.EndDay();check(g.funds==before+g.ReportReward+g.ReportSales-g.ReportCost,"day "+day+" economic settlement remains consistent");
                }
                check(g.finished&&!g.Defeat&&g.story.ending>=1,"full campaign reaches an earned ending");
                foreach(int route in new[]{1,2})
                {
                    Reset(g,20);g.campaign.Choose(route);
                    for(int tick=0;tick<4100&&g.running&&!g.Success;tick++){Solve(g);g.Step(.1f);}
                    check(g.Success&&g.story.ending==(route==1?3:4),"alternative finale "+route+" requires and completes different behavior goals");
                }
                report.AppendLine("\n"+checks+" checks passed. Simulated movement, neural intent, real cooperation, photos, resource accounting, sound assets and both camera modes; no player binary exported.");
            }
            catch(Exception e){report.AppendLine("\nFAILED: "+e.Message);throw;}
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/BehaviorValidation-v0.9-"+cameraMode+".md",report.ToString());
                if(hadSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,saved);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hadOptions)PlayerPrefs.SetString(PigeonOptions.ActiveKey,prefs);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);PigeonGame.ValidationMode=priorMode;g.ReturnToMenu();
            }
            return report.ToString();
        }
        static void Assign(PigeonGame g,int slot,int role,int z,float risk)
        {
            var available=g.birds.Where(b=>b.caught<=0).ToArray();if(slot>=available.Length)return;
            var b=available[slot];int i=g.birds.IndexOf(b);g.Select(i);
            float target=role==0?b.spy:role==1?b.steal:role==2?b.curiosity:role==3?b.construction:role==4?b.combat:b.support;
            if(target<.9f)g.Preset(role);
            if(b.sector!=z)g.Sector(z);
            if(Mathf.Abs(b.risk-risk)>.001f){b.risk=risk;b.decision=0;}
        }
        static void Team(PigeonGame g,int a,int b,int c,int z,float explorerRisk=.35f)
        {
            Assign(g,0,a,z,a==2?explorerRisk:.25f);Assign(g,1,b,z,b==2?explorerRisk:.4f);Assign(g,2,c,z,c==2?explorerRisk:.25f);
        }
        static void Solve(PigeonGame g)
        {
            // Rotation is a genuine behavioral tool: do not keep stressed workers in place.
            for(int i=0;i<g.birds.Count;i++)if(g.birds[i].caught<=0&&g.birds[i].recall<=0&&g.birds[i].exposure>.62f){g.Select(i);g.Recall();}
            var c=g.campaign;if(c.Complete)return;
            if(g.day>=21){ExpansionValidation.Solve(g);return;}
            int task=Enumerable.Range(0,c.Total).First(i=>c.Active(i));
            // An open problem rewards choosing an order, not blindly following its list.
            int calm=Enumerable.Range(0,c.Total).FirstOrDefault(i=>c.Active(i)&&c.tasks[i].kind==TaskKind.Calm);
            if(c.Parallel&&(g.threat>.5f||c.Current!=null&&c.Current.kind==TaskKind.Calm)&&c.Active(calm)&&c.tasks[calm].kind==TaskKind.Calm)task=calm;
            c.FocusTask(task);var s=c.Current;
            if(s.kind==TaskKind.Choice){c.Choose(g.day==20?0:1);return;}
            int z=s.sector>=0?s.sector:1;
            if(s.kind==TaskKind.Combo)
            {
                if(s.target==0)Team(g,0,1,2,z);
                if(s.target==2){Assign(g,0,2,z,.7f);Assign(g,1,1,z,.4f);Assign(g,2,0,0,.25f);}
                if(s.target==3)Team(g,0,2,2,z,.7f);
            }
            else if(g.comic.Enabled&&g.comic.Handles(s.kind))
            {
                var encounter=g.comic;z=encounter.Sector;
                if(encounter.Mode==ComicMode.Impostor&&!encounter.Exposed)
                {
                    Assign(g,0,0,z,.25f);Assign(g,1,0,z,.25f);Assign(g,2,4,z,.7f);
                    for(int i=0;i<encounter.Crowd.Count;i++)if(encounter.Evidence(i)>=1&&encounter.Clue(i)==L.T("j.clue.duck")){encounter.SelectSuspect(i);encounter.Accuse();break;}
                }
                else if(encounter.Mode==ComicMode.FryKing&&encounter.Bribes<3)Team(g,0,1,2,z,.7f);
                else {Assign(g,0,0,z,.25f);Assign(g,1,4,z,.6f);Assign(g,2,4,z,.6f);}
            }
            else if(s.kind==TaskKind.Construct){Assign(g,0,3,z,.3f);g.birds[0].buildPlan=s.target;g.birds[0].buildSite=0;Assign(g,1,0,z,.25f);Assign(g,2,1,z,.4f);}
            else if(s.kind==TaskKind.Assist){Assign(g,0,5,z,.25f);Assign(g,1,1,z,.4f);Assign(g,2,0,z,.25f);}
            else if(s.kind==TaskKind.Discover)
            {
                z=Enumerable.Range(0,3).FirstOrDefault(i=>!g.synergies.discovered[i]);Team(g,0,2,1,z);
            }
            else if(s.kind==TaskKind.CacheHarvest)
            {
                z=Enumerable.Range(0,3).FirstOrDefault(i=>g.synergies.cacheLeft[i]>0);Team(g,0,1,1,z);
            }
            else if(s.kind==TaskKind.Calm)Team(g,0,2,2,0,.7f);
            else if(s.kind==TaskKind.Spread)
            {
                z=Enumerable.Range(0,3).FirstOrDefault(i=>g.synergies.harvest[i]<s.target);Team(g,0,1,2,z);
            }
            else if(s.kind==TaskKind.Rescue)Team(g,0,2,1,2);
            else if(s.kind==TaskKind.Recall)
            {
                for(int i=0;i<g.birds.Count;i++)if(g.birds[i].caught<=0&&g.birds[i].recall<=0){g.Select(i);g.Recall();}
            }
            else if(s.kind==TaskKind.Explore)Team(g,2,0,1,z);
            else if(s.kind==TaskKind.Observe||s.kind==TaskKind.SafeIntel||s.kind==TaskKind.Survive)Team(g,0,0,0,z);
            else if(s.kind==TaskKind.Identify||s.kind==TaskKind.Follow||s.kind==TaskKind.Angles||s.kind==TaskKind.Photo)
            {
                Team(g,0,0,0,z);
                for(int i=0;i<(s.kind==TaskKind.Angles?2:1);i++)
                {
                    if(g.birds[i].caught>0)continue;g.Select(i);g.FocusOperation();
                    if(Vector3.Distance(g.birds[i].body.position,c.Focus)>24)continue;
                    if(s.kind==TaskKind.Photo)c.Photo(s.target);else if(s.target==5)g.ConfirmMayor();else g.ConfirmHuman(s.target);
                    if(c.Complete||c.Current!=s)break;
                }
            }
            else Team(g,0,1,2,z);
        }
    }
}
#endif



#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
namespace BigPigeon
{
    // This solver issues the same profile, district and focus orders as the player.
    // It never moves actors, writes objective values or adds resources.
    public static class ExpansionValidation
    {
        static readonly System.Reflection.BindingFlags Flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        static void Begin(PigeonGame g,int day)
        {
            g.NewCampaign();g.help=false;g.day=day;
            typeof(PigeonGame).GetMethod("ResetDay",Flags).Invoke(g,null);g.Launch();g.opsOpen=false;
        }
        static void Assign(PigeonGame g,int i,int preset,int zone,float risk=.35f)
        {
            if(i<0||i>=g.birds.Count)return;var b=g.birds[i];g.Select(i);
            float p=preset==0?b.spy:preset==1?b.steal:preset==2?b.curiosity:preset==3?b.construction:preset==4?b.combat:b.support;
            if(p<.9f)g.Preset(preset);
            if(b.sector!=zone)g.Sector(zone);
            if(Mathf.Abs(b.risk-risk)>.001f){b.risk=risk;b.decision=0;}
        }
        public static void Solve(PigeonGame g)
        {
            if(g==null||g.extension==null||!g.extension.Enabled||g.campaign.Complete)return;
            var x=g.extension;
            for(int i=0;i<g.birds.Count;i++)
            {
                var b=g.birds[i];
                if(b.caught<=0&&b.recall<=0&&(b.exposure>.64f||b.energy<.27f)){g.Select(i);g.Recall();}
            }
            int task=Mathf.Clamp(x.Phase,0,g.campaign.Total-1);
            if(g.campaign.Active(task))g.campaign.FocusTask(task);
            int[] roles=x.RequiredRoles;
            var available=Enumerable.Range(0,g.birds.Count).Where(i=>g.birds[i].caught<=0&&g.birds[i].recall<=0).ToArray();
            int assigned=0;
            for(;assigned<roles.Length&&assigned<available.Length;assigned++)
            {
                int action=roles[assigned],preset=action<3?action:action-1;
                Assign(g,available[assigned],preset,x.Sector,action==5?.45f:.25f);
            }
            // A spare collector keeps the agency supplied; it does not supply free resources.
            for(int i=assigned;i<available.Length;i++)Assign(g,available[i],1,1,.35f);
        }
        public static string Run(int cameraMode=0)
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Enter Play mode first");
            bool previous=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string production=PlayerPrefs.GetString(PigeonGame.SaveKey,""),productionOptions=PlayerPrefs.GetString("BigPigeon.Options.v2","");
            string save=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),options=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hasSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hasOptions=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            int count=0;var report=new StringBuilder("# Ten new campaign days v0.9\n\nCamera mode: "+cameraMode+"\n\n");
            Action<bool,string> check=(ok,label)=>{count++;report.AppendLine((ok?"PASS":"FAIL")+" / "+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current=new AgencyOptions{tutorial=false,daySeconds=240,reduceMotion=true,cameraMode=cameraMode,master=0};
                Begin(g,21);
                g.story.routes=new int[21];g.story.routes[8]=2;g.story.routes[12]=1;g.story.routes[17]=2;g.story.routes[20]=1;
                typeof(PigeonGame).GetMethod("ResetDay",Flags).Invoke(g,null);
                check(g.story.routes.Length>=31&&g.story.routes[8]==2&&g.story.routes[12]==1&&g.story.routes[17]==2&&g.story.routes[20]==1,"legacy route array expands without erasing earned choices");
                check(g.ReadSave()!=null&&g.ReadSave().day==21,"checkpoint accepts day 21");
                for(int day=21;day<=30;day++)
                {
                    Begin(g,day);
                    check(g.birds.Count==3&&g.story.technologies==0,"day "+day+" starts with three agents and no paid research");
                    check(g.campaign.tasks.Length==3&&g.campaign.tasks.All(t=>t.kind==TaskKind.Project),"day "+day+" exposes three encounter-specific objectives");
                    check(Enumerable.Range(0,3).All(i=>g.extension.GoalCount(i)>0&&g.campaign.tasks[i].count==g.extension.GoalCount(i)),"day "+day+" objective thresholds match the encounter rather than defaulting to one");
                    g.paused=true;float elapsed=g.elapsed;float[] metrics=Enumerable.Range(0,3).Select(i=>g.extension.Value(i)).ToArray();
                    g.Step(12);g.extension.Tick(12);
                    check(g.elapsed==elapsed&&Enumerable.Range(0,3).All(i=>Mathf.Abs(metrics[i]-g.extension.Value(i))<.0001f),"day "+day+" pause freezes world effects and objective progress");g.paused=false;
                    for(int tick=0;tick<120&&g.running;tick++)g.Step(.1f);
                    check(!g.Success,"day "+day+" cannot auto-win with unchanged starting profiles");
                    Begin(g,day);
                    for(int i=0;i<g.birds.Count;i++)Assign(g,i,1,g.extension.Sector,.25f);
                    for(int tick=0;tick<120&&g.running;tick++)g.Step(.1f);
                    check(g.extension.Value(0)==0,"day "+day+" wrong Forager role cannot perform the opening specialist action");
                    Begin(g,day);int wrong=(g.extension.Sector+1)%3;int[] required=g.extension.RequiredRoles;
                    for(int i=0;i<g.birds.Count;i++){int role=required[i%required.Length];Assign(g,i,role<3?role:role-1,wrong,.25f);}
                    for(int tick=0;tick<120&&g.running;tick++)g.Step(.1f);
                    check(g.extension.Value(0)==0,"day "+day+" correct profiles in the wrong district cannot make remote objective progress");
                    Begin(g,day);
                    for(int tick=0;tick<2450&&g.running&&!g.Success;tick++){Solve(g);g.Step(.1f);}
                    string progress=string.Join(", ",Enumerable.Range(0,3).Select(i=>g.extension.Value(i).ToString("F1")+"/"+g.extension.GoalCount(i)));
                    check(g.Success,"day "+day+" solved with real movement and role changes / "+g.elapsed.ToString("F1")+"s / "+progress);
                    check(Enumerable.Range(0,3).All(i=>g.extension.Value(i)>=g.extension.GoalCount(i)),"day "+day+" success requires every complete encounter goal");
                    int money=g.funds;g.EndDay();
                    check(g.funds==money+g.ReportReward+g.ReportSales-g.ReportCost,"day "+day+" economic settlement preserves accounting");
                    if(day<30)check(!g.finished&&g.ReadSave()!=null&&g.ReadSave().day==day+1,"day "+day+" saves the next expansion day");
                    else check(g.finished&&!g.Defeat,"day 30 is the real earned campaign ending");
                }
                Begin(g,21);for(int tick=0;tick<2410&&g.running;tick++)g.Step(.1f);
                check(g.report&&!g.Success&&g.endedAtDeadline,"an unmanaged expansion operation reaches its deadline and reports failure instead of granting a free win");
                check(PlayerPrefs.GetString(PigeonGame.SaveKey,"")==production&&PlayerPrefs.GetString("BigPigeon.Options.v2","")==productionOptions,"all extension tests preserve actual player save and options");
                report.AppendLine("\n"+count+" checks passed. No actor teleport, injected objective metric, free money, paid technology or player binary build.");
            }
            catch(Exception e){report.AppendLine("\nFAILED: "+e.Message);throw;}
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/ExpansionValidation-v0.9-"+cameraMode+".md",report.ToString());
                if(hasSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,save);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hasOptions)PlayerPrefs.SetString(PigeonOptions.ActiveKey,options);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);g.ReturnToMenu();PigeonGame.ValidationMode=previous;
            }
            return report.ToString();
        }
    }
}
#endif

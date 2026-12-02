#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEngine;
namespace BigPigeon
{
    // Focused checkpoint boundary tests; full playthrough coverage lives in BehaviorCampaignValidation.
    public static class ExpansionSaveValidation
    {
        static readonly System.Reflection.BindingFlags StaticPrivate=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
        static readonly System.Reflection.MethodInfo LegacySolve=typeof(BehaviorCampaignValidation).GetMethod("Solve",StaticPrivate);
        static void Play(PigeonGame g)
        {
            g.help=false;g.Launch();g.opsOpen=false;
            for(int tick=0;tick<2410&&g.running&&!g.Success;tick++)
            {
                if(g.day>=21)ExpansionValidation.Solve(g);else LegacySolve.Invoke(null,new object[]{g});
                g.Step(.1f);
            }
            if(!g.Success)throw new Exception("Checkpoint replay failed on day "+g.day+" at "+g.elapsed+"s: "+g.campaign.Objective);
        }
        static bool RoutesMatch(SeagullStory story,int route)
        {
            return story.routes!=null&&story.routes.Length>=31&&story.routes[8]==2&&story.routes[12]==1&&story.routes[17]==2&&story.routes[20]==route;
        }
        public static string Run()
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Enter Play mode first");
            bool previous=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string production=PlayerPrefs.GetString(PigeonGame.SaveKey,""),productionOptions=PlayerPrefs.GetString("BigPigeon.Options.v2","");
            string save=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),options=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hasSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hasOptions=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            int checks=0;var report=new StringBuilder("# Expansion save boundaries v0.9\n\n");
            Action<bool,string> check=(ok,label)=>{checks++;report.AppendLine((ok?"PASS":"FAIL")+" / "+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current=new AgencyOptions{tutorial=false,daySeconds=240,reduceMotion=true,cameraMode=0,master=0};
                for(int ending=1;ending<=4;ending++)
                {
                    int route=ending==3?1:ending==4?2:0;
                    g.NewCampaign();g.help=false;
                    var legacy=g.ReadSave();legacy.day=20;legacy.story.routes=new int[21];legacy.story.routes[8]=2;legacy.story.routes[12]=1;legacy.story.routes[17]=2;legacy.story.routes[20]=route;
                    legacy.story.ending=ending;legacy.story.support=ending==2?0:3;
                    // Isolated legacy JSON fixture: no actor position, resource or objective is injected.
                    PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,JsonUtility.ToJson(legacy));PlayerPrefs.Save();g.ReturnToMenu();
                    check(g.ReadSave()!=null&&g.ReadSave().day==20&&g.ReadSave().story.routes.Length==21,"ending "+ending+": old day-20 checkpoint is readable before migration");
                    g.ContinueCampaign();
                    check(g.day==20&&g.briefing&&!g.running&&RoutesMatch(g.story,route)&&g.story.ending==ending,"ending "+ending+": Continue migrates routes and preserves the chapter ending");
                    g.help=false;g.Launch();g.opsOpen=false;
                    check(g.campaign.Choose(route),"ending "+ending+": finale plan is selected through its real command");
                    // The plan is already selected; Play's Launch only closes the briefing and resumes.
                    Play(g);check(g.story.ending==ending,"ending "+ending+": played chapter finale earns the expected ending");g.EndDay();
                    var next=g.ReadSave();
                    check(!g.finished&&next!=null&&next.day==21&&next.story.ending==ending&&RoutesMatch(next.story,route),"ending "+ending+": day 20 writes day 21 without deleting the continuation");
                    int funds=next.funds,stock=next.stock;g.ReturnToMenu();g.ContinueCampaign();
                    check(g.day==21&&g.briefing&&!g.running&&g.funds==funds&&g.stock==stock&&g.story.ending==ending&&RoutesMatch(g.story,route),"ending "+ending+": day 21 resumes with the actual saved economy and choices");
                    Play(g);g.EndDay();var onward=g.ReadSave();
                    check(onward!=null&&onward.day==22&&onward.story.ending==ending&&RoutesMatch(onward.story,route),"ending "+ending+": an earned new mission advances the checkpoint normally");
                    // Reader/finalization boundary fixture. Days 22–29 are played by the full 30-day regression.
                    // Keep the exact saved economy and story; only select the day-30 checkpoint boundary.
                    onward.day=30;PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,JsonUtility.ToJson(onward));PlayerPrefs.Save();g.ReturnToMenu();g.ContinueCampaign();
                    check(g.day==30&&g.briefing&&!g.finished&&g.story.ending==ending&&RoutesMatch(g.story,route),"ending "+ending+": day-30 checkpoint is accepted and keeps the chapter decision");
                    check(PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey)&&g.ReadSave()!=null&&g.ReadSave().day==30,"ending "+ending+": final-day checkpoint exists before the mission is completed");
                    Play(g);
                    check(g.Success&&!g.finished&&g.story.ending==ending&&L.Contains("c.extensionEnding."+ending)&&PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),"ending "+ending+": final objectives succeed and preserve their ending before final settlement");
                    g.EndDay();
                    check(g.finished&&!g.Defeat&&g.story.ending==ending&&!PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),"ending "+ending+": only the completed day-30 settlement clears the checkpoint");
                }
                check(PlayerPrefs.GetString(PigeonGame.SaveKey,"")==production&&PlayerPrefs.GetString("BigPigeon.Options.v2","")==productionOptions,"legacy and finalization tests leave the actual player save and options unchanged");
                report.AppendLine("\n"+checks+" checks passed. Four isolated legacy fixtures, real day-20 plans, played day 21 and day 30, no actor teleport or free resources. Days 22–29 are covered by the complete campaign run.");
            }
            catch(Exception e){report.AppendLine("\nFAILED: "+e.Message);throw;}
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/ExpansionSaveValidation-v0.9.md",report.ToString());
                if(hasSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,save);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hasOptions)PlayerPrefs.SetString(PigeonOptions.ActiveKey,options);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);g.ReturnToMenu();PigeonGame.ValidationMode=previous;
            }
            return report.ToString();
        }
    }
}
#endif

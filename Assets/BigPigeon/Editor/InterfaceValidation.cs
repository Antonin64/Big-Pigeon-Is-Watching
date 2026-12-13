#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;
namespace BigPigeon
{
    public static class InterfaceValidation
    {
        class ScreenCase { public int language,day=1,stage,tab;public string mode; }
        static readonly Queue<ScreenCase> queue=new Queue<ScreenCase>();
        static readonly List<string> issues=new List<string>();
        static readonly HashSet<string> unique=new HashSet<string>();
        static BunkerTerminal ui;static PigeonGame g;static ScreenCase current;
        static string saveBackup,optionsBackup,liveOptions;static bool savePresent,optionsPresent;
        static bool priorMode;static bool builderReview;
        static bool awaiting;static int screens,controls;static double changed;
        public static string Status="Not run";
        static readonly System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        static void Field(string name,object value){typeof(BunkerTerminal).GetField(name,flags).SetValue(ui,value);}
        public static string Start(){return StartReview(false);}
        public static string StartBuilders(){return StartReview(true);}
        static string StartReview(bool builders)
        {
            g=PigeonGame.Instance;if(g==null)return "Enter Play mode first";
            if(awaiting||queue.Count>0)return "Review already running";
            builderReview=builders;priorMode=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            savePresent=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey);optionsPresent=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            saveBackup=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,"");optionsBackup=PlayerPrefs.GetString(PigeonOptions.ActiveKey,"");liveOptions=JsonUtility.ToJson(PigeonOptions.Current);
            ui=UnityEngine.Object.FindFirstObjectByType<BunkerTerminal>();ui.InterfaceRepaint-=Rendered;
            queue.Clear();issues.Clear();unique.Clear();screens=0;controls=0;awaiting=false;
            foreach(var row in L.Entries)
            {
                if(row.Value.Length!=3||row.Value.Any(string.IsNullOrWhiteSpace))Issue("catalog","missing language: "+row.Key);
                var sig=row.Value.Select(v=>string.Join(",",Regex.Matches(v,@"\{(\d+)[^}]*\}").Cast<Match>().Select(m=>m.Groups[1].Value).OrderBy(x=>x))).ToArray();
                if(sig.Any(v=>v!=sig[0]))Issue("catalog","placeholder mismatch: "+row.Key);
            }
            for(int lang=0;lang<3;lang++)
            {
                foreach(string mode in new[]{"menu","options","briefing","workshop","pause","report","bankrupt","victory","full","hud","confirm-new","confirm-end","confirm-menu"})
                    queue.Enqueue(new ScreenCase{language=lang,mode=mode});
                for(int step=1;step<=6;step++)queue.Enqueue(new ScreenCase{language=lang,mode="coach",stage=step});
                for(int building=0;building<12;building++)for(int state=0;state<2;state++)queue.Enqueue(new ScreenCase{language=lang,mode="city",stage=building,tab=state});
                for(int gear=1;gear<=6;gear++)for(int state=0;state<2;state++)queue.Enqueue(new ScreenCase{language=lang,mode="gear",stage=gear,tab=state});
                queue.Enqueue(new ScreenCase{language=lang,mode="deployment"});
                queue.Enqueue(new ScreenCase{language=lang,day=20,mode="chapterReport"});
                for(int ending=1;ending<=4;ending++)queue.Enqueue(new ScreenCase{language=lang,day=30,stage=ending,mode="finalReport"});
                for(int d=1;d<=PigeonGame.LastDay;d++)queue.Enqueue(new ScreenCase{language=lang,day=d,mode="talents"});
                for(int id=0;id<8;id++)foreach(int d in new[]{1,30})queue.Enqueue(new ScreenCase{language=lang,day=d,stage=id,mode="technologies"});
                foreach(int d in new[]{1,4,10,15,20})for(int plan=0;plan<3;plan++)queue.Enqueue(new ScreenCase{language=lang,day=d,stage=plan,mode="field"});
                foreach(string mode in new[]{"comic-clue","comic-revealed","comic-failure"})queue.Enqueue(new ScreenCase{language=lang,day=9,mode=mode});
                for(int p=0;p<6;p++)queue.Enqueue(new ScreenCase{language=lang,mode="guide",stage=p});
                for(int d=1;d<=PigeonGame.LastDay;d++)
                {
                    queue.Enqueue(new ScreenCase{language=lang,day=d,mode="briefing"});
                    for(int s=0;s<SeagullCampaign.Day(d).Length;s++)
                    {
                        queue.Enqueue(new ScreenCase{language=lang,day=d,stage=s,mode="hud"});
                        for(int tab=0;tab<2;tab++)queue.Enqueue(new ScreenCase{language=lang,day=d,stage=s,tab=tab,mode="operation"});
                    }
                }
            }
            if(builders)
            {
                var selected=queue.Where(c=>c.mode=="field"||c.mode=="talents"&&(c.day==1||c.day==4||c.day==10||c.day==30)||c.mode=="operation"&&c.tab==0&&(c.day==4||c.day==10)).ToArray();
                queue.Clear();foreach(var item in selected)queue.Enqueue(item);
            }
            g.NewCampaign();g.help=false;g.funds=5000;g.BuyBird();g.BuyBird();
            ui.InterfaceRepaint+=Rendered;EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            Next();return Status;
        }
        static void Issue(string context,string issue)
        {
            string value=context+" / "+issue;if(unique.Add(value))issues.Add(value);
        }
        static void Tick()
        {
            if(!Application.isPlaying){Finish();return;}
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            if(awaiting&&EditorApplication.timeSinceStartup-changed>15){Issue(Context(),"no GUI repaint");awaiting=false;Next();}
        }
        static string Context(){return current==null?"catalog":current.language+"/day"+current.day+"/"+current.stage+"/"+current.mode+"/"+current.tab;}
        static void Next()
        {
            if(queue.Count==0){Finish();return;}
            current=queue.Dequeue();PigeonOptions.Current.language=current.language;
            g.day=current.day;
            typeof(PigeonGame).GetMethod("ResetDay",flags).Invoke(g,null);
            g.mainMenu=false;g.briefing=false;g.running=true;g.paused=false;g.report=false;g.finished=false;
            g.optionsOpen=false;g.help=false;g.upgrades=false;g.opsOpen=false;
            g.campaign.index=current.mode=="coach"?0:current.mode=="technologies"||current.mode=="field"||current.mode=="finalReport"?0:current.stage;Field("behaviorTab",current.mode=="talents"?1:0);
            var completion=(bool[])typeof(CampaignDirector).GetField("done",flags).GetValue(g.campaign);
            if((current.mode=="hud"||current.mode=="operation")&&!g.campaign.Parallel)for(int i=0;i<Mathf.Min(current.stage,completion.Length);i++)completion[i]=true;
            if(current.stage>0&&g.campaign.tasks[0].kind==TaskKind.Choice)completion[0]=true;
            g.progress=g.campaign.CompletedCount;g.selected=0;g.funds=5;g.story.intel=0;g.stock=0;
            Field("pending",null);Field("fullFeed",false);Field("advanced",current.mode=="talents");
            switch(current.mode)
            {
                case "comic-clue":g.comic.SelectSuspect(0);g.opsOpen=false;break;
                case "comic-revealed":
                    foreach(var b in g.birds){b.action=0;b.risk=.25f;b.sector=0;b.body.position=g.SectorPoint(0);}g.comic.Tick(4.1f);
                    for(int i=0;i<7;i++)if(g.comic.Clue(i)==L.T("j.clue.duck")){g.comic.SelectSuspect(i);g.comic.Accuse();break;}break;
                case "comic-failure":g.comic.Tick(101);g.running=false;g.report=true;break;
                case "coach":
                    g.lesson=(Lesson)current.stage;
                    if(g.lesson>=Lesson.Target){completion[0]=true;g.campaign.index=1;}
                    if(g.lesson==Lesson.Finish)completion[1]=true;
                    break;
                case "talents":break;
                case "technologies":g.OpenCity();Field("cityMode",3);Field("technologySelected",current.stage);break;
                case "field":g.birds[0].buildPlan=current.stage;g.OpenCity();Field("cityMode",4);break;
                case "chapterReport":
                    for(int i=0;i<completion.Length;i++)completion[i]=true;g.campaign.index=g.campaign.Total;g.running=false;g.report=true;g.finished=false;g.story.ending=1;break;
                case "finalReport":
                    for(int i=0;i<completion.Length;i++)completion[i]=true;g.campaign.index=g.campaign.Total;g.running=false;g.report=true;g.finished=true;g.story.ending=current.stage;break;
                case "menu":g.mainMenu=true;g.running=false;break;
                case "options":g.optionsOpen=true;break;
                case "briefing":g.briefing=true;g.running=false;break;
                case "workshop":g.OpenCity();break;
                case "city":
                case "gear":
                case "deployment":
                    g.cityProgress=new CityProgress();g.cityProgress.levels[1]=g.birds.Count-3;
                    if(current.tab==1)for(int id=0;id<12;id++)g.cityProgress.levels[id]=CitySystem.Max[id];
                    g.city.Ensure(false);g.campaign.index=0;g.OpenCity();
                    Field("cityMode",current.mode=="gear"?1:current.mode=="deployment"?2:0);
                    if(current.mode=="city")Field("citySelected",current.stage);
                    if(current.mode=="gear")Field("gearSelected",current.stage);
                    break;
                case "pause":g.paused=true;break;
                case "report":g.running=false;g.report=true;break;
                case "bankrupt":g.running=false;g.report=true;g.finished=true;g.funds=-120;break;
                case "victory":g.day=PigeonGame.LastDay;for(int i=0;i<completion.Length;i++)completion[i]=true;g.campaign.index=g.campaign.Total;g.running=false;g.report=true;g.finished=true;g.story.ending=1;break;
                case "guide":g.help=true;Field("guidePage",current.stage);break;
                case "confirm-new":Field("pending","new");break;
                case "confirm-end":Field("pending","end");break;
                case "confirm-menu":Field("pending","menu");break;
                case "full":Field("fullFeed",true);break;
                case "operation":g.opsOpen=true;Field("operationTab",current.tab);break;
            }
            changed=EditorApplication.timeSinceStartup;awaiting=true;Status="Running: "+screens+" screens; "+issues.Count+" issues";
        }
        static void Rendered()
        {
            if(!awaiting)return;awaiting=false;
            var rows=ui.interfaceMeasurements.ToArray();screens++;controls+=rows.Length;
            foreach(var m in rows)
            {
                if(m.requiredHeight>m.rect.height+1)Issue(Context(),"clipped "+m.requiredHeight.ToString("F1")+">"+m.rect.height+" : "+m.text);
                if(m.rect.x<ui.CanvasBounds.xMin-.5f||m.rect.y<0||m.rect.xMax>ui.CanvasBounds.xMax+.5f||m.rect.yMax>ui.CanvasBounds.yMax+.5f)Issue(Context(),"outside canvas: "+m.text);
                if(m.button&&m.size<14)Issue(Context(),"button smaller than 14: "+m.text);
                if(Regex.IsMatch(m.text.Replace("[Espace]","").Replace("[Space]",""),@"\[[A-Za-z][A-Za-z0-9_.]{2,}\]"))Issue(Context(),"untranslated: "+m.text);
                if(m.button&&Regex.IsMatch((m.help??"").Replace("[Espace]","").Replace("[Space]",""), @"\[[A-Za-z][A-Za-z0-9_.]{2,}\]"))Issue(Context(),"untranslated help: "+m.text+" / "+m.help);
                if(m.button&&string.IsNullOrWhiteSpace(m.help))Issue(Context(),"no help: "+m.text);
            }
            for(int i=0;i<rows.Length;i++)for(int j=i+1;j<rows.Length;j++)
                if(rows[i].rect==rows[j].rect&&rows[i].text!=rows[j].text)Issue(Context(),"overlapping controls: "+rows[i].text+" / "+rows[j].text);
            EditorApplication.delayCall+=Next;
        }
        static void Finish()
        {
            queue.Clear();awaiting=false;
            EditorApplication.update-=Tick;if(ui!=null)ui.InterfaceRepaint-=Rendered;
            Status="Finished: "+screens+" screens, "+controls+" controls, "+issues.Count+" issues";
            var report=new StringBuilder("# Interface review v0.9\n\n"+Status+"\n\nLanguages: French, English, Korean. All campaign stages, both operation tabs, HUD, 30 briefings, menus, guide, reports, options. Five agents. GUI measured after font selection during Repaint.\n\n");
            foreach(string issue in issues)report.AppendLine("- "+issue.Replace("\n"," "));
            System.IO.File.WriteAllText((builderReview?"Assets/BigPigeon/Documentation/InterfaceLayout-BuilderFix.md":"Assets/BigPigeon/Documentation/InterfaceLayout-v0.9.md"),report.ToString());
            if(savePresent)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,saveBackup);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
            if(optionsPresent)PlayerPrefs.SetString(PigeonOptions.ActiveKey,optionsBackup);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
            PlayerPrefs.Save();if(!string.IsNullOrEmpty(liveOptions))PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(liveOptions);
            PigeonGame.ValidationMode=priorMode;if(g!=null)g.ReturnToMenu();Debug.Log(Status);
        }
    }
}
#endif


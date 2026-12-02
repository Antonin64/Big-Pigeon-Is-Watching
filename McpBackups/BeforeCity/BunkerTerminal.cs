using System;
using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal : MonoBehaviour
    {
        PigeonGame G {get{return PigeonGame.Instance;}}
        readonly Color bg=PigeonWorld.Hex("101D1F"),panel=PigeonWorld.Hex("17282A"),line=PigeonWorld.Hex("344746"),ink=PigeonWorld.Hex("E7E6D2"),muted=PigeonWorld.Hex("9DAFA7"),mint=PigeonWorld.Hex("ADCFAB"),gold=PigeonWorld.Hex("E3BD73"),red=PigeonWorld.Hex("EEA18A");
        Font sans,mono,title,korean;GUIStyle label,button;
        bool fullFeed;int fontLanguage=-1,guidePage;string pending;
        void Init()
        {
            int lang=PigeonOptions.Current.language;
            if(korean==null)korean=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},18);
            if(label==null)
            {
                label=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false,padding=new RectOffset(0,0,0,0)};
                button=new GUIStyle(GUI.skin.button){fontSize=16,alignment=TextAnchor.MiddleCenter,wordWrap=true,border=new RectOffset(),margin=new RectOffset(),padding=new RectOffset(9,9,3,3)};
                button.normal.background=Texture2D.whiteTexture;button.hover.background=Texture2D.whiteTexture;button.active.background=Texture2D.whiteTexture;
            }
            if(fontLanguage==lang)return;
            ReleaseFonts();
            sans=Font.CreateDynamicFontFromOSFont(lang==2?new[]{"Malgun Gothic","Arial"}:new[]{"Inter","Arial"},18);
            mono=Font.CreateDynamicFontFromOSFont(lang==2?new[]{"Malgun Gothic","Arial"}:new[]{"Consolas","Arial"},18);
            title=Font.CreateDynamicFontFromOSFont(lang==2?new[]{"Malgun Gothic","Arial"}:new[]{"Bahnschrift","Arial"},48);
            button.font=sans;fontLanguage=lang;
        }
        void ReleaseFonts(){if(sans!=null)Destroy(sans);if(mono!=null)Destroy(mono);if(title!=null)Destroy(title);}
        void OnDestroy(){ReleaseFonts();if(korean!=null)Destroy(korean);}
        void Box(Rect r,Color c){var p=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=p;}
        void Border(Rect r,Color c){Box(new Rect(r.x,r.y,r.width,1),c);Box(new Rect(r.x,r.yMax-1,r.width,1),c);Box(new Rect(r.x,r.y,1,r.height),c);Box(new Rect(r.xMax-1,r.y,1,r.height),c);}
        void Text(float x,float y,float w,float h,string s,int size=17,Color? c=null,bool bold=false,Font f=null)
        {
            label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;label.normal.textColor=c??ink;label.font=f??sans;label.alignment=TextAnchor.UpperLeft;
#if UNITY_EDITOR
            interfaceMeasurements.Add(new InterfaceMeasurement{text=s,rect=new Rect(x,y,w,h),requiredHeight=label.CalcHeight(new GUIContent(s),w),size=size,button=false,enabled=GUI.enabled});
#endif
            GUI.Label(new Rect(x,y,w,h),s,label);
        }
        void Small(float x,float y,float w,string s,Color? c=null){Text(x,y,w,24,s,13,c??muted,false,mono);}
        bool Btn(Rect r,string s,bool active=false,bool enabled=true,string help=null,string disabledReason=null)
        {
            button.wordWrap=true;button.fontSize=16;
            while(button.fontSize>14&&button.CalcHeight(new GUIContent(s),r.width)>r.height)button.fontSize--;
            bool old=GUI.enabled;GUI.enabled=old&&enabled;
            string description=help??HelpFor(s);
            if(!enabled&&!string.IsNullOrEmpty(disabledReason)&&!description.Contains(disabledReason))description+=(description.Length>0?"\n\n":"")+disabledReason;
            if(old)RegisterHover(r,description);
            bool highlighted=active&&GUI.enabled;
            var p=GUI.backgroundColor;GUI.backgroundColor=highlighted?mint:line;
            button.normal.textColor=highlighted?bg:ink;button.hover.textColor=highlighted?bg:gold;button.active.textColor=highlighted?bg:ink;
#if UNITY_EDITOR
            interfaceMeasurements.Add(new InterfaceMeasurement{text=s,rect=r,requiredHeight=button.CalcHeight(new GUIContent(s),r.width),size=button.fontSize,button=true,enabled=old&&enabled,help=description});
#endif
            bool hit=GUI.Button(r,new GUIContent(s,description),button);if(hit)PigeonSound.Click();
            GUI.backgroundColor=p;GUI.enabled=old;return hit;
        }
        void Bar(Rect r,float v,Color c){Box(r,line);Box(new Rect(r.x,r.y,r.width*Mathf.Clamp01(v),r.height),c);}
        void BirdMark(float x,float y,float s,Color c)
        {
            Box(new Rect(x+s*.24f,y+s*.4f,s*.57f,s*.3f),c);Box(new Rect(x+s*.57f,y+s*.16f,s*.24f,s*.33f),c);
            Box(new Rect(x+s*.8f,y+s*.27f,s*.2f,s*.08f),c);Box(new Rect(x+s*.18f,y+s*.47f,s*.12f,s*.11f),c);
            Box(new Rect(x+s*.42f,y+s*.7f,s*.055f,s*.15f),c);Box(new Rect(x+s*.65f,y+s*.7f,s*.055f,s*.15f),c);
            Box(new Rect(x+s*.72f,y+s*.23f,s*.035f,s*.04f),bg);
        }
        Color ActionColor(BirdState b)
        {
            if(b.activity==BirdActivity.Captured||b.activity==BirdActivity.Defected)return red;
            if(b.activity==BirdActivity.Collecting||b.activity==BirdActivity.FoodMove||b.activity==BirdActivity.Distracted)return gold;
            return mint;
        }
        void OnGUI()
        {
            if(G==null||G.birds.Count==0)return;Init();BeginInterfaceLayer();
            Box(new Rect(0,0,Screen.width,Screen.height),bg);
            float s=Mathf.Min(Screen.width/1600f,Screen.height/1000f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*s)/2,(Screen.height-1000*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
            Box(new Rect(0,0,1600,1000),bg);
            bool top=G.optionsOpen||G.help||G.opsOpen||!string.IsNullOrEmpty(pending);
            GUI.enabled=!(G.InputBlocked||G.opsOpen||!string.IsNullOrEmpty(pending));
            if(G.mainMenu){GUI.enabled=!top;MainMenu();}
            else Board();
            GUI.enabled=!top&&!G.upgrades;
            if(!G.mainMenu)
            {
                if(G.briefing)Briefing();
                else if(G.report)Report();
                else if(G.paused)PauseMenu();
            }
            GUI.enabled=!top;
            if(G.upgrades)Workshop();
            GUI.enabled=!G.optionsOpen&&!G.help&&string.IsNullOrEmpty(pending);
            if(G.opsOpen)Operations();
            GUI.enabled=string.IsNullOrEmpty(pending);
            if(G.optionsOpen)Options();
            GUI.enabled=string.IsNullOrEmpty(pending);
            if(G.help)Guide();
            GUI.enabled=true;
            if(!string.IsNullOrEmpty(pending))Confirmation();
            GUI.enabled=true;DrawHoverHelp();
#if UNITY_EDITOR
            if(Event.current.type==EventType.Repaint&&InterfaceRepaint!=null)InterfaceRepaint();
#endif
            GUI.matrix=Matrix4x4.identity;
        }
        void NewGame(){guidePage=0;if(G.HasSave)pending="new";else G.NewCampaign();}
        void MainMenu()
        {
            if(G.birds[Mathf.Min(1,G.birds.Count-1)].feed!=null){var p=GUI.color;GUI.color=new Color(.55f,.64f,.58f,1);GUI.DrawTexture(new Rect(0,0,1600,1000),G.birds[Mathf.Min(1,G.birds.Count-1)].feed,ScaleMode.ScaleAndCrop,false);GUI.color=p;}
            Box(new Rect(0,0,1600,1000),new Color(.025f,.07f,.07f,.74f));Box(new Rect(0,0,810,1000),new Color(.035f,.08f,.08f,.91f));
            Small(94,69,650,L.T("agency"),mint);BirdMark(668,80,80,mint);
            Text(88,137,670,110,"BIG PIGEON",81,ink,true,title);Text(95,245,650,70,"IS WATCHING",48,mint,true,title);
            Text(96,338,610,100,L.T("main.subtitle"),24,ink);
            if(Btn(new Rect(96,466,612,60),L.T("new"),true))NewGame();
            var save=G.ReadSave();
            if(Btn(new Rect(96,540,612,60),L.T("continue"),false,save!=null,null,L.T("noSave")))G.ContinueCampaign();
            Small(98,610,610,save==null?L.T("noSave"):L.F("saved",save.day,save.funds));
            if(Btn(new Rect(96,660,295,52),L.T("options")))G.OpenOptions();
            if(Btn(new Rect(411,660,297,52),L.T("guide"))){guidePage=0;G.help=true;}
            if(Btn(new Rect(96,729,612,47),L.T("quit")))G.Quit();
            Small(96,827,600,L.T("language"),mint);
            Languages(new Rect(96,861,612,42));
            Box(new Rect(885,302,635,443),new Color(.04f,.095f,.095f,.94f));Border(new Rect(885,302,635,443),line);
            BirdMark(1324,126,142,mint);
            Small(920,337,555,L.T("rule.title"),gold);
            Text(920,389,555,266,L.T("rule.body"),24,ink);
            Small(920,687,555,L.T("menu.tag"),mint);
            Small(96,954,1350,"BIG PIGEON IS WATCHING  /  0.5");
        }
        void Languages(Rect r)
        {
            string[] names={"Français","English","한국어"};float w=(r.width-20)/3;
            for(int i=0;i<3;i++)
            {
                button.font=i==2?korean:sans;
                if(Btn(new Rect(r.x+i*(w+10),r.y,w,r.height),names[i],PigeonOptions.Current.language==i,true,L.T("help.language"))){PigeonOptions.Language(i);Init();}
            }
            button.font=sans;
        }
        void Stat(float x,string key,string value,Color c){Small(x,29,230,L.T(key));Text(x,53,235,50,value,30,c,true,title);}
        void Board()
        {
            BirdMark(30,25,58,mint);Text(108,18,620,60,"BIG PIGEON",44,ink,true,title);Small(110,83,660,L.T("agency"),mint);
            Stat(814,"funds",G.funds+" cr",G.funds<0?red:gold);Stat(1068,"c.food",G.stock.ToString(),mint);
            int online=0;foreach(var b in G.birds)if(b.caught<=0)online++;Stat(1334,"agents",online+" / "+G.birds.Count,mint);
            Box(new Rect(32,113,1536,1),line);Small(32,134,405,L.T("park"));
            Text(470,128,170,35,L.F("day",G.day),24,ink,true,title);
            Small(654,135,280,G.TimeLabel+" / "+L.T(G.briefing?"brief":G.report?"debrief":G.paused?"paused":"operations"),mint);
            if(Btn(new Rect(944,126,125,36),L.T("c.dossier")))G.OpenOperations();
            if(Btn(new Rect(1081,126,128,36),L.T("options")))G.OpenOptions();
            if(Btn(new Rect(1221,126,122,36),L.T("pause"),false,G.running))G.paused=true;
            if(Btn(new Rect(1355,126,78,36),"×"+G.speed))G.speed=G.speed==1?2:G.speed==2?4:1;
            if(Btn(new Rect(1445,126,123,36),PigeonOptions.Current.cameraMode==1?L.T("view1"):L.T("view3")))G.ToggleView();
            if(fullFeed)
            {
                Feed(new Rect(32,190,1536,617),G.selected,true);ActionPanel(new Rect(32,819,1536,142));
            }
            else
            {
                Feed(new Rect(32,190,1016,416),G.selected,true);ActionPanel(new Rect(32,618,1016,140));
                float w=(1016f-(G.birds.Count-1)*12)/G.birds.Count;
                for(int i=0;i<G.birds.Count;i++)Feed(new Rect(32+i*(w+12),770,w,135),i,false);
                MissionPanel();AgentPanel();Interventions();
            }
            Box(new Rect(32,975,1536,1),line);Text(32,979,1536,21,L.T("shortcuts"),12,muted,false,mono);
        }
        void Feed(Rect r,int index,bool main)
        {
            var b=G.birds[index];Color ac=ActionColor(b);Box(r,panel);Border(r,G.selected==index?mint:line);
            Rect view=new Rect(r.x+2,r.y+32,r.width-4,r.height-34);
            bool interference=G.Mission.kind==5&&G.threat>.8f&&Mathf.Sin(Time.unscaledTime*3+index)>.5f;
            bool lost=b.caught>0||interference;
            Text(r.x+12,r.y+8,r.width-(main?280:20),24,"CAM "+(index+1).ToString("00")+" / "+b.name,main?13:G.birds.Count>3?10:12,ink,false,mono);
            if(main)Small(r.xMax-258,r.y+8,245,L.T(PigeonOptions.Current.cameraMode==1?"view1":"view3")+" / "+L.T(lost?"offline":"online"),mint);
            if(!lost&&b.feed!=null)GUI.DrawTexture(view,b.feed,ScaleMode.StretchToFill,false);
            else
            {
                Box(view,PigeonWorld.Hex("213B3B"));for(int n=0;n<10;n++)Box(new Rect(view.x,view.y+n*view.height/10,view.width,2),line);
                if(main)
                {
                    Text(view.x+30,view.y+78,view.width-60,45,L.T("offline"),30,red,true,title);
                    string cause=b.caught>900?L.T("action.defectHint"):b.caught>0?L.F("action.captured",b.caught):L.T("action.interference");
                    Text(view.x+30,view.y+139,view.width-60,85,cause,23,ink);
                }
            }
            if(main)
            {
                if(PigeonOptions.Current.scanlines)for(int y=0;y<view.height;y+=5)Box(new Rect(view.x,view.y+y,view.width,1),new Color(.05f,.12f,.11f,.09f));
                if(!lost&&G.running&&!G.InputBlocked){Targets(view,b);OperationMarkers(view,b);}
                if(!lost&&PigeonOptions.Current.markers&&G.running)Destination(view,b);
                Box(new Rect(view.x+15,view.y+14,Mathf.Min(590,view.width-30),32),new Color(.02f,.065f,.065f,.9f));
                Text(view.x+27,view.y+20,560,24,L.T(b.status),16,ac,true);
                int link=G.synergies.SelectedCombo(b);if(link>=0)Text(view.x+430,view.y+55,view.width-460,36,L.T("s.name."+link),16,mint,true);
                Box(new Rect(view.x+15,view.y+50,395,25),bg);Small(view.x+27,view.y+56,380,L.F("c.exposure",Mathf.RoundToInt(b.exposure*100)),b.exposure>.65f?red:mint);
                if(b.resultTime>0&&!string.IsNullOrEmpty(b.resultKey))
                {
                    Box(new Rect(view.x+15,view.yMax-83,Mathf.Min(670,view.width-30),36),bg);
                    Text(view.x+27,view.yMax-76,640,30,L.F(b.resultKey,b.resultAmount),20,gold,true);
                }
                Box(new Rect(view.x,view.yMax-36,view.width,36),new Color(.025f,.07f,.07f,.9f));
                Small(view.x+16,view.yMax-25,view.width-330,L.Sector(b.sector)+" / "+b.fries+" "+L.T("fries")+" / "+L.F("energy",Mathf.RoundToInt(b.energy*100)),ink);
                if(Btn(new Rect(view.xMax-291,view.yMax-31,155,26),L.T("view.short")))G.ToggleView();
                if(Btn(new Rect(view.xMax-126,view.yMax-31,113,26),L.T(fullFeed?"reduce":"enlarge")))fullFeed=!fullFeed;
            }
            else
            {
                Box(new Rect(view.x,view.yMax-56,view.width,56),new Color(.025f,.07f,.07f,.94f));
                Text(view.x+9,view.yMax-52,view.width-18,32,L.T(b.status),12,ac,true);
                Text(view.x+9,view.yMax-18,view.width-18,18,b.fries+" "+L.T("fries")+" / "+Mathf.RoundToInt(b.energy*100)+"%",11,mint);
                if(GUI.Button(view,GUIContent.none,GUIStyle.none)){G.Select(index);PigeonSound.Click();}
            }
        }
        void Destination(Rect view,BirdState b)
        {
            if(b.activity==BirdActivity.Waiting||b.caught>0)return;
            Vector3 v=b.camera.WorldToViewportPoint(b.destination+Vector3.up*.25f);
            if(v.z<=0||v.x<.06f||v.x>.94f||v.y<.17f||v.y>.83f)return;
            float x=view.x+v.x*view.width,y=view.y+(1-v.y)*view.height;Color c=ActionColor(b);
            Border(new Rect(x-7,y-7,14,14),c);Box(new Rect(x-1,y-13,2,26),c);Box(new Rect(x-13,y-1,26,2),c);
            Small(Mathf.Clamp(x-88,view.x+6,view.xMax-185),y+18,190,L.T("action.marker")+" "+Vector3.Distance(b.body.position,b.destination).ToString("0")+"m",c);
        }
        // Match the full visible silhouette in both camera modes, including the hat.
        public static bool SubjectBounds(Camera camera,Transform subject,float height,Rect view,out Rect hit)
        {
            hit=new Rect();Vector3 center=camera.WorldToViewportPoint(subject.position+Vector3.up*(height*.5f));
            if(center.z<=camera.nearClipPlane)return false;
            Vector3 top=camera.WorldToViewportPoint(subject.position+Vector3.up*height);
            Vector3 bottom=camera.WorldToViewportPoint(subject.position+Vector3.up*.05f);
            Vector3 side=camera.WorldToViewportPoint(subject.position+Vector3.up*(height*.5f)+camera.transform.right*(height*.24f));
            float cx=view.x+center.x*view.width;
            float half=Mathf.Max(22,Mathf.Abs(side.x-center.x)*view.width);
            float y1=view.y+(1-top.y)*view.height-5,y2=view.y+(1-bottom.y)*view.height+5;
            float x1=Mathf.Max(view.x+3,cx-half),x2=Mathf.Min(view.xMax-3,cx+half);
            y1=Mathf.Max(view.y+48,Mathf.Min(y1,y2));y2=Mathf.Min(view.yMax-40,Mathf.Max(y1+12,y2));
            if(x2-x1<14||y2-y1<14)return false;
            hit=Rect.MinMaxRect(x1,y1,x2,y2);return true;
        }
        void Targets(Rect view,BirdState b)
        {
            if(G.Success)return;
            if(G.campaign!=null&&G.campaign.Npc>=0&&G.campaign.Npc<5)
            {
                for(int i=0;i<G.humans.Length;i++)
                {
                    Transform h=G.humans[i];Rect hit;
                    if(Vector3.Distance(b.body.position,h.position)>24+G.lens*6||!SubjectBounds(b.camera,h,2.31f,view,out hit))continue;
                    bool hover=hit.Contains(Event.current.mousePosition);
                    if(hover||PigeonOptions.Current.markers)
                    {
                        Border(hit,hover?gold:mint);
                        Text(Mathf.Clamp(hit.center.x-78,view.x+5,view.xMax-190),Mathf.Min(hit.yMax+3,view.yMax-60),185,34,hover?L.T("inspect"):L.F("target",i+1),12,hover?gold:ink);
                    }
                    if(GUI.Button(hit,GUIContent.none,GUIStyle.none))G.ConfirmHuman(i);
                }
            }
            if(G.campaign!=null&&G.campaign.Npc==5)
            {
                var m=GameObject.Find("MAYOR_KEVIN");Rect hit;
                if(m!=null&&SubjectBounds(b.camera,m.transform,1.1f,view,out hit))
                {
                    if(PigeonOptions.Current.markers||hit.Contains(Event.current.mousePosition)){Border(hit,gold);Small(hit.x,Mathf.Min(hit.yMax+3,view.yMax-60),170,L.T("mayor"),gold);}
                    if(GUI.Button(hit,GUIContent.none,GUIStyle.none))G.ConfirmMayor();
                }
            }
        }
        void ActionPanel(Rect r)
        {
            var b=G.birds[G.selected];Color c=ActionColor(b);Box(r,panel);Box(new Rect(r.x,r.y,4,r.height),c);
            Text(r.x+20,r.y+13,r.width-45,30,b.name+" / "+L.T(b.status),23,c,true,title);
            string detail=b.caught>900?L.T("action.defectHint"):b.caught>0?L.F("action.captured",b.caught):
                b.activity==BirdActivity.Watching||b.activity==BirdActivity.Collecting?L.F("action.progress",Mathf.RoundToInt(b.ActionProgress*100)):L.F("action.distance",Vector3.Distance(b.body.position,b.destination));
            Text(r.x+20,r.y+49,r.width*.58f,23,detail,16,ink);
            if(b.activity==BirdActivity.Watching||b.activity==BirdActivity.Collecting||b.caught>0&&b.caught<900)Bar(new Rect(r.x+r.width*.65f,r.y+58,r.width*.32f,5),b.ActionProgress,c);
            else if(PigeonOptions.Current.detailedActions)Text(r.x+r.width*.50f,r.y+47,r.width*.47f,32,L.F("action.why",Mathf.RoundToInt(b.spy*100),Mathf.RoundToInt(b.steal*100),Mathf.RoundToInt(b.curiosity*100)),12,muted);
            Box(new Rect(r.x+20,r.y+82,r.width-40,1),line);
            Small(r.x+20,r.y+95,175,L.T("yourMove"),gold);
            Text(r.x+207,r.y+93,r.width-229,43,G.Hint,16,ink);
        }
        void MissionPanel()
        {
            var r=new Rect(32,917,1016,48);Box(r,panel);Box(new Rect(r.x,r.y,4,r.height),G.Success?mint:gold);
            Text(48,923,590,37,G.Mission.goal,13,ink,true);
            Small(650,931,103,L.F("c.stage",Mathf.Min(G.progress+1,G.Mission.required),G.Mission.required),G.Success?mint:gold);
            Bar(new Rect(48,963,689,2),G.progress/(float)G.Mission.required,G.Success?mint:gold);
            if(Btn(new Rect(774,923,260,36),L.T("finish"),G.Success,G.running)){if(G.Success)G.EndDay();else{G.paused=true;pending="end";}}
        }
        void AgentPanel()
        {
            float x=1072;Box(new Rect(x,190,496,572),panel);Border(new Rect(x,190,496,572),line);
            var b=G.birds[G.selected];Small(x+22,208,440,L.T("policy"),mint);
            Text(x+22,239,425,45,b.name,31,ink,true,title);Small(x+22,285,440,L.F("unit",G.selected+1));BirdMark(x+414,235,45,mint);
            if(Btn(new Rect(x+22,328,142,33),L.T("scout"),b.spy>.8f))G.Preset(0);
            if(Btn(new Rect(x+177,328,142,33),L.T("thief"),b.steal>.8f))G.Preset(1);
            if(Btn(new Rect(x+332,328,142,33),L.T("explorer"),b.curiosity>.8f))G.Preset(2);
            AgentSlider(x+22,380,"spy",ref b.spy,mint,1);AgentSlider(x+22,454,"steal",ref b.steal,gold,2);
            AgentSlider(x+22,528,"curiosity",ref b.curiosity,mint,3);AgentSlider(x+22,602,"risk",ref b.risk,red,4);
            Small(x+22,676,440,L.T("sector"));
            for(int i=0;i<3;i++)if(Btn(new Rect(x+22+i*155,702,142,37),L.Sector(i),b.sector==i))G.Sector(i);
            Small(x+22,744,230,L.F("energy",Mathf.RoundToInt(b.energy*100)));Bar(new Rect(x+236,753,237,5),b.energy,mint);
        }
        void AgentSlider(float x,float y,string key,ref float v,Color c,int id)
        {
            Small(x,y,357,L.T(key),c);Text(x+395,y-4,65,28,Mathf.RoundToInt(v*100)+"%",20,c,true,mono);
            float old=v;ValueSlider(new Rect(x,y+28,452,18),ref v,0,1,c,id);if(old!=v)G.birds[G.selected].decision=0;
            Text(x,y+51,452,24,L.T(key+".hint"),12,muted);
            if(GUI.enabled)RegisterHover(new Rect(x,y,452,74),L.T("help."+key));
        }
        void ValueSlider(Rect track,ref float v,float min,float max,Color c,int hint)
        {
            int control=GUIUtility.GetControlID(hint,FocusType.Passive,track);var e=Event.current;
            if(GUI.enabled&&e.type==EventType.MouseDown&&track.Contains(e.mousePosition))
            {GUIUtility.hotControl=control;v=Mathf.Lerp(min,max,Mathf.Clamp01((e.mousePosition.x-track.x)/track.width));e.Use();}
            if(GUI.enabled&&GUIUtility.hotControl==control&&e.type==EventType.MouseDrag)
            {v=Mathf.Lerp(min,max,Mathf.Clamp01((e.mousePosition.x-track.x)/track.width));e.Use();}
            if(GUIUtility.hotControl==control&&e.type==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
            float t=Mathf.InverseLerp(min,max,v);Bar(new Rect(track.x,track.y+8,track.width,3),t,c);Box(new Rect(track.x+track.width*t-5,track.y+2,10,15),c);
        }
        void Interventions()
        {
            float x=1072;var b=G.birds[G.selected];Box(new Rect(x,774,496,191),panel);Border(new Rect(x,774,496,191),line);
            Small(x+20,788,360,L.T("threat"),G.threat>.6f?red:gold);Small(x+420,788,70,Mathf.RoundToInt(G.threat*100)+"%",gold);
            Bar(new Rect(x+20,815,456,5),G.threat,G.threat>.6f?red:gold);
            int combo=G.synergies.SelectedCombo(b);
            Text(x+20,829,456,45,combo>=0?L.T("s.name."+combo)+" / "+G.synergies.Partners(b.sector,combo):L.T("b.waitPartners"),16,combo>=0?mint:muted);
            ActionButton(new Rect(x+20,886,219,43),"recall",InterfaceAction.Recall,()=>G.Recall());
            if(Btn(new Rect(x+252,886,224,43),L.T("b.synergiesTab"),false,true,L.T("b.synergiesHelp"))){operationTab=1;G.OpenOperations();}
            Text(x+20,936,456,25,L.T("b.noGadgets"),12,muted);
        }
        void Shade(){BeginInterfaceLayer();Box(new Rect(0,0,1600,1000),new Color(.025f,.055f,.055f,.94f));}
        void Briefing()
        {
            Shade();Box(new Rect(245,116,1110,770),panel);Border(new Rect(245,116,1110,770),line);Box(new Rect(245,116,5,770),gold);
            Small(290,150,900,L.F("brief.title",G.day)+" / "+G.Mission.eventName,gold);
            Text(290,198,1015,112,G.Mission.title,38,ink,true,title);
            Text(290,322,1015,126,G.Mission.body,23,ink);
            Box(new Rect(290,465,1020,126),bg);Small(312,480,975,L.T("yourMove"),mint);Text(312,511,975,70,G.Hint,21,ink);
            Text(290,617,1020,55,L.T("brief.steps"),18,mint);
            Text(290,683,1020,73,L.T("rule.body"),16,muted);
            if(Btn(new Rect(290,793,368,50),L.T("start"),true))G.Launch();
            if(Btn(new Rect(673,793,200,50),L.T("equipment")))G.upgrades=true;
            if(Btn(new Rect(888,793,200,50),L.T("c.dossier")))G.OpenOperations();
            if(Btn(new Rect(1103,793,207,50),L.T("options")))G.OpenOptions();
        }
        void PauseMenu()
        {
            Shade();Box(new Rect(425,169,750,661),panel);Border(new Rect(425,169,750,661),line);
            Small(470,208,660,L.F("day",G.day)+" / "+G.TimeLabel,mint);Text(470,253,660,60,L.T("paused"),39,ink,true,title);
            if(Btn(new Rect(470,351,660,55),L.T("resume"),true))G.paused=false;
            if(Btn(new Rect(470,422,322,52),L.T("options")))G.OpenOptions();
            if(Btn(new Rect(808,422,322,52),L.T("guide"))){guidePage=0;G.help=true;}
            Text(470,517,660,113,L.T("menu.body"),22,muted);
            if(Btn(new Rect(470,676,660,54),L.T("menu")))pending="menu";
        }
        void Report()
        {
            Shade();Box(new Rect(180,75,1240,850),panel);Border(new Rect(180,75,1240,850),line);
            Small(224,108,1100,L.F("report.title",G.day),mint);
            Color c=G.Defeat?red:G.Success?mint:gold;
            Text(224,153,1140,80,L.T(G.finished?(G.Defeat?"campaign.lost":"campaign.won"):(G.Success?"day.won":"day.lost")),34,c,true,title);
            Box(new Rect(224,242,1152,128),bg);Box(new Rect(224,242,4,128),c);Text(246,259,1106,100,G.finished&&!G.Defeat?L.T("c.ending."+G.story.ending):G.OutcomeReason,21,ink);
            float y=395;foreach(var b in G.birds){Text(224,y,1152,29,L.F("report.agent",b.name,b.fries,b.scans,b.captures,b.distance),18,ink);y+=32;}
            Box(new Rect(224,571,1152,103),bg);
            string[] keys={"report.reward","report.sales","report.cost","report.balance"};int[] amounts={G.ReportReward,G.ReportSales,-G.ReportCost,G.funds};
            for(int i=0;i<4;i++){float x=246+i*280;Small(x,590,270,L.T(keys[i]),i==2?red:mint);Text(x,620,270,43,amounts[i]+" cr",29,i==2?red:gold,true,title);}
            Text(224,696,1152,50,L.F("report.details",Mathf.Max(18,40-G.bunker*10),G.birds.Count*6,G.penalties),17,muted);
            Text(224,752,1152,59,L.F("c.aftermath",G.story.support,G.story.duckTrust,G.story.pressure),15,mint);
            if(Btn(new Rect(224,833,435,50),L.T(G.finished?"retry":"nextDay"),true)){if(G.finished)G.NewCampaign();else G.NextDay();}
            if(!G.finished){if(Btn(new Rect(676,833,330,50),L.T("equipment")))G.upgrades=true;}
            if(Btn(new Rect(1023,833,353,50),L.T("menu")))G.ReturnToMenu();
        }
        void Workshop()
        {
            Shade();Box(new Rect(220,170,1160,660),panel);Border(new Rect(220,170,1160,660),line);
            Small(265,210,1030,L.T("funds")+" : "+G.funds+" cr",gold);Text(265,255,1030,70,L.T("workshop"),38,ink,true,title);
            Card(new Rect(265,365,332,285),"birdUpgrade",L.T("birdUpgrade.body"),150,G.birds.Count<5&&G.funds>=150,()=>G.BuyBird());
            Card(new Rect(633,365,332,285),"lensUpgrade",L.F("lensUpgrade.body",G.lens),100,G.lens<2&&G.funds>=100,()=>G.BuyLens());
            Card(new Rect(1001,365,332,285),"bunkerUpgrade",L.F("bunkerUpgrade.body",G.bunker),180,G.bunker<2&&G.funds>=180,()=>G.BuyBunker());
            Text(265,699,750,60,L.T("workshop.hint"),18,muted);
            if(Btn(new Rect(1084,733,249,48),L.T("close"),true))G.upgrades=false;
        }
        void Card(Rect r,string key,string desc,int cost,bool available,Action buy)
        {
            Box(r,bg);Border(r,line);Small(r.x+20,r.y+23,r.width-40,L.T(key),mint);Text(r.x+20,r.y+72,r.width-40,128,desc,21,ink);
            bool capped=key=="birdUpgrade"?G.birds.Count>=5:key=="lensUpgrade"?G.lens>=2:G.bunker>=2;
            string reason=capped?L.T("ui.maxUpgrade"):L.F("ui.needCredits",G.funds,cost);
            if(Btn(new Rect(r.x+20,r.yMax-66,r.width-40,43),L.F("buy",cost),false,available,desc+"\n"+(available?L.T("ui.ready"):reason),reason))buy();
        }
        void Guide()
        {
            Shade();Box(new Rect(230,125,1140,750),panel);Border(new Rect(230,125,1140,750),line);
            Small(278,163,1040,L.T("guide.title")+" / "+(guidePage+1)+" / 6",mint);
            Text(278,224,1037,100,L.T("guide"+guidePage+".title"),38,ink,true,title);
            for(int i=0;i<6;i++){Box(new Rect(278+i*176,345,160,5),i<=guidePage?mint:line);}
            Text(278,391,1037,236,L.T("guide"+guidePage+".body"),23,ink);
            Text(278,659,1037,56,L.T("shortcuts"),17,muted);
            if(Btn(new Rect(278,767,245,52),L.T("back"),false,guidePage>0,L.T("help.back"),L.T("ui.firstPage")))guidePage--;
            if(Btn(new Rect(540,767,245,52),L.T("close")))G.help=false;
            if(Btn(new Rect(802,767,513,52),L.T(guidePage<5?"next":"gotIt"),true)){if(guidePage<5)guidePage++;else{G.help=false;guidePage=0;}}
        }
        void Options()
        {
            Shade();Box(new Rect(135,50,1330,900),panel);Border(new Rect(135,50,1330,900),line);
            Text(178,82,1100,55,L.T("options.title"),38,ink,true,title);var o=PigeonOptions.Current;
            Small(180,163,585,L.T("language"),mint);Languages(new Rect(180,196,585,43));
            Small(820,163,590,L.T("camera"),mint);
            if(Btn(new Rect(820,196,283,43),L.T("view3"),o.cameraMode==0)){o.cameraMode=0;G.ApplyOptions();}
            if(Btn(new Rect(1119,196,300,43),L.T("view1"),o.cameraMode==1)){o.cameraMode=1;G.ApplyOptions();}
            OptionSlider(180,275,"audio",ref o.master,0,1,20,true);
            OptionSlider(180,340,"effects",ref o.effects,0,1,21,true);
            OptionSlider(180,405,"ambience",ref o.ambience,0,1,22,true);
            OptionSlider(180,470,"music",ref o.music,0,1,25,true);
            OptionSlider(820,275,"fov",ref o.fieldOfView,55,85,23,false);
            OptionSlider(820,350,"distance",ref o.cameraDistance,5,11,24,false);
            Small(820,431,590,L.T("quality"),mint);int[] quality={640,960,1280};
            for(int i=0;i<3;i++)if(Btn(new Rect(820+i*204,462,190,35),quality[i]+" px",o.feedWidth==quality[i],true,L.T("help.quality"))){o.feedWidth=quality[i];G.ApplyOptions();}
            Toggle(180,554,"scanlines",ref o.scanlines);Toggle(180,598,"markers",ref o.markers);Toggle(180,642,"details",ref o.detailedActions);
            Toggle(820,554,"motion",ref o.reduceMotion);Toggle(820,598,"tutorial",ref o.tutorial);
            Text(820,646,292,38,L.F("music.playing",PigeonMusic.CurrentTitle),14,muted);
            if(Btn(new Rect(1125,642,294,38),L.T("music.next"),false,true,L.T("help.music.next")))PigeonMusic.Next();
            Small(180,690,585,L.T("duration"),mint);
            int[] lengths={240,300,420};for(int i=0;i<3;i++)if(Btn(new Rect(180+i*198,722,186,35),lengths[i]+" s",o.daySeconds==lengths[i],true,L.T("help.duration")))o.daySeconds=lengths[i];
            Small(820,690,590,L.T("defaultSpeed"),mint);
            for(int i=0;i<3;i++){int v=1<<i;if(Btn(new Rect(820+i*204,722,190,35),"×"+v,o.defaultSpeed==v,true,L.T("help.defaultSpeed")))o.defaultSpeed=v;}
            Text(180,779,1236,39,L.T("duration.hint"),15,muted);
            if(Btn(new Rect(180,838,460,48),L.T("defaults"))){PigeonOptions.Reset();Init();}
            if(Btn(new Rect(1090,838,329,48),L.T("close"),true))G.CloseOptions();
            Text(180,908,1236,32,L.T("options.saved"),13,muted);
        }
        void OptionSlider(float x,float y,string key,ref float v,float min,float max,int id,bool percent)
        {
            Small(x,y,450,L.T(key),mint);Small(x+490,y,110,percent?Mathf.RoundToInt(v*100)+"%":v.ToString("0.0"));
            ValueSlider(new Rect(x,y+30,585,18),ref v,min,max,mint,id);
            if(GUI.enabled)RegisterHover(new Rect(x,y,585,54),L.T("help."+key));
        }
        void Toggle(float x,float y,string key,ref bool v)
        {
            Text(x,y+4,460,31,L.T(key),17,ink);
            if(GUI.enabled)RegisterHover(new Rect(x,y,585,36),L.T("help."+key));
            if(Btn(new Rect(x+490,y,95,33),L.T(v?"on":"off"),v,true,L.T("help."+key)))v=!v;
        }
        void Confirmation()
        {
            Shade();Box(new Rect(340,230,920,540),panel);Border(new Rect(340,230,920,540),line);
            string titleKey=pending=="new"?"replace":pending=="end"?"early.title":"menu";
            Text(386,280,828,100,L.T(titleKey),35,gold,true,title);
            string body=pending=="new"?L.T("replace.body"):pending=="end"?L.F("early.body",G.progress,G.Mission.required):L.T("menu.body");
            Text(386,408,828,176,body,24,ink);
            if(Btn(new Rect(386,656,391,54),L.T("cancel"))){pending=null;}
            if(Btn(new Rect(796,656,418,54),L.T("confirm"),true,true,body))
            {
                string p=pending;pending=null;
                if(p=="new")G.NewCampaign();else if(p=="end")G.EndDay();else G.ReturnToMenu();
            }
        }
    }
}





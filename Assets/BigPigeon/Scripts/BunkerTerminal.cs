using System;
using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal : MonoBehaviour
    {
        PigeonGame G {get{return PigeonGame.Instance;}}
        readonly Color bg=PigeonWorld.Hex("0D1B22"),panel=PigeonWorld.Hex("162C35"),line=PigeonWorld.Hex("43616A"),ink=PigeonWorld.Hex("FFF1D2"),muted=PigeonWorld.Hex("B4C8C7"),mint=PigeonWorld.Hex("84DBCD"),gold=PigeonWorld.Hex("FFBD61"),red=PigeonWorld.Hex("FF8068");
        Font sans,mono,title,korean;GUIStyle label,button;
        bool fullFeed;int fontLanguage=-1,guidePage;string pending;
        Font bodyFont,displayFont,codeFont;
        static Font InstalledFont(string[] installed,int size,params string[] choices)
        {
            foreach(string name in choices)
                if(Array.IndexOf(installed,name)>=0)
                    return Font.CreateDynamicFontFromOSFont(name,size);
            return null;
        }

        internal static Font TextFont(string[] installed,int size,bool koreanText)
        {
            return koreanText
                ? Resources.Load<Font>("AgencyHangul")
                : InstalledFont(installed,size,"Inter","Arial","Liberation Sans","DejaVu Sans");
        }
        void Init()
        {
            if(label==null)
            {
                string[] installed=Font.GetOSInstalledFontNames();
                korean=TextFont(installed,18,true);
                bodyFont=TextFont(installed,18,false);
                codeFont=InstalledFont(installed,18,"Consolas","Menlo","Liberation Mono","DejaVu Sans Mono");
                displayFont=InstalledFont(installed,48,"Bahnschrift","Montserrat","Arial","Liberation Sans","DejaVu Sans");
                label=new GUIStyle{wordWrap=true,clipping=TextClipping.Clip};
                button=new GUIStyle{alignment=TextAnchor.MiddleCenter,wordWrap=true,clipping=TextClipping.Clip,padding=new RectOffset(9,9,3,3)};
            }
            int lang=PigeonOptions.Current.language;
            if(fontLanguage==lang)return;
            sans=lang==2?korean:bodyFont;
            mono=lang==2?korean:codeFont;
            title=lang==2?korean:displayFont;
            button.font=sans;
            fontLanguage=lang;
        }
        void OnDestroy()
        {
            if(bodyFont!=null)Destroy(bodyFont);
            if(displayFont!=null)Destroy(displayFont);
            if(codeFont!=null)Destroy(codeFont);
            if(disc!=null)Destroy(disc);
        }

        void Box(Rect r,Color c){var p=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=p;}
        void Border(Rect r,Color c){Box(new Rect(r.x,r.y,r.width,1),c);Box(new Rect(r.x,r.yMax-1,r.width,1),c);Box(new Rect(r.x,r.y,1,r.height),c);Box(new Rect(r.xMax-1,r.y,1,r.height),c);}
        void Text(float x,float y,float w,float h,string s,int size=17,Color? c=null,bool bold=false,Font f=null,TextAnchor align=TextAnchor.UpperLeft)
        {
            if(Event.current.type!=EventType.Repaint)return;
            int minimum=size>25?size*3/4:Mathf.Min(size,15);
            size=Mathf.Max(15,size);
            label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;label.normal.textColor=c??ink;label.font=f??sans;label.alignment=align;
            var content=new GUIContent(s);
            while(label.fontSize>minimum&&label.CalcHeight(content,w)>h)label.fontSize--;
#if UNITY_EDITOR
            interfaceMeasurements.Add(new InterfaceMeasurement{text=s,rect=new Rect(x,y,w,h),requiredHeight=label.CalcHeight(content,w),size=label.fontSize,button=false,enabled=GUI.enabled});
#endif
            label.Draw(new Rect(x,y,w,h),content,false,false,false,false);
        }
        void Small(float x,float y,float w,string s,Color? c=null){Text(x,y,w,24,s,13,c??muted,false,mono);}
        bool Btn(Rect r,string s,bool active=false,bool enabled=true,string help=null,string disabledReason=null,bool selection=false)
        {
            button.wordWrap=true;
            button.fontSize=r.height>=60?23:r.height>=42?19:16;
            button.fontStyle=active?FontStyle.Bold:FontStyle.Normal;
            while(button.fontSize>14&&button.CalcHeight(new GUIContent(s),r.width)>r.height)button.fontSize--;
            bool old=GUI.enabled;GUI.enabled=old&&enabled;
            string description=help??HelpFor(s);
            if(!enabled&&!string.IsNullOrEmpty(disabledReason)&&!description.Contains(disabledReason))description+=(description.Length>0?"\n\n":"")+disabledReason;
            if(old)RegisterHover(r,description);
            bool highlighted=active&&GUI.enabled;
            bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);
            Color fill=highlighted?(!selection&&r.height>=48?orange:mint):GUI.enabled?surface:bg;
            Box(r,hover?paper:fill);
            if(!highlighted&&!hover)Border(r,GUI.enabled?line:surface);
            if(hover)Box(new Rect(r.x,r.y,5,r.height),orange);
            button.normal.textColor=hover||highlighted?bg:GUI.enabled?ink:muted;
#if UNITY_EDITOR
            interfaceMeasurements.Add(new InterfaceMeasurement{text=s,rect=r,requiredHeight=button.CalcHeight(new GUIContent(s),r.width),size=button.fontSize,button=true,enabled=old&&enabled,help=description});
#endif
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            GUI.enabled=old;
            if(Event.current.type==EventType.Repaint)
                button.Draw(r,new GUIContent(s),false,false,false,false);
            if(hit)PigeonSound.Click();
            return hit;
        }
        void Bar(Rect r,float v,Color c){Box(r,line);Box(new Rect(r.x,r.y,r.width*Mathf.Clamp01(v),r.height),c);}
        Color ActionColor(BirdState b)
        {
            if(b.activity==BirdActivity.Captured||b.activity==BirdActivity.Defected)return red;
            if(b.action==5)return red;if(b.action==4)return gold;
            if(b.activity==BirdActivity.Collecting||b.activity==BirdActivity.FoodMove||b.activity==BirdActivity.Distracted)return gold;
            return mint;
        }
        void OnGUI()
        {
            if(G==null||G.birds.Count==0)return;Init();BeginInterfaceLayer();
            Box(new Rect(0,0,Screen.width,Screen.height),bg);
            FitTerminal();
            if(G.mainMenu||G.briefing)
            {
                fullFeed=false;
                advanced=false;
                if(!G.opsOpen)operationTab=0;
            }
            bool top=G.optionsOpen||G.help||G.opsOpen||!string.IsNullOrEmpty(pending);
            GUI.enabled=!(G.InputBlocked||G.opsOpen||!string.IsNullOrEmpty(pending));
            if(G.mainMenu){GUI.enabled=!top;MainMenu();}
            else if(!G.briefing&&!G.report&&!G.upgrades)Board();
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
        void Feed(Rect view)
        {
            var b=G.birds[G.selected];
            bool interference=G.Mission.kind==5&&G.threat>.8f&&Mathf.Sin(Time.unscaledTime*3+G.selected)>.5f;
            if(b.caught>0||interference||b.feed==null)
            {
                Box(view,panel);
                Text(view.x+32,view.center.y-80,view.width-64,58,L.T("offline"),30,red,true,title);
                string cause=b.caught>900?L.T("action.defectHint"):b.caught>0?L.F("action.captured",b.caught):L.T("action.interference");
                Text(view.x+32,view.center.y,view.width-64,90,cause,23,ink);
                return;
            }
            b.camera.aspect=view.width/view.height;
            GUI.DrawTexture(view,b.feed,ScaleMode.StretchToFill,false);
            if(PigeonOptions.Current.scanlines)
                for(int y=0;y<view.height;y+=5)Box(new Rect(view.x,view.y+y,view.width,1),new Color(.05f,.12f,.11f,.055f));
            if(!G.running)return;
            if(G.extension.Enabled)ExpansionOverlay(view,b);
            if(G.comic.Enabled)ComicOverlay(view,b,!G.InputBlocked);
            if(!G.InputBlocked)
            {
                Targets(view,b);
                OperationMarkers(view,b);
                ConstructionMarkers(view,b);
            }
            if(PigeonOptions.Current.markers&&!G.Guiding)Destination(view,b);
            if(b.resultTime>0&&!string.IsNullOrEmpty(b.resultKey)&&!G.Guiding)
            {
                Box(new Rect(view.x+15,view.yMax-56,670,41),bg);
                Text(view.x+27,view.yMax-49,640,30,L.F(b.resultKey,b.resultAmount),20,gold,true);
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
                    if(G.Guiding&&i!=G.campaign.Npc)continue;
                    Transform h=G.humans[i];Rect hit;
                    if(Vector3.Distance(b.body.position,h.position)>24+G.lens*6||!SubjectBounds(b.camera,h,2.31f,view,out hit))continue;
                    bool hover=hit.Contains(Event.current.mousePosition);
                    if(G.Guiding)Registration(hit,orange,14);
                    else if(hover||PigeonOptions.Current.markers)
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
        void AgentSlider(float x,float y,string key,ref float v,Color c,int id)
        {
            Text(x,y,357,25,L.T("ct.bar."+key),15,c);Text(x+395,y-2,65,28,Mathf.RoundToInt(v*100)+"%",19,c,true,mono);
            float old=v;ValueSlider(new Rect(x,y+28,452,18),ref v,0,1,c,id);if(old!=v)G.birds[G.selected].decision=0;
            if(GUI.enabled)RegisterHover(new Rect(x,y,452,52),L.T("help."+key));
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
        string InteractionHelp(int i)
        {
            string result=L.T("s.name."+i)+"\n"+L.T("s.recipe."+i)+"\n"+L.T("s.effect."+i);
            if(!G.city.ComboUnlocked(i))result+="\n"+L.F("ct.requires",L.T("ct.name."+G.city.ComboBuilding(i)),1);
            return result;
        }
        void Shade(){BeginInterfaceLayer();Box(new Rect(-margin,0,1600+2*margin,1000),new Color(.01f,.035f,.05f,.88f));}
        void PauseMenu()
        {
            Cabinet(new Rect(425,169,750,661));
            Small(470,208,660,L.F("day",G.day)+" / "+G.TimeLabel,mint);Text(470,253,660,60,L.T("paused"),39,ink,true,title);
            if(Btn(new Rect(470,351,660,55),L.T("resume"),true))G.paused=false;
            if(Btn(new Rect(470,422,322,52),L.T("options")))G.OpenOptions();
            if(Btn(new Rect(808,422,322,52),L.T("guide"))){guidePage=0;G.help=true;}
            if(Btn(new Rect(470,494,660,52),L.T("finish")))
            {
                if(G.Success)G.EndDay();
                else pending="end";
            }
            Text(470,572,660,90,L.T("menu.body"),19,muted);
            if(Btn(new Rect(470,676,660,54),L.T("menu")))pending="menu";
        }
        void Report()
        {
            Cabinet(new Rect(180,75,1240,850));
            Small(224,108,1100,L.F("report.title",G.day),mint);
            Color c=G.Defeat?red:G.Success?mint:gold;
            Text(224,153,1140,80,L.T(G.finished?(G.Defeat?"campaign.lost":"campaign.won"):(G.Success?"day.won":"day.lost")),34,c,true,title);
            Box(new Rect(224,242,1152,128),bg);Box(new Rect(224,242,4,128),c);Text(246,259,1106,100,G.finished&&!G.Defeat?L.T("c.extensionEnding."+Mathf.Clamp(G.story.ending,1,4)):G.day==20&&G.Success?L.T("c.extensionBridge"):G.OutcomeReason,21,ink);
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
        void Workshop(){CityScreen();}
        void Card(Rect r,string key,string desc,int cost,bool available,Action buy)
        {
            Box(r,bg);Border(r,line);Small(r.x+20,r.y+23,r.width-40,L.T(key),mint);Text(r.x+20,r.y+72,r.width-40,128,desc,21,ink);
            bool capped=key=="birdUpgrade"?G.birds.Count>=5:key=="lensUpgrade"?G.lens>=2:G.bunker>=2;
            string reason=capped?L.T("ui.maxUpgrade"):L.F("ui.needCredits",G.funds,cost);
            if(Btn(new Rect(r.x+20,r.yMax-66,r.width-40,43),L.F("buy",cost),false,available,desc+"\n"+(available?L.T("ui.ready"):reason),reason))buy();
        }
        void Guide()
        {
            Cabinet(new Rect(182,139,1236,722));
            Text(234,191,920,64,L.T("guide.title"),35,paper,true,title);
            if(Btn(new Rect(1160,190,200,52),L.T("close"),true))G.help=false;
            for(int i=0;i<6;i++)
            {
                string key="guide"+i;
                if(Btn(new Rect(234,291+i*82,350,67),L.T(key+".title"),guidePage==i,true,L.T(key+".title")))guidePage=i;
            }
            Text(638,300,706,88,L.T("guide"+guidePage+".title"),32,orange,true,title);
            Text(638,408,706,285,L.T("guide"+guidePage+".body"),23,ink);
            Text(638,723,706,94,L.T("shortcuts"),17,muted);
        }
        void Options()
        {
            Cabinet(new Rect(135,50,1330,900));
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
            Cabinet(new Rect(340,230,920,540));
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






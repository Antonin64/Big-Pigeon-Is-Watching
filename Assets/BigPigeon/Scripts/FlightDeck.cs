using UnityEngine;

namespace BigPigeon
{
    public enum Lesson { Off, Agent, Role, Sector, Scan, Target, Finish }

    public partial class PigeonGame
    {
        [System.NonSerialized] public bool guidedStart;
        [System.NonSerialized] public Lesson lesson;
        public bool Guiding => lesson != Lesson.Off;
        public bool LessonWaiting => Guiding && lesson != Lesson.Scan;

        void BeginLesson()
        {
            lesson = day == 1 && guidedStart ? Lesson.Agent : Lesson.Off;
            if (Guiding) Select(0);
        }

        public void PickAgent(int id)
        {
            Select(id);
            if (lesson == Lesson.Agent && id == 0) lesson = Lesson.Role;
        }

        public void PickRole(int id)
        {
            Preset(id);
            if (lesson == Lesson.Role && id == 0) lesson = Lesson.Sector;
        }

        public void PickSector(int id)
        {
            Sector(id);
            if (lesson == Lesson.Sector && id == 0) lesson = Lesson.Scan;
        }

        void CheckScan()
        {
            if (lesson != Lesson.Scan || !campaign.Done(0)) return;
            lesson = Lesson.Target;
            FocusOperation();
        }
    }

    public partial class BunkerTerminal
    {
        bool advanced;

        void Board()
        {
            float left = 40 - margin, right = 1560 + margin;
            float width = right - left;
            bool teaching = G.Guiding;
            if (teaching) { fullFeed = false; advanced = false; }
            Seal(left, 27, 46);
            Text(left+64, 33, 290, 45, L.F("day", G.day)+"   "+G.TimeLabel, 25, paper, true, title);
            if (!teaching)
            {
                Text(left+370, 38, 160, 34, G.funds+" cr", 21, G.funds<0?red:ink, true);
                Text(left+534, 38, 208, 36, L.T("c.food")+"  "+G.stock, 18, ink);
                Text(left+752, 38, 236, 36, L.T("threat")+"  "+Mathf.RoundToInt(G.threat*100)+"%", 17, G.threat>.6f?red:muted);
                if (Btn(new Rect(right-380, 25, 149, 51), L.T("ct.open"),false,true,L.T("ct.help.0"))) OpenCityView(0);
                if (Btn(new Rect(right-207, 25, 78, 51), "×"+G.speed)) G.speed=G.speed==1?2:G.speed==2?4:1;
            }
            if (Btn(new Rect(right-117, 25, 117, 51), L.T("pause"))) G.paused=true;

            Rect banner = new Rect(left, 98, width, 108);
            if (teaching) Coach(banner);
            else MissionPanel(banner);

            bool showOrders=!fullFeed && G.lesson!=Lesson.Agent;
            float feedWidth = showOrders ? width-524 : width;
            Feed(new Rect(left, 230, feedWidth, 558));
            CameraBar(new Rect(left, 788, feedWidth, 67));
            Roster(new Rect(left, 877, feedWidth, 90));
            if (showOrders) Orders(new Rect(right-500, 230, 500, 737));
        }

        void Coach(Rect r)
        {
            Box(r,panel);
            Box(new Rect(r.x,r.y,5,r.height),orange);
            int step=(int)G.lesson;
            Text(r.x+26,r.y+34,115,44,step+" / 6",27,orange,true,mono);
            Text(r.x+156,r.y+10,r.width-456,88,L.T("coach."+step),23,paper,true,null,TextAnchor.MiddleLeft);
            if(G.lesson==Lesson.Finish)
            {
                if(Btn(new Rect(r.xMax-270,r.y+22,248,64),L.T("finish"),true))G.EndDay();
            }
            else if(Btn(new Rect(r.xMax-270,r.y+26,248,56),L.T("coach.skip"),false,true,L.T("coach.skipHelp")))
                G.lesson=Lesson.Off;
        }

        void MissionPanel(Rect r)
        {
            var task=G.campaign.Current;
            bool photo=task!=null&&(G.campaign.Npc>=0||task.kind==TaskKind.Photo);
            bool choice=task!=null&&task.kind==TaskKind.Choice;
            Color accent=G.Success?mint:orange;
            Box(r,panel);
            Box(new Rect(r.x,r.y,5,r.height),accent);
            string progress=L.F("c.stage",Mathf.Min(G.progress+1,G.Mission.required),G.Mission.required);
            if(task!=null&&task.count>1)progress+="     "+G.campaign.stepValue+" / "+task.count;
            if(task!=null&&G.day<=6)
            {
                string role=task.kind==TaskKind.Collect?"thief":task.kind==TaskKind.Observe?"scout":task.kind==TaskKind.Explore?"explorer":null;
                if(role!=null)progress+="     /     "+L.T(role);
            }
            Text(r.x+24,r.y+13,r.width-550,26,progress,17,accent,true,mono);
            Text(r.x+24,r.y+42,r.width-550,60,G.Mission.goal,24,paper,true);
            RegisterHover(new Rect(r.x,r.y,r.width-540,r.height),G.campaign.Hint);
            float x=r.xMax-(photo||G.Success?496:240);
            if(Btn(new Rect(x,r.y+24,218,60),L.T("c.dossier"),choice))
            {
                operationTab=0;
                G.OpenOperations();
            }
            Rect action=new Rect(r.xMax-262,r.y+24,240,60);
            if(G.Success)
            {
                if(Btn(action,L.T("finish"),true))G.EndDay();
            }
            else if(photo&&Btn(action,L.T("ui.focusClue"),true,true,L.T("help.ui.focusClue")))G.FocusOperation();
        }

        void CameraBar(Rect r)
        {
            var b=G.birds[G.selected];
            Box(r,panel);
            bool inspecting=G.lesson==Lesson.Target;
            Text(r.x+20,r.y+19,r.width-365,38,inspecting?L.T("inspect"):G.lesson==Lesson.Finish?L.T("c.done"):L.T(b.status),19,inspecting?gold:ActionColor(b),true);
            float progress=G.extension.Controls(b)?G.extension.WorkProgress:b.ActionProgress;
            if(!G.LessonWaiting&&(G.extension.Controls(b)||b.activity==BirdActivity.Watching||b.activity==BirdActivity.Collecting))
                Bar(new Rect(r.x,r.y,r.width,5),progress,mint);
            if(b.activity==BirdActivity.Building&&G.tech.Job(b)!=null)
                Bar(new Rect(r.x,r.y,r.width,5),G.tech.Job(b).work/12f,gold);
            if(!G.Guiding)
            {
                if(Btn(new Rect(r.xMax-334,r.y+10,156,46),L.T("view.short")))G.ToggleView();
                if(Btn(new Rect(r.xMax-166,r.y+10,154,46),L.T(fullFeed?"reduce":"enlarge")))fullFeed=!fullFeed;
            }
        }

        void Roster(Rect r)
        {
            float w=(r.width-12*(G.birds.Count-1))/G.birds.Count;
            for(int i=0;i<G.birds.Count;i++)
            {
                var b=G.birds[i];
                Rect card=new Rect(r.x+i*(w+12),r.y,w,r.height);
                bool prompt=G.lesson==Lesson.Agent&&i==0;
                bool selected=i==G.selected;
                bool hover=GUI.enabled&&card.Contains(Event.current.mousePosition)&&!G.Guiding;
                Box(card,prompt?orange:hover?surface:panel);
                if(selected)Box(new Rect(card.x,card.y,w,4),prompt?paper:mint);
                Text(card.x+13,card.y+15,w-26,32,(i+1)+"   "+b.name,20,prompt?bg:ink,true);
                string location=b.caught>0?L.T("offline"):L.Sector(b.sector);
                Text(card.x+13,card.y+49,w-26,37,location,16,prompt?bg:b.caught>0?red:muted);
                string info=b.name+"  /  "+L.Sector(b.sector)+"\n"+L.F("energy",Mathf.RoundToInt(b.energy*100))+"   "+L.F("c.exposure",Mathf.RoundToInt(b.exposure*100));
                if((!G.Guiding||prompt)&&Hotspot(card,b.name,info))G.PickAgent(i);
            }
        }

        void Orders(Rect r)
        {
            var b=G.birds[G.selected];
            float x=r.x+24;
            Box(r,panel);
            Text(x,258,452,55,b.name,32,paper,true,title);
            if(G.Guiding)
            {
                Text(x,318,452,85,G.Mission.goal,19,mint,true);
                Text(x,759,452,154,L.T(G.LessonWaiting?"coach.held":"coach.live"),19,muted);
            }
            else
            {
                Text(x,327,215,36,L.F("energy",Mathf.RoundToInt(b.energy*100)),18,ink);
                Text(x+235,327,217,36,L.F("c.exposure",Mathf.RoundToInt(b.exposure*100)),18,ink);
                Bar(new Rect(x,369,215,6),b.energy,b.energy<.25f?red:mint);
                Bar(new Rect(x+235,369,217,6),b.exposure,b.exposure>.65f?red:gold);
            }
            if(advanced) BehaviorControls(x,422,452);
            else
            {
                if(!G.Guiding||G.lesson>=Lesson.Role)
                {
                    Text(x,422,452,35,L.T("deck.role"),20,muted,true);
                    ChoiceRow(x,469,true);
                }
                if(!G.Guiding||G.lesson>=Lesson.Sector)
                {
                    Text(x,570,452,35,L.T("sector"),20,muted,true);
                    ChoiceRow(x,617,false);
                }
            }
            if(G.Guiding)return;
            if(Btn(new Rect(x,751,452,51),L.T(advanced?"deck.basic":"deck.tune"),false,true,L.T("deck.tuneHelp")))advanced=!advanced;
            Box(new Rect(x,835,452,1),line);
            ActionButton(new Rect(x,872,220,60),"ui.recall",InterfaceAction.Recall,()=>G.Recall());
            if(Btn(new Rect(x+232,872,220,60),L.T("ct.loadout"),false,true,L.T("ct.help.loadout")))OpenCityView(1);
        }

        void ChoiceRow(float x,float y,bool role)
        {
            var b=G.birds[G.selected];
            float strongest=Mathf.Max(b.spy,b.steal,b.curiosity);
            int preferred=strongest==b.spy?0:strongest==b.steal?1:2;
            if(Mathf.Max(b.construction,b.combat,b.support)>strongest)preferred=-1;
            for(int i=0;i<3;i++)
            {
                string key=role?(i==0?"scout":i==1?"thief":"explorer"):"sector"+i;
                bool prompt=i==0&&G.lesson==(role?Lesson.Role:Lesson.Sector);
                bool chosen=(role?preferred:b.sector)==i;
                if(G.Guiding && G.lesson>(role?Lesson.Role:Lesson.Sector))
                {
                    if(chosen)Text(x,y,452,62,L.T(key),22,mint,true);
                    continue;
                }
                bool active=G.Guiding?prompt:chosen;
                if(Btn(new Rect(x+i*154,y,144,67),L.T(key),active,!G.Guiding||prompt,L.T("help."+key),selection:!G.Guiding))
                {
                    if(role)G.PickRole(i);
                    else G.PickSector(i);
                }
            }
        }
    }
}

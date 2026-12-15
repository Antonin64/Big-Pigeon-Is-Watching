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
            Metal(new Rect(CanvasBounds.x-12,-12,CanvasBounds.width+24,104),false);
            Seal(left, 19, 54);
            Text(left+68, 14, 190, 40, L.F("day", G.day), 30, paper, false, title);
            Text(left+68, 50, 190, 32, G.TimeLabel, 23, gold, true, mono);
            if (!teaching)
            {
                Readout(new Rect(left+262, 16, 140, 60), L.T("hud.funds"), G.funds+" cr", G.funds<0?red:gold);
                Readout(new Rect(left+414, 16, 140, 60), L.T("c.food"), G.stock.ToString(), mint);
                Meter(new Rect(left+566, 14, 124, 64), G.threat);
                Text(left+700, 18, 150, 28, L.T("threat"), 16, muted);
                Text(left+700, 46, 130, 32, Mathf.RoundToInt(G.threat*100)+" %", 25, G.threat>.6f?red:ink, true, mono);
                CityShortcuts(left+862, right-232);
                if (Btn(new Rect(right-217, 19, 84, 52), "×"+G.speed)) G.speed=G.speed==1?2:G.speed==2?4:1;
            }
            if (Btn(new Rect(right-119, 19, 119, 52), L.T("pause"))) G.paused=true;

            Rect banner = new Rect(left, 108, width, 98);
            if (teaching) Coach(banner);
            else MissionPanel(banner);

            bool showOrders=!fullFeed && G.lesson!=Lesson.Agent;
            float feedWidth = showOrders ? width-520 : width;
            var view=new Rect(left+14, 236, feedWidth-28, 540);
            Feed(view);
            TubeBezel(view);
            CameraBar(new Rect(left, 798, feedWidth, 64));
            Roster(new Rect(left, 876, feedWidth, 100));
            if (showOrders) Orders(new Rect(right-500, 222, 500, 754));
        }

        // Each city screen is one click away, no agent needed.
        static readonly (string label, string help, int mode)[] cityShortcuts =
            { ("ct.map", "ct.help.2", 2), ("ct.buildings", "ct.help.0", 0), ("t.technologies", "t.progression", 3), ("t.sites", "t.sitesHelp", 4) };

        void CityShortcuts(float from, float to)
        {
            float gap = 8, width = (to - from - gap * (cityShortcuts.Length - 1)) / cityShortcuts.Length;
            for (int i = 0; i < cityShortcuts.Length; i++)
            {
                var s = cityShortcuts[i];
                if (Btn(new Rect(from + i * (width + gap), 19, width, 52), L.T(s.label), false, true, L.T(s.help))) OpenCityView(s.mode);
            }
        }

        // Continuous teletype form, with its sprocket holes.
        void Teletype(Rect r)
        {
            PaperSheet(r);
            for(int s=0;s<2;s++)
            {
                float x=s==0?r.x+8:r.xMax-16;
                for(float y=r.y+9;y<r.yMax-8;y+=18)Disc(new Rect(x,y,8,8),PigeonWorld.Hex("3A3B30"));
                Box(new Rect(s==0?r.x+24:r.xMax-25,r.y,1,r.height),new Color(line.r,line.g,line.b,.45f));
            }
        }

        void Coach(Rect r)
        {
            var previous=Use(Sheet);
            Teletype(r);
            int step=(int)G.lesson;
            Text(r.x+44,r.y+30,96,44,step+" / 6",28,red,true,mono);
            Text(r.x+150,r.y+6,r.width-470,86,L.T("coach."+step),24,ink,true,null,TextAnchor.MiddleLeft);
            if(G.lesson==Lesson.Finish)
            {
                if(Btn(new Rect(r.xMax-290,r.y+18,248,62),L.T("finish"),true))G.EndDay();
            }
            else if(Btn(new Rect(r.xMax-290,r.y+21,248,56),L.T("coach.skip"),false,true,L.T("coach.skipHelp")))
                G.lesson=Lesson.Off;
            Use(previous);
        }

        void MissionPanel(Rect r)
        {
            var previous=Use(Sheet);
            var task=G.campaign.Current;
            bool photo=task!=null&&(G.campaign.Npc>=0||task.kind==TaskKind.Photo);
            bool choice=task!=null&&task.kind==TaskKind.Choice;
            Teletype(r);
            string progress=L.F("c.stage",Mathf.Min(G.progress+1,G.Mission.required),G.Mission.required);
            if(task!=null&&task.count>1)progress+="     "+G.campaign.stepValue+" / "+task.count;
            if(task!=null&&G.day<=6)
            {
                string role=task.kind==TaskKind.Collect?"thief":task.kind==TaskKind.Observe?"scout":task.kind==TaskKind.Explore?"explorer":null;
                if(role!=null)progress+="     /     "+L.T(role);
            }
            Text(r.x+42,r.y+10,r.width-590,26,progress,18,G.Success?mint:red,true,mono);
            Text(r.x+42,r.y+36,r.width-590,58,G.Mission.goal,25,ink,true);
            RegisterHover(new Rect(r.x,r.y,r.width-570,r.height),G.campaign.Hint);
            float x=r.xMax-(photo||G.Success?522:280);
            if(Btn(new Rect(x,r.y+19,226,60),L.T("c.dossier"),choice))
            {
                operationTab=0;
                G.OpenOperations();
            }
            Rect action=new Rect(r.xMax-282,r.y+19,240,60);
            if(G.Success)
            {
                if(Btn(action,L.T("finish"),true))G.EndDay();
            }
            else if(photo&&Btn(action,L.T("ui.focusClue"),true,true,L.T("help.ui.focusClue")))G.FocusOperation();
            Use(previous);
        }

        void CameraBar(Rect r)
        {
            var b=G.birds[G.selected];
            Metal(r,false);
            bool inspecting=G.lesson==Lesson.Target;
            float screen=r.width-(G.Guiding?24:362);
            Well(new Rect(r.x+12,r.y+9,screen,46));
            Text(r.x+28,r.y+19,screen-32,30,inspecting?L.T("inspect"):G.lesson==Lesson.Finish?L.T("c.done"):L.T(b.status),20,inspecting?gold:ActionColor(b),true,mono);
            float progress=G.extension.Controls(b)?G.extension.WorkProgress:b.ActionProgress;
            var meter=new Rect(r.x+17,r.y+50,screen-10,3);
            if(!G.LessonWaiting&&(G.extension.Controls(b)||b.activity==BirdActivity.Watching||b.activity==BirdActivity.Collecting))
                Bar(meter,progress,mint);
            if(b.activity==BirdActivity.Building&&G.tech.Job(b)!=null)
                Bar(meter,G.tech.Job(b).work/12f,gold);
            if(!G.Guiding)
            {
                if(Btn(new Rect(r.xMax-334,r.y+9,154,44),L.T("view.short")))G.ToggleView();
                if(Btn(new Rect(r.xMax-168,r.y+9,154,44),L.T(fullFeed?"reduce":"enlarge")))fullFeed=!fullFeed;
            }
        }

        // One index card per agent, each with its own live picture.
        void Roster(Rect r)
        {
            var previous=Use(Sheet);
            float w=(r.width-12*(G.birds.Count-1))/G.birds.Count;
            for(int i=0;i<G.birds.Count;i++)
            {
                var b=G.birds[i];
                bool prompt=G.lesson==Lesson.Agent&&i==0,selected=i==G.selected;
                Rect card=new Rect(r.x+i*(w+12),selected?r.y-4:r.y+4,w,r.height-4);
                bool hover=GUI.enabled&&card.Contains(Event.current.mousePosition)&&!G.Guiding;
                PaperSheet(card,prompt&&Blink(1.1f)?highlighter:selected||hover?PigeonWorld.Hex("F5EFDC"):PigeonWorld.Hex("CFC29E"));
                if(selected)Box(new Rect(card.x,card.y,w,5),enamel);
                float photo=w>300?126:w>250?92:72;
                Print(new Rect(card.x+9,card.y+13,photo,card.height-23),b.caught>0?null:b.feed,0);
                float x=card.x+photo+20,room=w-photo-28;
                Text(x,card.y+12,room,44,(i+1)+"  "+b.name,21,ink,true);
                Text(x,card.y+(w>300?44:54),room,w>300?44:36,b.caught>0?L.T("offline"):L.Sector(b.sector),16,b.caught>0?red:muted);
                string info=b.name+"  /  "+L.Sector(b.sector)+"\n"+L.F("energy",Mathf.RoundToInt(b.energy*100))+"   "+L.F("c.exposure",Mathf.RoundToInt(b.exposure*100));
                if((!G.Guiding||prompt)&&Hotspot(card,b.name,info))G.PickAgent(i);
            }
            Use(previous);
        }

        void Orders(Rect r)
        {
            var b=G.birds[G.selected];
            float x=r.x+24;
            var previous=Use(Sheet);
            Round(new Rect(r.x+26,r.y-12,170,30),manila,6);
            PaperSheet(r);
            PersonnelFile(r,x,b);
            Use(previous);
        }

        // Personnel file of the selected agent.
        void PersonnelFile(Rect r,float x,BirdState b)
        {
            Text(x,r.y+20,306,62,b.name,36,ink,false,title);
            Print(new Rect(r.xMax-146,r.y+12,120,78),b.caught>0?null:b.feed,2.5f);
            PaperClip(r.xMax-96,r.y-12);
            if(G.Guiding)
            {
                Text(x,326,452,85,G.Mission.goal,20,mint,true);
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
                    Text(x,422,452,35,L.T("deck.role"),19,muted,true,mono);
                    ChoiceRow(x,469,true);
                }
                if(!G.Guiding||G.lesson>=Lesson.Sector)
                {
                    Text(x,570,452,35,L.T("sector"),19,muted,true,mono);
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
                    if(chosen){Text(x+34,y,418,62,L.T(key),24,ink,true);Box(new Rect(x,y+3,22,22),ink);}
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

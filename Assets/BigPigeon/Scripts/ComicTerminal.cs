using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        void ComicOverlay(Rect view,BirdState bird,bool interactive)
        {
            var c=G.comic;if(c==null||!c.Enabled)return;
            float w=Mathf.Min(610,view.width-195);float h=c.Mode==ComicMode.Impostor&&!c.Exposed?132:76;
            Rect card=new Rect(view.x+12,view.y+12,w,h);Round(card,new Color(.04f,.055f,.035f,.93f),5);Outline(card,line,1.5f,5);
            string status=c.Resolved?L.T("j.hud.done"):c.EscortMode?L.F("j.hud.escort",Mathf.RoundToInt(c.Health),Mathf.RoundToInt(c.RouteProgress*100),L.T("ct.zone."+c.Sector)):
                L.F(c.Mode==ComicMode.FryKing&&c.Bribes<3?"j.hud.king":c.Mode==ComicMode.Impostor&&!c.Exposed?"j.hud.crowd":"j.hud.chase",Mathf.CeilToInt(c.EscapeLeft),c.Bribes,L.T("ct.zone."+c.Sector));
            Text(card.x+12,card.y+9,w-24,36,status,17,c.Resolved?mint:gold,true);
            float value=c.EscortMode?c.Health/100:c.Mode==ComicMode.FryKing&&c.Bribes<3?c.Bribes/3f:c.Mode==ComicMode.Impostor&&!c.Exposed&&c.SelectedSuspect>=0?c.Evidence(c.SelectedSuspect):c.EscapeLeft/(c.Mode==ComicMode.FryKing?110:c.Mode==ComicMode.Impostor?100:90);
            Bar(new Rect(card.x+12,card.y+48,w-24,4),value,c.EscortMode&&c.Health<35?red:mint);
            if(c.Mode==ComicMode.Impostor&&!c.Exposed)
            {
                Text(card.x+12,card.y+63,w-190,57,c.SelectedSuspect<0?L.T("j.selectHelp"):L.F("j.suspect",c.SelectedSuspect+1,c.Clue(c.SelectedSuspect)),15,ink);
                bool can=interactive&&c.SelectedSuspect>=0&&c.Evidence(c.SelectedSuspect)>=1;
                if(Btn(new Rect(card.xMax-165,card.y+76,151,41),L.T("j.accuse"),false,can,L.T("j.accuseHelp"),L.T("j.observeFirst")))c.Accuse();
            }
            else Text(card.x+12,card.y+56,w-24,20,L.T(c.Resolved?"j.safe":c.EscortMode?"j.short.escort":c.Mode==ComicMode.FryKing&&c.Bribes<3?"j.short.king":"t.shortFight"),13,muted);
            if(Btn(new Rect(view.xMax-175,view.y+12,161,38),L.T("j.focus"),false,interactive,L.T("j.focusHelp"),L.T("ui.resumeFirst")))
            {
                var task=G.campaign;for(int i=0;i<task.Total;i++)if(task.Active(i)&&c.Handles(task.tasks[i].kind)){task.FocusTask(i);break;}G.FocusOperation();
            }
            if(c.Mode==ComicMode.Impostor&&!c.Exposed)
            {
                // Near silhouettes are processed first; an overlapping distant hitbox cannot steal a click.
                var order=new System.Collections.Generic.List<int>();for(int i=0;i<c.Crowd.Count;i++)order.Add(i);
                order.Sort((a,b)=>Vector3.Distance(bird.body.position,c.Crowd[a].position).CompareTo(Vector3.Distance(bird.body.position,c.Crowd[b].position)));
                foreach(int i in order)
                {
                    Rect hit;if(Vector3.Distance(bird.body.position,c.Crowd[i].position)>24+G.lens*6||!SubjectBounds(bird.camera,c.Crowd[i],2.31f,view,out hit))continue;
                    Rect badge=new Rect(Mathf.Clamp(hit.center.x-22,view.x+4,view.xMax-48),Mathf.Clamp(hit.y-33,card.yMax+6,view.yMax-70),44,28);
                    Box(badge,i==c.SelectedSuspect?gold:panel);Text(badge.x+8,badge.y+3,30,23,(i+1).ToString(),17,i==c.SelectedSuspect?bg:ink,true);
                    Bar(new Rect(badge.x,badge.yMax+2,44,3),c.Evidence(i),mint);
                    if(i==c.SelectedSuspect)Border(hit,gold);
                    if(interactive&&(Hotspot(badge,L.F("j.person",i+1),L.T("j.selectHelp"))||GUI.Button(hit,GUIContent.none,GUIStyle.none)))c.SelectSuspect(i);
                }
            }
            else
            {
                Rect carrier;
                if(c.Carrier!=null&&SubjectBounds(bird.camera,c.Carrier,2.5f,view,out carrier))
                {
                    Border(carrier,mint);
                    float y=Mathf.Clamp(carrier.y-27,card.yMax+8,view.yMax-63);
                    float x=Mathf.Clamp(carrier.x,view.x+4,view.xMax-114);
                    Box(new Rect(x,y,110,24),panel);Text(x+5,y+2,100,23,L.T("j.carrier"),15,mint,true);
                }
                foreach(var duck in c.ducks)
                {
                    Rect hit;if(!duck.active||duck.defeated||!SubjectBounds(bird.camera,duck.body,1.35f,view,out hit))continue;
                    Bar(new Rect(hit.x,Mathf.Max(card.yMax+5,hit.y-7),hit.width,4),duck.health/(c.Mode==ComicMode.FryKing?4f:c.EscortMode?2f:3f),duck.stun>0?gold:red);
                }
            }
            RegisterHover(card,L.T("b.problem."+G.day));
        }
    }
}

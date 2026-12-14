using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        void ExpansionOverlay(Rect view,BirdState bird)
        {
            var x=G.extension;float width=Mathf.Min(680,view.width-195);
            Rect r=new Rect(view.x+12,view.y+12,width,126);Round(r,new Color(.04f,.055f,.035f,.93f),5);Outline(r,line,1.5f,5);
            Text(r.x+12,r.y+9,width-24,29,G.Success?L.T("x.completed"):x.StateText,17,G.Success?mint:gold,true);
            int phase=Mathf.Clamp(x.Phase,0,2);
            string roles=string.Join(" + ",x.RequiredRoles.Select(RoleName).Distinct().ToArray());
            Text(r.x+12,r.y+43,width-24,33,L.F("x.roles",roles),15,ink);
            if(x.WorkProgress>0)Bar(new Rect(r.x+12,r.y+79,width-24,3),x.WorkProgress,gold);
            for(int i=0;i<3;i++)
            {
                float w=(width-44)/3,px=r.x+12+i*(w+10);
                float count=x.GoalCount(i),value=Mathf.Min(count,x.Value(i));
                Bar(new Rect(px,r.y+91,w,5),value/Mathf.Max(1,count),i==phase?gold:mint);
                Text(px,r.y+103,w,20,(i+1)+" · "+value.ToString("0.#")+" / "+count.ToString("0.#"),12,i==phase?gold:muted);
            }
            if(Btn(new Rect(view.xMax-173,view.y+12,159,38),L.T("x.focus"),false,!G.InputBlocked,L.T("x.focusHelp"),L.T("ui.resumeFirst")))G.FocusOperation();
            RegisterHover(r,G.campaign.Hint);
        }
        string RoleName(int action)
        {
            return L.T(action==0?"scout":action==1?"thief":action==2?"explorer":action==4?"t.role.0":action==5?"t.role.1":action==6?"t.role.2":"recall");
        }
    }
}

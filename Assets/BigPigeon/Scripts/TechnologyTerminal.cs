using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        int behaviorTab,technologySelected,fieldSelected;
        void BehaviorControls(float x,float y,float width)
        {
            var b=G.birds[G.selected];
            if(Btn(new Rect(x,y,(width-10)/2,31),L.T("t.base"),behaviorTab==0,true,L.T("t.baseHelp")))behaviorTab=0;
            if(Btn(new Rect(x+(width+10)/2,y,(width-10)/2,31),L.T("t.talents"),behaviorTab==1,true,L.T("t.talentsHelp")))behaviorTab=1;
            for(int i=0;i<3;i++)
            {
                int preset=behaviorTab==0?i:i+3,tech=i==0?0:i==1?1:3;
                bool unlocked=behaviorTab==0||G.tech.Known(tech);
                string key=behaviorTab==0?new[]{"scout","thief","explorer"}[i]:"t.role."+i;
                bool active=behaviorTab==0?b.action==i:preset==3?b.construction>.8f:preset==4?b.combat>.8f:b.support>.8f;
                if(Btn(new Rect(x+i*(width+10)/3,y+42,(width-20)/3,34),L.T(key),active,unlocked,behaviorTab==0?HelpFor(L.T(key)):L.T("t.behavior."+i),L.F("t.arrives",PigeonTechnology.Days[tech])))G.Preset(preset);
            }
            float sy=y+90;
            if(behaviorTab==0)
            {
                AgentSlider(x,sy,"spy",ref b.spy,mint,1);AgentSlider(x,sy+55,"steal",ref b.steal,gold,2);AgentSlider(x,sy+110,"curiosity",ref b.curiosity,mint,3);
            }
            else
            {
                TalentSlider(x,sy,0,"construction",ref b.construction,gold,41);
                TalentSlider(x,sy+55,1,"combat",ref b.combat,red,42);
                TalentSlider(x,sy+110,3,"support",ref b.support,mint,43);
            }
            AgentSlider(x,sy+165,"risk",ref b.risk,red,4);
        }
        void TalentSlider(float x,float y,int tech,string key,ref float value,Color color,int id)
        {
            if(G.tech.Known(tech)){AgentSlider(x,y,key,ref value,color,id);return;}
            Text(x,y,300,27,L.T("ct.bar."+key),15,muted);Text(x+306,y,146,27,L.F("t.arrives",PigeonTechnology.Days[tech]),14,gold);
            Bar(new Rect(x,y+36,452,3),0,muted);RegisterHover(new Rect(x,y,452,49),L.T("t.desc."+tech));
        }
        void Technologies()
        {
            for(int id=0;id<8;id++)
            {
                float x=140+(id%2)*432,y=207+(id/2)*151;Rect r=new Rect(x,y,414,137);
                bool known=G.tech.Known(id);Box(r,bg);Border(r,id==technologySelected?gold:known?mint:line);
                Glyph(new Rect(x+14,y+22,43,43),id==0||id==2||id==5?3:id==1||id==7?12:id==3||id==6?4:1,known?mint:muted);
                Text(x+72,y+17,325,50,L.T("t.name."+id),21,ink,true);
                Text(x+72,y+82,325,40,known?L.T("t.known"):G.day<PigeonTechnology.Days[id]?L.F("t.arrives",PigeonTechnology.Days[id]):L.F("t.researchPrice",PigeonTechnology.Prices[id]),15,known?mint:gold);
                if(Hotspot(r,L.T("t.name."+id),L.T("t.desc."+id)))technologySelected=id;
            }
            int selected=technologySelected;var state=G.tech.CanResearch(selected);
            Text(1050,228,388,82,L.T("t.name."+selected),27,ink,true,title);
            Text(1050,333,388,232,L.T("t.desc."+selected),19,ink);
            Text(1050,594,388,70,PigeonTechnology.Prices[selected]==0?L.T("t.automatic"):state.allowed?L.T("ct.ready"):state.Message,17,gold);
            if(Btn(new Rect(1050,697,388,54),G.tech.Known(selected)?L.T("t.known"):L.F("t.researchPrice",PigeonTechnology.Prices[selected]),true,state.allowed&&PigeonTechnology.Prices[selected]>0,L.T("t.desc."+selected),state.Message))G.tech.Research(selected);
            if(Btn(new Rect(1050,780,388,49),L.T("t.sites"),false,G.tech.Known(0),L.T("t.sitesHelp"),L.F("t.arrives",4)))cityMode=4;
            Text(140,840,854,47,L.T("t.progression"),16,mint);
        }
        void FieldConstruction()
        {
            var b=G.birds[G.selected];Rect map=new Rect(140,207,854,620);DrawMap(map,false,true);
            foreach(var site in G.tech.sites)
            {
                var p=CityMapProjection.Project(map,site.position,true);Rect r=new Rect(p.x-24,p.y-24,48,48);
                Box(r,site.built?line:bg);Border(r,fieldSelected==site.id?gold:site.built?mint:line);Glyph(new Rect(r.x+9,r.y+5,30,30),site.built?site.plan==0?0:site.plan==1?6:5:3,site.built?mint:gold);
                Text(r.x+4,r.y+31,40,20,(site.id+1).ToString(),12,ink);
                if(site.paid&&!site.built)Bar(new Rect(r.x,r.yMax+3,48,4),site.work/12,gold);
                if(Hotspot(r,L.F("t.site",site.id+1),L.T("t.sitesHelp")))fieldSelected=site.id;
            }
            Text(1050,225,388,46,L.T("t.sites"),28,ink,true,title);
            Text(1050,285,388,38,L.F("t.materials",G.tech.materials),22,gold,true);
            float width=(388-(G.birds.Count-1)*8)/G.birds.Count;
            for(int i=0;i<G.birds.Count;i++)if(Btn(new Rect(1050+i*(width+8),340,width,37),(i+1).ToString(),G.selected==i,true,G.birds[i].name))G.Select(i);
            Text(1050,393,388,29,b.name,22,mint,true);
            var assignment=G.tech.AssignedSite(b);Text(1050,423,388,21,assignment==null?L.T("t.unassigned"):L.F("t.assigned",assignment.id+1),13,muted);
            for(int plan=0;plan<3;plan++)
            {
                int choice=plan;bool known=G.tech.PlanKnown(plan);
                if(Btn(new Rect(1050,445+plan*54,388,44),L.F("t.planPrice",L.T("t.plan."+plan),G.tech.Cost(plan)),b.buildPlan==plan,known,L.T("t.planEffect."+plan),L.F("t.arrives",plan==0?4:10)))b.buildPlan=choice;
            }
            Text(1050,621,388,80,L.T("t.planEffect."+b.buildPlan),16,ink);
            var siteSelected=G.tech.sites.Count>fieldSelected?G.tech.sites[fieldSelected]:null;
            string info=siteSelected==null?L.F("t.arrives",4):siteSelected.paid?L.F("t.siteProgress",siteSelected.id+1,L.T("t.plan."+siteSelected.plan),siteSelected.built?100:Mathf.RoundToInt(siteSelected.work/12*100)):L.F("t.site",siteSelected.id+1);
            Text(1050,704,388,48,info,17,gold);
            if(Btn(new Rect(1050,757,388,49),L.T("t.assignBuilder"),true,siteSelected!=null&&!siteSelected.built,L.T("t.assignHelp"),info))G.tech.AssignSite(b,fieldSelected,b.buildPlan);
            if(Btn(new Rect(1050,819,388,35),L.T("t.autoSite"),false,G.tech.Known(0)&&G.tech.NearestSite(b)!=null,L.T("t.autoHelp"),L.T("t.action.noSite")))G.tech.AssignNearest(b);
            Text(140,840,854,49,L.T("t.fieldDuration"),16,mint);
        }
        void ConstructionMarkers(Rect view,BirdState b)
        {
            if(b.action!=4||G.extension.Controls(b))return;var site=G.tech.Job(b);if(site==null)return;Rect hit;
            if(!SubjectBounds(b.camera,site.root,1.6f,view,out hit))return;
            Border(hit,gold);Bar(new Rect(hit.x,hit.yMax-5,hit.width,4),site.work/12,gold);
        }
    }
}

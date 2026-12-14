using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        void CityScreen()
        {
            Backdrop();Metal(new Rect(100,60,1400,880));
            Text(140,84,920,56,L.T("ct.title"),38,ink,false,title);
            Well(new Rect(1110,92,194,46));Text(1122,98,170,36,G.funds+" cr",26,gold,true,mono,TextAnchor.MiddleRight);
            if(Btn(new Rect(1320,96,138,42),L.T("close"),false,true,L.T("help.close")))G.CloseCity();
            string[] tabs={"ct.buildings","ct.loadout","ct.map","t.technologies","t.sites"};
            for(int i=0;i<5;i++)if(Btn(new Rect(140+i*218,151,204,38),L.T(tabs[i]),cityMode==i,true,L.T(i<3?"ct.help."+i:i==3?"t.progression":"t.sitesHelp")))cityMode=i;
            Well(new Rect(1030,207,428,660));
            if(cityMode==3)Technologies();else if(cityMode==4)FieldConstruction();else if(cityMode==1)CityEquipment();else
            {
                Rect map=new Rect(140,207,854,620);DrawMap(map,cityMode==2,true);
                for(int i=0;i<12;i++)
                {
                    Vector2 p=CityMapProjection.Project(map,CitySystem.Positions[i],true);
                    if(cityMode==0&&(i==citySelected||G.city.Parent(i)==citySelected&&G.city.Level(i)==0))
                    {
                        Vector2 parent=CityMapProjection.Project(map,CitySystem.Positions[G.city.Parent(i)],true);
                        if(i!=0)Segment(parent,p,2,G.city.Level(G.city.Parent(i))>0?mint:line);
                    }
                }
                for(int i=0;i<12;i++)CityNode(map,i,cityMode==0);
                if(cityMode==0)CityBuildingDetails();else CityDeployment();
                Text(140,845,854,48,L.T(cityMode==0?"ct.help.cityMap":"ct.help.map"),16,muted);
            }
            Text(140,909,1310,23,L.T(G.running?"ct.paused":"ct.between"),13,muted);
        }
        void CityNode(Rect map,int id,bool clickable)
        {
            Vector2 p=CityMapProjection.Project(map,CitySystem.Positions[id],true);int level=G.city.Level(id);
            float size=level>0?40:56;Rect r=new Rect(p.x-size/2,p.y-size/2,size,size);bool selected=citySelected==id;
            bool hover=r.Contains(Event.current.mousePosition);
            if(!clickable&&level==0)return;
            Box(new Rect(r.x+4,r.y+6,r.width,r.height),new Color(0,0,0,.28f));
            Box(r,level>0?PigeonWorld.Hex("47665B"):PigeonWorld.Hex("303F3C"));Border(r,clickable&&selected?gold:level>0?mint:line);
            Glyph(new Rect(r.x+7,r.y+5,r.width-14,r.height-12),id,level>0?ink:muted);
            if(level>0)
            {
                Disc(new Rect(r.xMax-13,r.y-7,22,22),gold);Text(r.xMax-7,r.y-4,17,22,level.ToString(),13,bg,true);
            }
            else
            {
                Box(new Rect(r.xMax-13,r.y-3,15,13),line);Disc(new Rect(r.xMax-11,r.y-8,11,11),muted);Box(new Rect(r.xMax-9,r.y-6,7,8),panel);
            }
            if(clickable)
            {
                string help=L.T("ct.name."+id)+"\n"+G.city.Effect(id,Mathf.Min(CitySystem.Max[id],level+1))+"\n"+G.city.CanUpgrade(id).Message;
                if(Hotspot(r,L.T("ct.name."+id),help))citySelected=id;
                if(selected){var name=new Rect(p.x-84,p.y+33,168,43);Round(name,new Color(.04f,.06f,.04f,.8f),3);Text(name.x+6,name.y,name.width-12,name.height,L.T("ct.name."+id),16,gold,true,null,TextAnchor.MiddleCenter);}
            }
        }
        void CityBuildingDetails()
        {
            float x=1050;int id=citySelected,level=G.city.Level(id);var state=G.city.CanUpgrade(id);
            Text(x,228,388,68,L.T("ct.name."+id),27,ink,true,title);
            for(int i=0;i<CitySystem.Max[id];i++)Box(new Rect(x+i*36,306,27,7),i<level?mint:line);
            Glyph(new Rect(x,340,76,76),id,level>0?mint:muted);
            Text(x+94,338,294,110,level>0?G.city.Effect(id,level):L.T("ct.empty"),17,ink);
            if(level<CitySystem.Max[id]){Small(x,476,388,L.T("ct.next"),gold);Text(x,513,388,110,G.city.Effect(id,level+1),18,ink);}
            if(level<CitySystem.Max[id])Text(x,641,388,67,state.allowed?L.T("ct.ready"):state.Message,16,state.allowed?mint:gold);
            if(Btn(new Rect(x,736,388,55),level>=CitySystem.Max[id]?L.T("ct.max"):L.F(level==0?"ct.build":"ct.upgrade",G.city.Cost(id)),true,state.allowed,G.city.Effect(id,Mathf.Min(CitySystem.Max[id],level+1)),state.Message))G.city.Upgrade(id);
            Text(x,812,388,38,L.T("ct.permanent"),14,muted);
        }
        void CityDeployment()
        {
            Text(1050,228,388,51,L.T("ct.deploy"),27,ink,true,title);
            for(int i=0;i<G.birds.Count;i++)
            {
                float y=305+i*90;bool selected=G.selected==i;
                Box(new Rect(1050,y,388,77),selected?line:panel);Border(new Rect(1050,y,388,77),selected?gold:line);
                Seal(1063,y+12,42);
                Text(1120,y+12,305,30,G.birds[i].name,20,ink,true);
                Text(1120,y+43,305,25,L.Sector(G.birds[i].sector),14,muted);
                if(Hotspot(new Rect(1050,y,388,77),G.birds[i].name,L.T("ct.selectAgent")))G.Select(i);
            }
            Text(1050,796,388,60,L.T("ct.help.map"),16,mint);
        }
        void CityEquipment()
        {
            var b=G.birds[G.selected];float width=(830-(G.birds.Count-1)*12)/G.birds.Count;
            for(int i=0;i<G.birds.Count;i++)if(Btn(new Rect(152+i*(width+12),216,width,43),(i+1).ToString(),G.selected==i,true,G.birds[i].name))G.Select(i);
            Text(152,278,830,40,b.name,28,ink,true,title);
            Box(new Rect(152,330,830,290),bg);
            G.city.ShowAgent(b);if(G.city.mapView!=null)GUI.DrawTexture(new Rect(154,332,826,286),G.city.mapView,ScaleMode.StretchToFill,false);
            Text(164,339,760,25,L.T("ct.preview"),13,muted);
            int[] items={b.utility,b.weapon};
            for(int slot=0;slot<2;slot++)
            {
                float x=238+slot*365;Rect r=new Rect(x,662,278,126);
                Box(r,bg);Border(r,line);GearGlyph(new Rect(x+18,680,56,56),items[slot],items[slot]>0?gold:muted);
                Text(x+89,681,178,43,L.T("ct.gear."+items[slot]),17,ink,true);
                float cooldown=slot==0?b.utilityCooldown:b.weaponCooldown;
                if(cooldown>0){Bar(new Rect(x+89,739,158,4),1-Mathf.Clamp01(cooldown/25),gold);Text(x+89,750,158,25,Mathf.CeilToInt(cooldown)+" s",14,gold);}
                RegisterHover(r,L.T(items[slot]>0?"ct.gearEffect."+items[slot]:"ct.emptySlot")+(items[slot]>=5?"\n"+L.T("ct.fireConditions"):""));
            }
            Text(152,820,830,50,L.T("ct.auto"),17,mint);
            Text(1050,228,388,55,L.T("ct.loadout"),27,ink,true,title);
            for(int gear=1;gear<=6;gear++)
            {
                float x=1050+((gear-1)%3)*134,y=304+((gear-1)/3)*102;bool unlocked=G.city.GearUnlocked(gear);
                Rect r=new Rect(x,y,120,88);bool equipped=gear==b.utility||gear==b.weapon;
                Box(r,equipped?line:panel);Border(r,gearSelected==gear?gold:equipped?mint:line);
                GearGlyph(new Rect(x+39,y+10,42,38),gear,unlocked?ink:muted);
                Text(x+4,y+55,112,30,L.T("ct.gearShort."+gear),14,unlocked?ink:muted,true);
                string help=L.T("ct.gear."+gear)+"\n"+L.T("ct.gearEffect."+gear);
                if(!unlocked)help+="\n"+L.F("ct.requires",L.T("ct.name."+G.city.GearBuilding(gear)),G.city.GearLevel(gear));
                if(Hotspot(r,L.T("ct.gear."+gear),help))gearSelected=gear;
            }
            Text(1050,532,388,52,L.T("ct.gear."+gearSelected),24,ink,true,title);
            Text(1050,596,388,104,L.T("ct.gearEffect."+gearSelected),17,ink);
            bool available=G.city.GearUnlocked(gearSelected)&&!G.finished;
            string reason=G.finished?L.T("ct.campaign"):L.F("ct.requires",L.T("ct.name."+G.city.GearBuilding(gearSelected)),G.city.GearLevel(gearSelected));
            if(Btn(new Rect(1050,719,388,49),L.T("ct.equip"),true,available,L.T("ct.auto"),reason))G.city.Equip(b,gearSelected);
            if(!available)Text(1050,778,388,60,reason,16,gold);
            else
            {
                if(Btn(new Rect(1050,787,188,40),L.T("ct.clearUtility"),false,true,L.T("ct.help.clear")))G.city.Clear(b,false);
                if(Btn(new Rect(1250,787,188,40),L.T("ct.clearWeapon"),false,true,L.T("ct.help.clear")))G.city.Clear(b,true);
            }
        }
    }
}

using UnityEngine;
namespace BigPigeon
{
    public static class CityMapProjection
    {
        public static Vector2 Project(Rect r,Vector3 world,bool wide=false)
        {
            return new Vector2(r.x+Mathf.Clamp01((world.x+(wide?22:18))/(wide?46:38))*r.width,r.y+Mathf.Clamp01(((wide?22:18)-world.z)/(wide?40:32))*r.height);
        }
        public static int PickSector(Rect r,Vector2 point,bool wide=false)
        {
            float best=float.MaxValue;int sector=0;
            for(int i=0;i<3;i++){Vector2 p=Project(r,PigeonGame.Instance.SectorPoint(i),wide);float d=(p-point).sqrMagnitude;if(d<best){best=d;sector=i;}}
            return sector;
        }
    }
    public partial class BunkerTerminal
    {
        Texture2D disc;
        int cityMode,citySelected,gearSelected=1,interactionSelected;
        void Disc(Rect r,Color color)
        {
            if(disc==null)
            {
                disc=new Texture2D(64,64,TextureFormat.RGBA32,false);disc.name="UI disc";var data=new Color[4096];
                for(int y=0;y<64;y++)for(int x=0;x<64;x++){float a=Mathf.Clamp01((31.5f-Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f)))*2);data[y*64+x]=new Color(1,1,1,a);}
                disc.SetPixels(data);disc.Apply();disc.filterMode=FilterMode.Bilinear;
            }
            var previous=GUI.color;GUI.color=color;GUI.DrawTexture(r,disc);GUI.color=previous;
        }
        void Segment(Vector2 a,Vector2 b,float width,Color color)
        {
            var old=GUI.matrix;float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,angle),Vector3.one);Box(new Rect(0,-width*.5f,Vector2.Distance(a,b),width),color);GUI.matrix=old;
        }
        bool Hotspot(Rect r,string name,string help,bool enabled=true,bool silent=false)
        {
            bool old=GUI.enabled;GUI.enabled=old&&enabled;if(old)RegisterHover(r,help);
#if UNITY_EDITOR
            interfaceMeasurements.Add(new InterfaceMeasurement{text=name,rect=r,size=16,requiredHeight=0,button=true,enabled=GUI.enabled,help=help});
#endif
            bool hit=GUI.Button(r,new GUIContent("",help),GUIStyle.none);GUI.enabled=old;if(hit&&!silent)PigeonSound.Click();return hit;
        }
        void Glyph(Rect r,int kind,Color color)
        {
            float x=r.x,y=r.y,w=r.width,h=r.height;Vector2 center=r.center;
            if(kind==0){Segment(new Vector2(x+w*.1f,y+h*.45f),new Vector2(x+w*.5f,y+h*.1f),3,color);Segment(new Vector2(x+w*.5f,y+h*.1f),new Vector2(x+w*.9f,y+h*.45f),3,color);Box(new Rect(x+w*.22f,y+h*.43f,w*.56f,h*.45f),color);Box(new Rect(x+w*.43f,y+h*.59f,w*.15f,h*.29f),panel);}
            else if(kind==1){for(int i=0;i<3;i++){float px=x+w*(.12f+i*.28f);Segment(new Vector2(px,y+h*.3f),new Vector2(px+w*.12f,y+h*.58f),3,color);Segment(new Vector2(px+w*.12f,y+h*.58f),new Vector2(px+w*.24f,y+h*.3f),3,color);}Segment(new Vector2(x+w*.08f,y+h*.82f),new Vector2(x+w*.92f,y+h*.82f),3,color);}
            else if(kind==2){Box(new Rect(x+w*.12f,y+h*.25f,w*.76f,h*.5f),color);Disc(new Rect(x+w*.37f,y+h*.32f,w*.3f,h*.35f),panel);Box(new Rect(x+w*.22f,y+h*.14f,w*.28f,h*.16f),color);}
            else if(kind==3){Segment(new Vector2(x+w*.23f,y+h*.8f),new Vector2(x+w*.7f,y+h*.25f),6,color);Disc(new Rect(x+w*.52f,y+h*.1f,w*.33f,h*.33f),color);Disc(new Rect(x+w*.61f,y+h*.05f,w*.3f,h*.25f),panel);}
            else if(kind==4){Box(new Rect(x+w*.4f,y+h*.12f,w*.2f,h*.76f),color);Box(new Rect(x+w*.12f,y+h*.4f,w*.76f,h*.2f),color);}
            else if(kind==5){Segment(new Vector2(x+w*.25f,y+h*.9f),new Vector2(x+w*.5f,y+h*.25f),3,color);Segment(new Vector2(x+w*.75f,y+h*.9f),new Vector2(x+w*.5f,y+h*.25f),3,color);Box(new Rect(x+w*.18f,y+h*.13f,w*.64f,h*.22f),color);Segment(new Vector2(x+w*.3f,y+h*.65f),new Vector2(x+w*.7f,y+h*.65f),2,color);}
            else if(kind==6){Disc(new Rect(x+w*.14f,y+h*.14f,w*.72f,h*.72f),color);Disc(new Rect(x+w*.23f,y+h*.23f,w*.54f,h*.54f),panel);Box(new Rect(x+w*.44f,y+h*.27f,w*.12f,h*.46f),color);}
            else if(kind==7){for(int i=0;i<3;i++)Segment(new Vector2(x+w*.12f,y+h*(.25f+i*.2f)),new Vector2(x+w*.67f,y+h*(.25f+i*.2f)),3,color);Segment(new Vector2(x+w*.55f,y+h*.15f),new Vector2(x+w*.9f,y+h*.5f),3,color);Segment(new Vector2(x+w*.9f,y+h*.5f),new Vector2(x+w*.55f,y+h*.85f),3,color);}
            else if(kind==8){Disc(new Rect(x+w*.15f,y+h*.44f,w*.6f,h*.35f),color);Disc(new Rect(x+w*.55f,y+h*.2f,w*.27f,h*.32f),color);Box(new Rect(x+w*.77f,y+h*.33f,w*.18f,h*.08f),gold);}
            else if(kind==9){Box(new Rect(x+w*.45f,y+h*.5f,w*.1f,h*.4f),color);Disc(new Rect(x+w*.15f,y+h*.08f,w*.7f,h*.63f),color);}
            else if(kind==10){Box(new Rect(x+w*.12f,y+h*.27f,w*.76f,h*.19f),color);Box(new Rect(x+w*.21f,y+h*.44f,w*.19f,h*.37f),color);Box(new Rect(x+w*.46f,y+h*.46f,w*.22f,h*.18f),color);Box(new Rect(x+w*.5f,y+h*.46f,w*.14f,h*.11f),panel);}
            else if(kind==12){Segment(new Vector2(x+w*.15f,y+h*.18f),new Vector2(x+w*.85f,y+h*.82f),4,color);Segment(new Vector2(x+w*.85f,y+h*.18f),new Vector2(x+w*.15f,y+h*.82f),4,color);Disc(new Rect(x+w*.06f,y+h*.06f,w*.25f,h*.25f),color);Disc(new Rect(x+w*.69f,y+h*.06f,w*.25f,h*.25f),color);}
            else {Box(new Rect(x+w*.15f,y+h*.23f,w*.31f,h*.6f),color);Box(new Rect(x+w*.54f,y+h*.23f,w*.31f,h*.6f),color);Segment(new Vector2(x+w*.5f,y+h*.15f),new Vector2(x+w*.5f,y+h*.88f),2,color);}
        }
        void GearGlyph(Rect r,int id,Color color)
        {
            if(id==0){Disc(r,color);Disc(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),panel);Segment(new Vector2(r.x+5,r.yMax-5),new Vector2(r.xMax-5,r.y+5),2,color);}
            else Glyph(r,id==1?5:id==2?6:id==3?1:id==4?4:10,color);
        }
        void OpenCityView(int mode){cityMode=mode;G.OpenCity();}
        void LoadoutButton(Rect r)
        {
            Round(r,surface,3);Outline(r,ink,1.5f,3);GearGlyph(new Rect(r.x+7,r.y+5,r.width-14,r.height-10),G.birds[G.selected].weapon>0?G.birds[G.selected].weapon:G.birds[G.selected].utility,gold);
            if(Hotspot(r,L.T("ct.loadout"),L.T("ct.help.loadout")))OpenCityView(1);
        }
        void DrawMap(Rect r,bool assign,bool wide)
        {
            var previous=Use(Steel);
            MapScreen(r,assign,wide);
            Use(previous);
        }
        void MapScreen(Rect r,bool assign,bool wide)
        {
            Box(r,PigeonWorld.Hex("29413B"));Border(r,line);
            if(wide&&G.city.mapView!=null){G.city.ShowOverview();GUI.DrawTexture(r,G.city.mapView,ScaleMode.StretchToFill,false);Box(r,new Color(.02f,.08f,.06f,.18f));}
            else {
            float tile=wide?54:25;
            for(float x=r.x+5;x<r.xMax-10;x+=tile)for(float y=r.y+5;y<r.yMax-10;y+=tile)
                Box(new Rect(x,y,Mathf.Min(tile-4,r.xMax-x-4),Mathf.Min(tile-4,r.yMax-y-4)),new Color(.12f,.23f,.19f,.35f));
            var a=CityMapProjection.Project(r,new Vector3(-20,0,-7),wide);var b=CityMapProjection.Project(r,new Vector3(22,0,-7),wide);
            Segment(a,b,wide?18:7,PigeonWorld.Hex("6A6A57"));
            a=CityMapProjection.Project(r,new Vector3(1,0,-14),wide);b=CityMapProjection.Project(r,new Vector3(1,0,20),wide);Segment(a,b,wide?16:6,PigeonWorld.Hex("6A6A57"));
            a=CityMapProjection.Project(r,new Vector3(-20,0,8),wide);b=CityMapProjection.Project(r,new Vector3(20,0,8),wide);Segment(a,b,wide?13:5,PigeonWorld.Hex("6A6A57"));
            Vector2 pond=CityMapProjection.Project(r,G.SectorPoint(2),wide);
            Disc(new Rect(pond.x-r.width*.1f,pond.y-r.height*.1f,r.width*.2f,r.height*.2f),PigeonWorld.Hex("3B7680"));
            }
            int hover=r.Contains(Event.current.mousePosition)?CityMapProjection.PickSector(r,Event.current.mousePosition,wide):-1;
            for(int z=0;z<3;z++)
            {
                Vector2 p=CityMapProjection.Project(r,G.SectorPoint(z),wide);float radius=wide?28:18;
                Color c=z==0?mint:z==1?gold:PigeonWorld.Hex("8DC3CE");
                if(assign&&(G.birds[G.selected].sector==z||hover==z))Disc(new Rect(p.x-radius-4,p.y-radius-4,(radius+4)*2,(radius+4)*2),G.birds[G.selected].sector==z?gold:line);
                Disc(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),panel);
                Glyph(new Rect(p.x-radius*.7f,p.y-radius*.7f,radius*1.4f,radius*1.4f),z==0?9:z==1?6:8,c);
                var name=new Rect(p.x-(wide?62:48),z==2?p.y-radius-(wide?30:23):p.y+radius+5,wide?124:96,wide?25:20);
                if(wide)Round(name,new Color(.04f,.06f,.04f,.8f),3);
                Text(name.x,name.y,name.width,name.height,L.T("ct.zone."+z),wide?16:12,c,true,null,TextAnchor.MiddleCenter);
            }
            for(int i=0;i<G.birds.Count;i++)
            {
                var bird=G.birds[i];Vector2 p=CityMapProjection.Project(r,bird.body.position,wide);
                p.x=Mathf.Clamp(p.x+i*4,r.x+10,r.xMax-10);p.y=Mathf.Clamp(p.y-8,r.y+10,r.yMax-10);
                Disc(new Rect(p.x-7,p.y-7,14,14),i==G.selected?gold:mint);Text(p.x-4,p.y-7,12,18,(i+1).ToString(),11,bg,true);
            }
            if(G.extension!=null&&G.extension.Enabled&&!G.campaign.Complete)
            {
                var pin=CityMapProjection.Project(r,G.extension.Focus,wide);Border(new Rect(pin.x-10,pin.y-10,20,20),gold);
                RegisterHover(new Rect(pin.x-14,pin.y-14,28,28),L.T("x.focusHelp"));
            }
            if(G.comic!=null&&G.comic.Enabled&&!G.comic.Resolved)
            {
                var pin=CityMapProjection.Project(r,G.comic.Focus,wide);Border(new Rect(pin.x-10,pin.y-10,20,20),red);
                RegisterHover(new Rect(pin.x-14,pin.y-14,28,28),L.T("j.focusHelp"));
            }
            if(assign)
            {
                var target=CityMapProjection.Project(r,G.SectorPoint(G.birds[G.selected].sector),wide);
                var origin=CityMapProjection.Project(r,G.birds[G.selected].body.position,wide);Segment(origin,target,2,gold);
                string help=L.F("ct.mapAssign",G.birds[G.selected].name,L.Sector(Mathf.Max(0,hover)));
                if(Hotspot(r,L.T("ct.map"),help))G.Sector(CityMapProjection.PickSector(r,Event.current.mousePosition,wide));
            }
        }
    }
}

using UnityEngine;

namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        readonly Color orange = PigeonWorld.Hex("FF723F");
        readonly Color paper = PigeonWorld.Hex("FFE9BC");
        readonly Color stamp = PigeonWorld.Hex("AF371C");
        readonly Color surface = PigeonWorld.Hex("263F48");
        float margin;
        public Rect CanvasBounds => new Rect(-margin,0,1600+2*margin,1000);

        void FitTerminal()
        {
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 1000f);
            margin = Mathf.Clamp((Screen.width / scale - 1600) / 2,0,320);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * scale) / 2,
                (Screen.height - 1000 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        }

        void Registration(Rect r, Color color, float size = 18)
        {
            for (int i = 0; i < 4; i++)
            {
                bool right = i % 2 != 0, bottom = i >= 2;
                Box(new Rect(right ? r.xMax - size : r.x, bottom ? r.yMax - 3 : r.y, size, 3), color);
                Box(new Rect(right ? r.xMax - 3 : r.x, bottom ? r.yMax - size : r.y, 3, size), color);
            }
        }

        void Seal(float x, float y, float size)
        {
            Disc(new Rect(x,y,size,size),paper);
            Disc(new Rect(x+size*.07f,y+size*.07f,size*.86f,size*.86f),bg);
            Disc(new Rect(x+size*.16f,y+size*.16f,size*.68f,size*.68f),paper);
            Vector2 center=new Vector2(x+size/2,y+size/2);
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3;
                Vector2 ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                Vector2 start=center+new Vector2(-ray.y,ray.x)*size*.13f;
                Segment(start,start+ray*size*.35f,size*.04f,bg);
            }
            Disc(new Rect(x+size*.34f,y+size*.34f,size*.32f,size*.32f),bg);
            Disc(new Rect(x+size*.43f,y+size*.43f,size*.14f,size*.14f),orange);
        }

        void Barcode(float x, float y, Color color)
        {
            foreach (int w in new[]{2,4,1,2,2,6,1,3,5,1,1,4,2,1,6,4,1,3,1,2,5,1,3,2})
            {
                Box(new Rect(x,y,w,28),color);
                x += w + 3;
            }
        }

        void Cabinet(Rect r)
        {
            Shade();
            Box(new Rect(r.x+10,r.y+12,r.width,r.height),new Color(0,0,0,.5f));
            Box(r,panel);
            Border(r,line);
            Box(new Rect(r.x,r.y,r.width,5),orange);
            Registration(r,paper);
        }

        void MainMenu()
        {
            const float x=476, width=648;
            Seal(745,82,110);
            Text(x,228,width,125,"BIG PIGEON",96,paper,true,displayFont,TextAnchor.MiddleCenter);
            Text(x,344,width,65,"IS WATCHING",43,orange,true,displayFont,TextAnchor.MiddleCenter);

            var save=G.ReadSave();
            if(Btn(new Rect(x,475,width,76),L.T(save==null?"new":"continue"),true))
            {
                if(save==null)NewGame();
                else G.ContinueCampaign();
            }
            if(save!=null)
            {
                Text(x,561,width,35,L.F("saved",save.day,save.funds),18,muted,false,mono,TextAnchor.MiddleCenter);
                if(Btn(new Rect(x,613,width,55),L.T("new")))NewGame();
            }
            float y=save==null?575:684;
            if(Btn(new Rect(x,y,220,56),L.T("guide"))){guidePage=0;G.help=true;}
            if(Btn(new Rect(x+232,y,202,56),L.T("options")))G.OpenOptions();
            if(Btn(new Rect(x+446,y,202,56),L.T("quit")))G.Quit();
            Languages(new Rect(x+54,864,width-108,44));
        }

        void Briefing()
        {
            Shade();
            Box(new Rect(202,104,1210,821),surface);
            Box(new Rect(185,63,338,62),orange);
            Text(211,76,300,32,L.F("brief.title",G.day),20,bg,true,mono);
            Box(new Rect(185,108,1210,798),paper);
            Barcode(1206,145,bg);
            Text(237,145,920,42,L.T("agency")+"   /   "+G.Mission.eventName,18,stamp,true,mono);
            Box(new Rect(237,195,1106,3),bg);
            Text(237,217,1106,105,G.Mission.title,40,bg,true,title);
            Text(237,330,1106,115,G.Mission.body,22,bg);
            Box(new Rect(237,456,1106,136),bg);
            Box(new Rect(237,456,7,136),orange);
            Text(264,472,1048,28,L.T("yourMove"),17,orange,true,mono);
            Text(264,509,1048,74,G.Hint,22,ink);
            string note=G.tech.NewlyAvailable>=0?L.T("t.unlock."+G.tech.NewlyAvailable):G.day==1?L.T("rule.body"):G.Mission.goal;
            Text(237,631,1106,126,note,20,bg);
            Box(new Rect(185,784,1210,122),panel);
            if(Btn(new Rect(237,814,485,60),L.T("start"),true))G.Launch();
            if(G.day==1)
            {
                bool guided=G.guidedStart;
                if(Btn(new Rect(748,814,595,60),L.T("tutorial")+"   /   "+L.T(guided?"on":"off"),false,true,L.T("help.tutorial")))
                    G.guidedStart=!guided;
            }
            else
            {
                if(Btn(new Rect(750,814,280,60),L.T("c.dossier")))G.OpenOperations();
                if(Btn(new Rect(1058,814,285,60),L.T("equipment")))OpenCityView(0);
            }
        }
    }
}

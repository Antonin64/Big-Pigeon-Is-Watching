using UnityEngine;

namespace BigPigeon
{
    public partial class BunkerTerminal
    {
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

        // Agency emblem: a lens iris with a live recording light.
        void Seal(float x, float y, float size)
        {
            Color light = cream, dark = PigeonWorld.Hex("191B17");
            Disc(new Rect(x,y,size,size),light);
            Disc(new Rect(x+size*.07f,y+size*.07f,size*.86f,size*.86f),dark);
            Disc(new Rect(x+size*.16f,y+size*.16f,size*.68f,size*.68f),light);
            Vector2 center=new Vector2(x+size/2,y+size/2);
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3;
                Vector2 ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                Vector2 start=center+new Vector2(-ray.y,ray.x)*size*.13f;
                Segment(start,start+ray*size*.35f,size*.04f,dark);
            }
            Disc(new Rect(x+size*.34f,y+size*.34f,size*.32f,size*.32f),dark);
            Disc(new Rect(x+size*.43f,y+size*.43f,size*.14f,size*.14f),PigeonWorld.Hex("F0563B"));
        }

        void Barcode(float x, float y, Color color)
        {
            foreach (int w in new[]{2,4,1,2,2,6,1,3,5,1,1,4,2,1,6,4,1,3,1,2,5,1,3,2})
            {
                Box(new Rect(x,y,w,28),color);
                x += w + 3;
            }
        }

        void Briefing()
        {
            Backdrop();
            Use(Sheet);
            Folder(new Rect(185,72,1210,852));
            Text(236,42,220,30,L.F("brief.title",G.day),18,ink,true,mono);
            PaperSheet(new Rect(204,90,1182,690));
            PaperSheet(new Rect(185,84,1182,690));

            Text(237,112,790,30,L.T("agency")+"   /   "+G.Mission.eventName,18,stamp,true);
            Box(new Rect(237,150,790,2),ink);
            Text(237,166,790,112,G.Mission.title,42,ink,false,title);
            Text(237,288,790,190,G.Mission.body,22,ink);

            var witness=G.birds[G.selected];
            Print(new Rect(1068,118,262,216),witness.caught>0?null:witness.feed,3.5f);
            PaperClip(1180,94);
            Text(1062,350,270,28,witness.name,18,muted,false,mono,TextAnchor.MiddleCenter);
            RubberStamp(new Rect(1072,392,252,64),L.T("stamp.secret"),stamp,-7);

            Box(new Rect(237,492,1078,118),highlighter);
            Grain(new Rect(237,492,1078,118),1);
            Text(258,504,1036,28,L.T("yourMove"),18,stamp,true,mono);
            Text(258,536,1036,68,G.Hint,21,ink);
            string fact=G.tech.NewlyAvailable>=0?L.T("t.unlock."+G.tech.NewlyAvailable):G.day==1?L.T("rule.body"):G.Mission.goal;
            Text(237,630,1078,116,fact,19,muted);

            float y=818;
            if(Btn(new Rect(212,y,500,66),L.T("start"),true))G.Launch();
            if(G.day==1)
            {
                bool guided=G.guidedStart;
                if(Btn(new Rect(738,y,306,66),L.T("tutorial")+" / "+L.T(guided?"on":"off"),false,true,L.T("help.tutorial")))
                    G.guidedStart=!guided;
                if(Btn(new Rect(1062,y,306,66),L.T("equipment"),false,true,L.T("ct.help.0")))OpenCityView(0);
            }
            else
            {
                if(Btn(new Rect(738,y,306,66),L.T("c.dossier")))G.OpenOperations();
                if(Btn(new Rect(1062,y,306,66),L.T("equipment")))OpenCityView(0);
            }
        }
    }
}

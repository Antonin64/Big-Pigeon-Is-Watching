using System.Collections.Generic;
using UnityEngine;
namespace BigPigeon
{
    public static class PigeonWorld
    {
        static readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
        public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#"+h,out c); return c; }
        public static Material Mat(string hex)
        {
            if(palette.ContainsKey(hex) && palette[hex]!=null) return palette[hex];
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name="BP_"+hex;
            m.color=Hex(hex); m.SetFloat("_Smoothness",.15f);
#if UNITY_EDITOR
            if(!Application.isPlaying)
            {
                string path="Assets/BigPigeon/Art/M_"+hex+".mat";
                var old=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
                if(old!=null)m=old;
                else {System.IO.Directory.CreateDirectory("Assets/BigPigeon/Art");UnityEditor.AssetDatabase.CreateAsset(m,path);}
            }
#endif
            palette[hex]=m;return m;
        }
        public static GameObject Part(string name,Transform parent,Vector3 pos,Vector3 scale,string color,PrimitiveType type=PrimitiveType.Cube)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=Mat(color);
            var col=g.GetComponent<Collider>();if(col!=null){if(Application.isPlaying)Object.Destroy(col);else Object.DestroyImmediate(col);}
            return g;
        }
        public static GameObject Group(string n,Transform p,Vector3 pos)
        {
            var g=new GameObject(n);g.transform.SetParent(p,false);g.transform.localPosition=pos;return g;
        }
        public static GameObject Bird(Transform p,string name,string body="849AA5",bool duck=false,bool gull=false)
        {
            var g=Group(name,p,Vector3.zero);var t=g.transform;
            string wing=duck?"735F45":gull?"98A5AB":"6F838E",bar=duck?"E5DCC3":gull?"2A3236":"33424B",tip=gull?"23292C":"2F3D46";
            var trunk=Part("Body",t,new Vector3(0,.43f,0),new Vector3(.48f,.47f,.74f),body,PrimitiveType.Sphere);trunk.transform.localEulerAngles=new Vector3(-9,0,0);
            Part("Breast",t,new Vector3(0,.47f,.19f),new Vector3(.45f,.46f,.44f),duck?"6E5238":gull?"F1EFE4":"8E96A6",PrimitiveType.Sphere);
            Part("Rump",t,new Vector3(0,.44f,-.28f),new Vector3(.33f,.28f,.36f),gull?"F1EFE4":body,PrimitiveType.Sphere);
            Part("Neck",t,new Vector3(0,.68f,.2f),new Vector3(.27f,.42f,.28f),duck?"3D725C":gull?"F1EFE4":"4B8D83",PrimitiveType.Sphere);
            if(duck)Part("Collar",t,new Vector3(0,.6f,.2f),new Vector3(.29f,.07f,.3f),"EEE8D6",PrimitiveType.Sphere);
            else if(!gull)Part("Collar",t,new Vector3(0,.61f,.2f),new Vector3(.32f,.17f,.33f),"7B5C8C",PrimitiveType.Sphere);
            Part("Head",t,new Vector3(0,.91f,.25f),new Vector3(.34f,.33f,.37f),duck?"3D725C":body,PrimitiveType.Sphere);
            if(duck)Part("Beak",t,new Vector3(0,.87f,.49f),new Vector3(.17f,.055f,.24f),"DDA853",PrimitiveType.Sphere);
            else
            {
                var beak=Part("Beak",t,new Vector3(0,.88f,.46f),new Vector3(.1f,.09f,gull?.3f:.22f),gull?"E2A63C":"4A4645",PrimitiveType.Sphere);beak.transform.localEulerAngles=new Vector3(14,0,0);
                if(!gull)Part("Cere",t,new Vector3(0,.925f,.43f),new Vector3(.1f,.06f,.08f),"EFE9DC",PrimitiveType.Sphere);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Part("Eye",t,new Vector3(s*.158f,.96f,.34f),new Vector3(.055f,.055f,.055f),gull?"EFD36A":"E8772E",PrimitiveType.Sphere);
                Part("Pupil",t,new Vector3(s*.179f,.96f,.35f),new Vector3(.022f,.034f,.03f),"17292B",PrimitiveType.Sphere);
                var w=Part("Wing",t,new Vector3(s*.225f,.48f,-.08f),new Vector3(.13f,.31f,gull?.9f:.62f),wing,PrimitiveType.Sphere).transform;w.localEulerAngles=new Vector3(-12,s*5,0);
                for(int k=0;k<2;k++){var b=Part("Wing bar",t,new Vector3(s*(.272f-k*.006f),.46f+k*.01f,-.1f-k*.13f),new Vector3(.055f,.2f-k*.03f,.05f),bar,PrimitiveType.Sphere).transform;b.localEulerAngles=new Vector3(-24,0,0);}
                var f=Part("Wing tip",t,new Vector3(s*.16f,.42f,gull?-.5f:-.38f),new Vector3(.07f,.1f,.34f),tip,PrimitiveType.Sphere).transform;f.localEulerAngles=new Vector3(-10,s*-14,0);
                Part("Leg",t,new Vector3(s*.11f,.14f,.02f),new Vector3(.04f,.1f,.04f),"C4574A",PrimitiveType.Cylinder);
                for(int k=-1;k<=1;k++){var toe=Part("Foot",t,new Vector3(s*.11f+k*.035f,.045f,.1f),new Vector3(.028f,.03f,.15f),duck?"D98B3A":"C4574A");toe.transform.localEulerAngles=new Vector3(0,k*24,0);}
            }
            for(int k=-1;k<=1;k++){var tail=Part("Tail",t,new Vector3(k*.055f,.43f,-.47f),new Vector3(.13f,.03f,.36f),gull?"F1EFE4":k==0?wing:tip);tail.transform.localEulerAngles=new Vector3(-12,k*-9,0);}
            return g;
        }
        public static void FitLenses(Transform agent)
        {
            foreach(Transform part in agent)
                if(part.name=="Eye"||part.name=="Pupil")part.gameObject.SetActive(false);
            for(int side=-1;side<=1;side+=2)
            {
                var lens=Group("Optics",agent,new Vector3(side*.144f,.953f,.323f)).transform;
                lens.localRotation=Quaternion.LookRotation(new Vector3(side,.18f,.42f));
                Part("Housing",lens,Vector3.zero,new Vector3(.132f,.132f,.08f),"101D28",PrimitiveType.Sphere);
                Part("Ring",lens,Vector3.forward*.024f,new Vector3(.106f,.106f,.052f),"FFEAC7",PrimitiveType.Sphere);
                Part("Glass",lens,Vector3.forward*.035f,new Vector3(.084f,.084f,.048f),"102332",PrimitiveType.Sphere);
                Part("Record",lens,Vector3.forward*.055f,Vector3.one*.029f,"FF4918",PrimitiveType.Sphere);
            }
        }

        // Five regulars of the park: trench coats, one uniform, and nobody who looks innocent.
        public static GameObject Human(Transform p,int id)
        {
            string[] coats={"#7D3A31","#C2A374","#3E5A63","#B9B29E","#5C6A4C"},hats={"#DE3B2A","#A98A5C","#2C3F47","#4A4A46","#46523B"};
            string coat=coats[id%5],hat=hats[id%5];const string skin="#D9B08E",dark="#2A3032";
            var g=Group("Human_"+id,p,Vector3.zero);var m=new Mason();
            m.Tube(coat,new Vector3(0,.5f,0),.4f,.27f,.62f,12,false);m.Tube(dark,new Vector3(0,.52f,0),.39f,.01f,.02f,12,false);
            m.Tube(dark,new Vector3(0,1.06f,0),.285f,.285f,.08f,12,false);m.Box("#B99B55",0,1.1f,.29f,.09f,.09f,.03f);
            m.Push(Vector3.zero,Vector3.zero,new Vector3(1.12f,1,.78f));m.Tube(coat,new Vector3(0,1.1f,0),.29f,.34f,.42f,12,false);m.Ball(coat,new Vector3(0,1.5f,0),new Vector3(.345f,.14f,.34f),12);m.Pop();
            foreach(int s in new[]{-1,1})
            {
                // Arms, hands in pockets.
                m.Bar(coat,new Vector3(s*.36f,1.5f,0),new Vector3(s*.47f,1.14f,-.03f),.1f,.09f,8);m.Ball(coat,new Vector3(s*.47f,1.15f,-.03f),.092f,8);m.Bar(coat,new Vector3(s*.47f,1.16f,-.03f),new Vector3(s*.34f,.92f,.17f),.09f,.08f,8);
                m.Quad(coat,new Vector3(s*.02f,1.3f,.275f),new Vector3(s*.19f,1.62f,.2f),new Vector3(s*.02f,1.5f,.29f),new Vector3(s*.02f,1.3f,.275f));
                m.Quad(coat,new Vector3(s*.02f,1.3f,.275f),new Vector3(s*.02f,1.5f,.29f),new Vector3(s*.19f,1.62f,.2f),new Vector3(s*.02f,1.3f,.275f));
                m.Ball("#2A2522",new Vector3(s*.075f,1.83f,.2f),new Vector3(.022f,.026f,.015f),6);m.Ball(skin,new Vector3(s*.2f,1.8f,0),new Vector3(.035f,.055f,.04f),6);
                for(int k=0;k<3;k++)m.Ball(dark,new Vector3(s*.09f,1.38f-k*.16f,.275f),.022f,6);
            }
            m.Tube(skin,new Vector3(0,1.54f,0),.1f,.1f,.14f,8,false);m.Ball(skin,new Vector3(0,1.8f,0),new Vector3(.19f,.22f,.2f),12);m.Ball(skin,new Vector3(0,1.78f,.2f),new Vector3(.032f,.04f,.045f),6);
            m.Ball(id%5==3?"#B9B4A8":"#4A3A2E",new Vector3(0,1.85f,-.045f),new Vector3(.198f,.19f,.185f),10);
            m.Tube(coat,new Vector3(0,1.54f,-.02f),.17f,.21f,.15f,10,false);
            if(id%5==4)
            {
                // Uniform cap.
                m.Tube(hat,new Vector3(0,1.93f,0),.2f,.28f,.11f,14);m.Tube("#8C2E26",new Vector3(0,1.9f,0),.205f,.205f,.05f,14,false);m.Box(dark,0,1.91f,.2f,.28f,.02f,.16f);m.Ball("#D3B45C",new Vector3(0,1.98f,.235f),.03f,6);
            }
            else if(id%5==2)
            {
                // Beret.
                m.Ball(hat,new Vector3(.05f,1.98f,0),new Vector3(.25f,.075f,.24f),12);m.Tube(hat,new Vector3(.05f,2.03f,0),.015f,.015f,.05f,5);
            }
            else
            {
                m.Tube(hat,new Vector3(0,1.93f,0),.33f,.34f,.025f,18);m.Tube(hat,new Vector3(0,1.95f,0),.205f,.165f,.17f,14);m.Tube(dark,new Vector3(0,1.95f,0),.209f,.2f,.045f,14,false);
            }
            if(id%5==0)foreach(int s in new[]{-1,1})m.Ball("#101416",new Vector3(s*.08f,1.83f,.185f),new Vector3(.06f,.045f,.03f),8);
            if(id%5==1){m.Box("#E5E0D0",0,1.22f,.36f,.5f,.34f,.02f);m.Box("#3A3A38",0,1.33f,.372f,.42f,.05f,.005f);for(int k=0;k<4;k++)m.Box("#8E8B82",-.12f+k%2*.24f,1.22f-k/2*.08f,.372f,.19f,.03f,.005f);}
            if(id%5==3){m.Box("#7A5434",.5f,.66f,.05f,.13f,.34f,.5f);m.Box("#C6A452",.57f,.74f,.05f,.02f,.05f,.1f);m.Bar("#7A5434",new Vector3(.5f,.9f,-.04f),new Vector3(.5f,.9f,.14f),.02f);}
            m.Finish("Figure",g.transform);
            for(int s=-1;s<=1;s+=2)
            {
                var leg=new Mason();leg.Tube("#2F3A3E",new Vector3(0,-.62f,0),.075f,.11f,.62f,8,false);leg.Ball("#1B1F20",new Vector3(0,-.6f,.06f),new Vector3(.085f,.075f,.16f),8);
                leg.Finish(s<0?"LegL":"LegR",g.transform,new Vector3(s*.13f,.66f,0));
            }
            g.AddComponent<Walk>();return g;
        }
        public static GameObject Build()
        {
            var world=new GameObject("BP | PARC DES MIETTES");world.AddComponent<CitySet>();return world;
        }
    }
}

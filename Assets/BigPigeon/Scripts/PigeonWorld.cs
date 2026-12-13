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
        static GameObject Cone(string n,Transform p,Vector3 pos,float radius,float height,string color,int sides=7)
        {
            var g=new GameObject(n);g.transform.SetParent(p,false);g.transform.localPosition=pos;
            var verts=new List<Vector3>();var tris=new List<int>();
            for(int i=0;i<sides;i++)
            {
                float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;int k=verts.Count;
                verts.Add(new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));verts.Add(new Vector3(0,height,0));verts.Add(new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius));
                tris.Add(k);tris.Add(k+1);tris.Add(k+2);
                k=verts.Count;verts.Add(Vector3.zero);verts.Add(new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));verts.Add(new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius));tris.Add(k);tris.Add(k+1);tris.Add(k+2);
            }
            var mesh=new Mesh();mesh.name=n;mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
#if UNITY_EDITOR
            if(!Application.isPlaying)
            {
                string path="Assets/BigPigeon/Art/"+n+"_"+sides+"_"+radius.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"_"+height.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+".asset";
                var old=UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(old!=null)mesh=old;else UnityEditor.AssetDatabase.CreateAsset(mesh,path);
            }
#endif
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=Mat(color);return g;
        }
        public static GameObject Bird(Transform p,string name,string body="849AA5",bool duck=false,bool gull=false)
        {
            var g=Group(name,p,Vector3.zero);var t=g.transform;
            Part("Body",t,new Vector3(0,.43f,0),new Vector3(.48f,.47f,.7f),body,PrimitiveType.Sphere);
            Part("Neck",t,new Vector3(0,.68f,.2f),new Vector3(.27f,.42f,.28f),duck?"3D725C":"4B8D83",PrimitiveType.Sphere);
            Part("Head",t,new Vector3(0,.91f,.25f),new Vector3(.34f,.33f,.37f),duck?"3D725C":body,PrimitiveType.Sphere);
            Part("Beak",t,new Vector3(0,.88f,.49f),new Vector3(.13f,.1f,.22f),"DDA853");
            for(int s=-1;s<=1;s+=2)
            {
                Part("Eye",t,new Vector3(s*.158f,.96f,.34f),new Vector3(.055f,.055f,.055f),"E9B45F",PrimitiveType.Sphere);
                Part("Pupil",t,new Vector3(s*.179f,.96f,.35f),new Vector3(.022f,.034f,.03f),"17292B",PrimitiveType.Sphere);
                Part("Wing",t,new Vector3(s*.235f,.46f,-.08f),new Vector3(.13f,.29f,gull?1.25f:.55f),duck?"735F45":"506973",PrimitiveType.Sphere);
                Part("Foot",t,new Vector3(s*.12f,.12f,.1f),new Vector3(.07f,.09f,.22f),"C67F5C");
            }
            var tail=Part("Tail",t,new Vector3(0,.44f,-.43f),new Vector3(.27f,.09f,.34f),"405864");tail.transform.localEulerAngles=new Vector3(-18,0,0);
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

        public static GameObject Human(Transform p,int id)
        {
            string[] coats={"B75143","E0B76E","3E737C","E5DFCC","687851"};
            var g=Group("Human_"+id,p,Vector3.zero);var t=g.transform;
            Part("Coat",t,new Vector3(0,1.13f,0),new Vector3(.65f,.85f,.4f),coats[id%5]);
            Part("Head",t,new Vector3(0,1.81f,0),new Vector3(.43f,.45f,.43f),"DCB895",PrimitiveType.Sphere);
            Part("Hair",t,new Vector3(0,1.99f,-.04f),new Vector3(.44f,.18f,.42f),"554A40",PrimitiveType.Sphere);
            Part("Hat brim",t,new Vector3(0,2.07f,.05f),new Vector3(.61f,.07f,.61f),id==0?"D74332":"C6AD78",PrimitiveType.Cylinder);
            Part("Hat crown",t,new Vector3(0,2.17f,0),new Vector3(.43f,.11f,.43f),id==0?"D74332":"C6AD78",PrimitiveType.Cylinder);
            for(int s=-1;s<=1;s+=2)
            {
                Part(s<0?"LegL":"LegR",t,new Vector3(s*.19f,.44f,0),new Vector3(.22f,.83f,.25f),"37494C");
                Part("Shoe",t,new Vector3(s*.19f,.08f,.08f),new Vector3(.27f,.14f,.39f),"253539");
                Part("Arm",t,new Vector3(s*.42f,1.1f,0),new Vector3(.19f,.72f,.24f),coats[id%5]);
            }
            if(id==3)Part("Briefcase",t,new Vector3(.53f,.64f,0),new Vector3(.16f,.46f,.55f),"A4774C");
            return g;
        }
        static void Tree(Transform p,float x,float z,int i)
        {
            var t=Group("Tree",p,new Vector3(x,0,z)).transform;
            Part("Trunk",t,new Vector3(0,1.5f,0),new Vector3(.32f,3,.32f),"816A50");
            Cone("Canopy",t,new Vector3(0,1.9f,0),1.8f,2.8f,i%3==0?"C9AA5B":"69947C");
            Cone("CanopyTop",t,new Vector3(.15f,3.2f,0),1.3f,1.7f,i%3==0?"D9BC6C":"86AA85");
            Part("Planter",t,new Vector3(0,.2f,0),new Vector3(2,.4f,2),"B8B295");
        }
        static void Bench(Transform p,float x,float z,float rot)
        {
            var t=Group("Bench",p,new Vector3(x,0,z)).transform;t.localEulerAngles=new Vector3(0,rot,0);
            for(int i=0;i<3;i++)Part("Seat plank",t,new Vector3(0,.65f,(i-1)*.21f),new Vector3(2.3f,.12f,.16f),"AC7C53");
            for(int i=0;i<2;i++)Part("Back plank",t,new Vector3(0,1.05f+i*.24f,-.34f),new Vector3(2.3f,.17f,.1f),"AC7C53");
            for(int s=-1;s<=1;s+=2)Part("Leg",t,new Vector3(s*.85f,.32f,0),new Vector3(.1f,.65f,.65f),"405D59");
        }
        static void Table(Transform p,float x,float z,int id)
        {
            var t=Group("Cafe table "+id,p,new Vector3(x,0,z)).transform;
            Part("Top",t,new Vector3(0,1,0),new Vector3(1.7f,.13f,1.7f),"E9D5AA",PrimitiveType.Cylinder);
            Part("Stem",t,new Vector3(0,.5f,0),new Vector3(.1f,.9f,.1f),"3D5A57");
            Part("Base",t,new Vector3(0,.06f,0),new Vector3(.8f,.1f,.8f),"3D5A57",PrimitiveType.Cylinder);
            for(int s=-1;s<=1;s+=2){Part("Chair",t,new Vector3(s*1.4f,.48f,0),new Vector3(.7f,.12f,.7f),"B9855B");Part("Chair back",t,new Vector3(s*1.7f,.87f,0),new Vector3(.1f,.8f,.7f),"B9855B");}
            Part("Plate",t,new Vector3(.2f,1.15f,0),new Vector3(.5f,.025f,.5f),"F6EACA",PrimitiveType.Cylinder);
            for(int i=0;i<6;i++){var f=Part("Fry",t,new Vector3(.05f+(i%3)*.12f,1.2f,(i/3)*.15f-.06f),new Vector3(.07f,.07f,.36f),"EFC75D");f.transform.localEulerAngles=new Vector3(0,i*27,0);}
            if(id%2==0){Part("Parasol pole",t,new Vector3(0,1.9f,0),new Vector3(.06f,3.7f,.06f),"8C7150");Cone("Parasol",t,new Vector3(0,3.4f,0),2,.65f,"C16F51",8);}
        }
        public static GameObject Build()
        {
            var world=new GameObject("BP | PARC DES MIETTES");var t=world.transform;
            Part("City foundation",t,new Vector3(0,-.35f,0),new Vector3(56,.5f,48),"A5ADA0");
            Part("Park lawn",t,new Vector3(0,-.08f,0),new Vector3(34,.25f,26),"8DA58A");
            Part("Main promenade",t,new Vector3(0,.065f,-2),new Vector3(34,.1f,7),"D2C9AE");
            Part("Cross promenade",t,new Vector3(-3,.07f,0),new Vector3(6,.1f,26),"D2C9AE");
            Part("Terrace",t,new Vector3(9,.08f,1),new Vector3(12,.12f,12),"C5B69A");
            for(int x=-16;x<18;x+=2)Part("Paving seam",t,new Vector3(x,.13f,-2),new Vector3(.025f,.015f,7),"BFB69D");
            for(int z=-5;z<2;z+=2)Part("Paving seam",t,new Vector3(0,.13f,z),new Vector3(34,.015f,.025f),"BFB69D");
            var fountain=Group("Bassin des canards",t,new Vector3(-5,0,7)).transform;
            Part("Pool rim",fountain,new Vector3(0,.3f,0),new Vector3(7,.6f,6),"C4C6AB",PrimitiveType.Cylinder);
            Part("Water",fountain,new Vector3(0,.59f,0),new Vector3(6.4f,.04f,5.4f),"619C9D",PrimitiveType.Cylinder);
            Part("Fountain",fountain,new Vector3(0,1.1f,0),new Vector3(.4f,1.4f,.4f),"D7D0AD",PrimitiveType.Cylinder);
            Part("Upper basin",fountain,new Vector3(0,1.8f,0),new Vector3(2,.18f,2),"D7D0AD",PrimitiveType.Cylinder);
            Part("Water jet",fountain,new Vector3(0,2.25f,0),new Vector3(.12f,.8f,.12f),"9BC9C0",PrimitiveType.Cylinder);
            float[,] trees={{-14,8},{-12,-10},{-15,1},{1,10},{13,10},{15,-9},{-6,-11},{4,-11}};
            for(int i=0;i<trees.GetLength(0);i++)Tree(t,trees[i,0],trees[i,1],i);
            Bench(t,-10,4,180);Bench(t,0,7,90);Bench(t,-10,-7,0);Bench(t,3,-7,0);
            Table(t,6,1,0);Table(t,11,2,1);Table(t,8,-3,2);Table(t,13,-4,3);
            for(int i=0;i<3;i++)
            {
                var bin=Group(i==0?"BIN_07":"Public bin",t,new Vector3(i==0?-11:2+i*5,0,i==0?-.5f:9)).transform;
                Part("Bin",bin,new Vector3(0,.62f,0),new Vector3(.8f,1.2f,.8f),"426C61",PrimitiveType.Cylinder);
                Part("Bin lid",bin,new Vector3(0,1.24f,0),new Vector3(.95f,.12f,.95f),"314F4B",PrimitiveType.Cylinder);
                for(int k=0;k<8;k++){float a=k*Mathf.PI/4;Part("Rib",bin,new Vector3(Mathf.Sin(a)*.38f,.6f,Mathf.Cos(a)*.38f),new Vector3(.035f,1,.035f),"7A9482");}
            }
            for(int i=0;i<7;i++)
            {
                float x=-21+i*7;float ht=7+(i%3)*2;
                var b=Group("Townhouse "+i,t,new Vector3(x,0,18)).transform;
                string[] colors={"CFAD85","B98168","DED0A6","8DA49C"};
                Part("Facade",b,new Vector3(0,ht/2,0),new Vector3(6.5f,ht,5),colors[i%4]);
                Part("Roof ledge",b,new Vector3(0,ht+.15f,0),new Vector3(6.9f,.4f,5.5f),"596D66");
                Part("Shopfront",b,new Vector3(0,1.5f,-2.54f),new Vector3(5.5f,2.6f,.14f),"365A59");
                for(int row=0;row<2;row++)for(int col=0;col<3;col++)
                {
                    Part("Window frame",b,new Vector3(-2+col*2,4+row*2.3f,-2.55f),new Vector3(1.2f,1.6f,.15f),"E8D5B2");
                    Part("Glass",b,new Vector3(-2+col*2,4+row*2.3f,-2.65f),new Vector3(.91f,1.3f,.05f),"466B6C");
                }
                for(int j=0;j<6;j++)Part("Awning stripe",b,new Vector3(-2.5f+j,3,-3.1f),new Vector3(.98f,.16f,1.8f),j%2==0?"DBCFAC":"A45F49");
            }
            for(int i=0;i<4;i++)
            {
                float x=-13+i*8;
                var lamp=Group("Lamp",t,new Vector3(x,0,-6)).transform;
                Part("Post",lamp,new Vector3(0,2,0),new Vector3(.12f,4,.12f),"365552");
                Part("Lantern",lamp,new Vector3(0,4,0),new Vector3(.45f,.65f,.45f),"E5CE8C");
                Cone("Lantern cap",lamp,new Vector3(0,4.35f,0),.4f,.25f,"365552",4);
            }
            var kiosk=Group("FRITES / STAND 04",t,new Vector3(12,0,9)).transform;
            Part("Kiosk",kiosk,new Vector3(0,1.4f,0),new Vector3(4,2.8f,2.8f),"557F71");
            Part("Counter",kiosk,new Vector3(0,1.4f,-1.6f),new Vector3(4.6f,.25f,1),"DABF88");
            Part("Roof",kiosk,new Vector3(0,3,0),new Vector3(5,.3f,3.5f),"C67F58");
            var sign=Group("Sign",kiosk,new Vector3(0,2.3f,-1.43f));var tx=sign.AddComponent<TextMesh>();tx.text="FRITES";tx.fontSize=48;tx.characterSize=.12f;tx.anchor=TextAnchor.MiddleCenter;tx.color=Hex("F8EACA");
            for(int i=0;i<5;i++){var d=Bird(t,"Duck "+i,"A89168",true);d.transform.position=new Vector3(-7+i, .6f,7+Mathf.Sin(i)*1.3f);d.transform.localScale=Vector3.one*.75f;d.transform.rotation=Quaternion.Euler(0,i*61,0);}
            return world;
        }
    }
}
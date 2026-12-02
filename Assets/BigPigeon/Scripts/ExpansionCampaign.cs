using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public sealed class ExpansionEnemy
    {
        public Transform body,stars;public int health=2;public float stun,attackAt;public bool defeated;
    }
    // An encounter owns only its context-specific work. All normal city/behavior rules remain available elsewhere.
    public sealed class ExpansionCampaign
    {
        readonly PigeonGame g;Transform root,machine,door,catapultArm,blowerRotor;
        readonly List<Transform> nodes=new List<Transform>(),decor=new List<Transform>();
        readonly Dictionary<BirdState,float> ready=new Dictionary<BirdState,float>();
        readonly Dictionary<BirdState,int> cargo=new Dictionary<BirdState,int>();
        readonly Dictionary<BirdState,Transform> cargoVisual=new Dictionary<BirdState,Transform>();
        readonly float[] values=new float[3],meters=new float[3],integrity={1,1,1},served=new float[3];
        readonly bool[] complete=new bool[3];
        bool paid;int phase,index,paidNode=-1;float clock,pulse,temperature;Vector3 anchor;
        Transform projectile;Vector3 shotStart,shotEnd;float flight;int pendingShot;
        public readonly List<ExpansionEnemy> enemies=new List<ExpansionEnemy>();
        public bool Enabled {get{return g.day>=21&&g.day<=30;}}
        public int Phase {get{return phase;}}
        public int CurrentGoal {get{return Mathf.Min(phase,2);}}
        public bool Complete {get{return phase>=3;}}
        public float Temperature {get{return temperature;}}
        public int CarryingCount {get{return cargo.Count;}}
        public float WorkProgress
        {
            get
            {
                if(!Enabled||Complete)return 1;
                float need=4;
                if(g.day==21)need=phase==0?12:phase==1?6:8;
                if(g.day==22)need=phase==0?2:phase==1?12:2;
                if(g.day==23)need=phase==0?10:phase==1?1:12;
                if(g.day==24)need=phase==0?6:8;
                if(g.day==25)need=phase==0?3:phase==1?5:4;
                if(g.day==26)need=phase==0?2.5f:4;
                if(g.day==27)need=phase==0?2:phase==1?12:4;
                if(g.day==28)need=phase==0?3:phase==1?12:4;
                if(g.day==29)need=phase==0?6:12;
                if(g.day==30)need=phase==0?5:phase==1?2:6;
                if(phase==2&&(g.day==21||g.day==23||g.day==24))return Mathf.Clamp01(values[2]/GoalCount(2));
                return Mathf.Clamp01(pulse/need);
            }
        }
        public IList<Transform> Nodes {get{return nodes.AsReadOnly();}}
        public float Integrity(int n){return integrity[Mathf.Clamp(n,0,2)];}
        public string HintKey {get{return "x.d"+g.day+".hint";}}
        public string StateText {get{return L.F("x.state",Mathf.Min(phase+1,3),3,L.Sector(Sector));}}
        public ExpansionCampaign(PigeonGame game){g=game;}
        public static int GoalRequirement(int day,int goal)
        {
            int[][] counts={new[]{1,3,8},new[]{3,1,3},new[]{1,4,12},new[]{3,4,8},new[]{3,3,3},new[]{3,2,3},new[]{3,1,3},new[]{3,1,3},new[]{1,1,3},new[]{3,9,3}};
            return day<21||day>30?1:counts[day-21][Mathf.Clamp(goal,0,2)];
        }
        public int GoalCount(int goal){return GoalRequirement(g.day,goal);}
        public float Value(int goal){return values[Mathf.Clamp(goal,0,2)];}
        public int[] RequiredRoles
        {
            get
            {
                if(!Enabled||Complete)return new int[0];
                switch(g.day)
                {
                    case 21:return phase==0?new[]{4}:phase==1?new[]{6}:new[]{0,6};
                    case 22:return phase==0?new[]{2}:phase==1?new[]{4}:new[]{1,4};
                    case 23:return phase==0?new[]{4}:phase==1?new[]{1}:new[]{6,0};
                    case 24:return phase==0?new[]{4}:phase==1?new[]{5}:new[]{6};
                    case 25:return phase==0?new[]{0}:phase==1?new[]{4}:index==0?new[]{0,1}:index==1?new[]{2,6}:new[]{4,5};
                    case 26:return phase==0?new[]{5}:phase==1?new[]{6}:new[]{5,0};
                    case 27:return phase==0?new[]{2}:phase==1?new[]{4}:new[]{0,5};
                    case 28:return phase==0?new[]{0}:phase==1?new[]{4}:new[]{6};
                    case 29:return phase==0?new[]{0}:phase==1?new[]{4}:new[]{1};
                    default:return phase==0?new[]{0,4}:phase==1?new[]{1}:index==0?new[]{0}:index==1?new[]{6}:new[]{5};
                }
            }
        }
        int Zone(Vector3 p){return ComicScenarios.Zone(p);}
        public Vector3 GoalFocus(int goal){return Focus;}
        public Vector3 Focus
        {
            get
            {
                if(!Enabled||nodes.Count==0)return g.SectorPoint(0);
                if(Complete)return anchor;
                if(g.day==21)return phase==1?nodes[Mathf.Min(index,2)].position:anchor;
                if(g.day==22)return phase==0?nodes[Mathf.Min(index,2)].position:anchor;
                if(g.day==23)return phase==1?(cargo.Count>0?anchor:nodes[0].position):anchor;
                if(g.day==24)return phase==0?nodes[Mathf.Min(index,2)].position:phase==1?EnemyFocus():nodes[RepairIndex()].position;
                if(g.day==25)return nodes[Mathf.Min(index,2)].position;
                if(g.day==26)return phase==1?nodes[Mathf.Min(index,1)].position:anchor;
                if(g.day==27)return phase==0?nodes[Mathf.Min(index,2)].position:anchor;
                if(g.day==28)return phase==1?anchor:nodes[Mathf.Min(index,2)].position;
                if(g.day==29)return phase==2&&cargo.Count>0?nodes[0].position:anchor;
                return nodes[Mathf.Min(index,2)].position;
            }
        }
        public int Sector {get{return Zone(Focus);}}
        Vector3 EnemyFocus(){var e=enemies.FirstOrDefault(a=>!a.defeated&&a.body.gameObject.activeSelf);return e==null?anchor:e.body.position;}
        int WorstIntegrity(){int n=0;for(int i=1;i<3;i++)if(integrity[i]<integrity[n])n=i;return n;}
        int RepairIndex(){for(int i=0;i<3;i++)if(integrity[i]<.8f)return i;return 1;}
        bool Available(BirdState b){return b.body!=null&&b.caught<=0&&b.recall<=0&&b.energy>=.18f&&b.obsession<=0&&b.action!=3;}
        bool Required(BirdState b){return RequiredRoles.Contains(b.action);}
        public bool Controls(BirdState b)
        {
            if(!Enabled||Complete||!Available(b)||b.sector!=Sector)return false;
            if(g.day==29&&phase==2&&b.action==5&&Targets.Any())return true;
            if(!Required(b))return false;
            if(g.day==30&&phase==1&&b.action==1&&g.stock<=0)return false;
            return true;
        }
        public bool Steer(BirdState b)
        {
            if(!Controls(b))return false;Vector3 p=Focus;string key=b.action==0||b.action==2?"x.action.search":b.action==6?"x.action.help":b.action==5?"j.action.chase":"x.action.work";
            if((g.day==24&&phase==1||g.day==26&&phase==2||g.day==29&&phase==2)&&b.action==5)
            {
                var target=Targets.OrderBy(t=>Flat(b.body.position,t.position)).FirstOrDefault();if(target!=null)p=target.position;
            }
            if(g.day==23&&phase==1&&b.action==1){p=cargo.ContainsKey(b)?anchor:nodes[0].position;key="x.action.carry";}
            if(g.day==29&&phase==2&&b.action==1){p=cargo.ContainsKey(b)?nodes[0].position:anchor;key="x.action.carry";}
            if(g.day==25&&phase==2||g.day==30&&phase==2)key="x.action.perform";
            if(g.day==21&&phase==2)key="x.action.rehab";
            if(g.day==22&&phase==2)key="x.action.recycle";
            if(g.day==23&&phase==2)key="x.action.cool";
            if(g.day==24&&phase==1)key="x.action.fight";
            if(g.day==25&&phase==0)key="x.action.soundcheck";
            if(g.day==25&&phase==1)key="x.action.tune";
            if(g.day==26&&phase==0)key="x.action.train";
            if(g.day==26&&phase==2)key=b.action==0?"x.action.referee":"x.action.fight";
            if(g.day==27&&phase==2)key=b.action==0?"x.action.aim":"x.action.launch";
            if(g.day==28&&phase==2)key="x.action.extinguish";
            if(g.day==29)key=phase==0?"x.action.decode":phase==1?"x.action.open":b.action==5?"x.action.fight":"x.action.carry";
            if(g.day==30&&phase==1)key="x.action.serve";
            // Distinct offsets make duos visible while keeping both agents within the interaction radius.
            int member=Array.IndexOf(RequiredRoles,b.action);Vector3 offset=RequiredRoles.Length>1?new Vector3(member==0?-.65f:.65f,0,-.7f):new Vector3(0,0,-.5f);
            b.destination=new Vector3(p.x,.12f,p.z)+offset;b.focus=p+Vector3.up*.8f;b.status=key;
            b.activity=b.action==4?BirdActivity.Building:b.action==6?BirdActivity.Helping:b.action==5?BirdActivity.Pursuing:b.action==0?BirdActivity.Watching:b.action==1?BirdActivity.FoodMove:BirdActivity.Exploring;
            return true;
        }
        static float Flat(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
        BirdState Near(int role,Vector3 p,float range=3.3f){return g.birds.FirstOrDefault(b=>Available(b)&&b.action==role&&b.sector==Zone(p)&&Flat(b.body.position,p)<range);}
        bool Duo(int a,int b,Vector3 p){return Near(a,p)!=null&&Near(b,p)!=null;}
        Transform Prop(string name,Vector3 p,string color,float h=1)
        {
            var t=PigeonWorld.Group(name,root,p).transform;
            PigeonWorld.Part("Base",t,new Vector3(0,.18f,0),new Vector3(1.4f,.35f,1.2f),"526E65");
            PigeonWorld.Part("Object",t,new Vector3(0,.4f+h*.4f,0),new Vector3(.9f,h,.7f),color);return t;
        }
        Transform Bird(string name,Vector3 p,string color="849AA5")
        {
            var t=PigeonWorld.Bird(root,name,color).transform;t.position=p;return t;
        }
        void ThreeNodes(Vector3 center,string label,string color)
        {
            for(int i=0;i<3;i++)nodes.Add(Prop(label+" "+(i+1),center+new Vector3((i-1)*3.5f,0,0),color));
        }
        void HidePlaceholder(Transform t)
        {
            var block=t.Find("Object");if(block!=null)block.gameObject.SetActive(false);
        }
        Transform Detail(string name,Transform parent,Vector3 p,Vector3 size,string color,PrimitiveType primitive=PrimitiveType.Cube)
        {
            return PigeonWorld.Part(name,parent,p,size,color,primitive).transform;
        }
        Transform FrontDisc(string name,Transform parent,Vector3 p,float diameter,string color)
        {
            var disc=Detail(name,parent,p,new Vector3(diameter,.055f,diameter),color,PrimitiveType.Cylinder);disc.localEulerAngles=new Vector3(90,0,0);return disc;
        }
        Transform Sock(Transform parent,Vector3 p,float scale)
        {
            var sock=PigeonWorld.Group("Knitted sock",parent,p).transform;sock.localScale=Vector3.one*scale;
            Detail("Sock leg",sock,new Vector3(0,.17f,0),new Vector3(.28f,.75f,.25f),"C8ADCE");
            Detail("Sock toe",sock,new Vector3(.2f,-.13f,0),new Vector3(.55f,.25f,.25f),"C8ADCE");
            Detail("Sock cuff",sock,new Vector3(0,.48f,0),new Vector3(.32f,.13f,.29f),"EFE5D8");return sock;
        }
        void PaperStack(Transform t)
        {
            HidePlaceholder(t);
            for(int i=0;i<6;i++)Detail("Paper sheet",t,new Vector3((i%2)*.035f,.42f+i*.065f,0),new Vector3(1.05f,.05f,.8f),i%2==0?"EFE8D4":"DBD3BD");
            Detail("Red bureaucratic stamp",t,new Vector3(.18f,.84f,0),new Vector3(.32f,.045f,.23f),"BD6F60");
        }
        void Crusher(Transform t)
        {
            HidePlaceholder(t);
            Detail("Press pedestal",t,new Vector3(0,.4f,0),new Vector3(1.5f,.45f,1.2f),"718B82");
            for(int s=-1;s<=1;s+=2)Detail("Press upright",t,new Vector3(s*.6f,1,0),new Vector3(.16f,1.35f,.2f),"596D69");
            Detail("Press crossbar",t,new Vector3(0,1.7f,0),new Vector3(1.5f,.24f,.7f),"8DADA3");
            Detail("Press piston",t,new Vector3(0,1.38f,0),new Vector3(.15f,.4f,.15f),"CED1BC",PrimitiveType.Cylinder);
            Detail("Compression plate",t,new Vector3(0,1.12f,0),new Vector3(1.15f,.14f,.85f),"A9B5A4");
            Detail("Paper intake slot",t,new Vector3(0,.75f,-.64f),new Vector3(1.05f,.16f,.07f),"243A38");
            for(int i=0;i<4;i++)Detail("Fed paper",t,new Vector3((i%2)*.035f,.67f+i*.055f,-.22f),new Vector3(.88f,.04f,.6f),"EFE8D4");
            Detail("Press control button",t,new Vector3(.68f,1.38f,-.37f),new Vector3(.17f,.17f,.1f),"E3BD73");
        }
        void Refrigerator(Transform t)
        {
            HidePlaceholder(t);
            Detail("Fridge cabinet",t,new Vector3(0,1.15f,0),new Vector3(1.25f,2,1),"8FB8B7");
            Detail("Lower fridge door",t,new Vector3(0,.92f,-.55f),new Vector3(1.08f,1.13f,.12f),"C2DBD2");
            Detail("Freezer door",t,new Vector3(0,1.8f,-.55f),new Vector3(1.08f,.57f,.12f),"D5E5D6");
            Detail("Fridge handle",t,new Vector3(.4f,.98f,-.67f),new Vector3(.07f,.5f,.1f),"526D6B");
            for(int s=-1;s<=1;s+=2)
            {
                Detail("Fridge frightened eye",t,new Vector3(s*.24f,1.9f,-.64f),new Vector3(.2f,.23f,.09f),"F4EBD6",PrimitiveType.Sphere);
                Detail("Fridge pupil",t,new Vector3(s*.24f,1.88f,-.7f),new Vector3(.07f,.12f,.04f),"263C3B",PrimitiveType.Sphere);
            }
            Detail("Fridge worried mouth",t,new Vector3(0,1.65f,-.65f),new Vector3(.26f,.06f,.045f),"526D6B");
            for(int i=0;i<4;i++)Detail("Cooling grille",t,new Vector3(0,.52f+i*.16f,.54f),new Vector3(.9f,.06f,.06f),"526D6B");
        }
        void SandCastle(Transform t)
        {
            HidePlaceholder(t);
            Detail("Sand castle keep",t,new Vector3(0,.75f,0),new Vector3(1.25f,.85f,1.05f),"D0B17D");
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                Detail("Sand turret",t,new Vector3(x*.62f,.9f,z*.47f),new Vector3(.48f,1.2f,.48f),"DFC18E",PrimitiveType.Cylinder);
                for(int c=0;c<3;c++)Detail("Turret crenellation",t,new Vector3(x*.62f+(c-1)*.14f,1.56f,z*.47f),new Vector3(.09f,.17f,.18f),"DFC18E");
            }
            Detail("Castle gate",t,new Vector3(0,.61f,-.56f),new Vector3(.36f,.58f,.06f),"876F4D");
            Detail("Castle flagpole",t,new Vector3(.6f,1.9f,.45f),new Vector3(.045f,.8f,.045f),"876F4D");
            Detail("Castle tiny pennant",t,new Vector3(.84f,2.15f,.45f),new Vector3(.44f,.2f,.045f),"ADCFAB");
        }
        void ConcertSpeaker(Transform t)
        {
            HidePlaceholder(t);
            Detail("Speaker cabinet",t,new Vector3(.2f,.98f,.15f),new Vector3(.95f,1.35f,.7f),"4C6268");
            FrontDisc("Speaker bass cone",t,new Vector3(.2f,.77f,-.24f),.64f,"263C42");
            FrontDisc("Speaker bass cap",t,new Vector3(.2f,.77f,-.28f),.25f,"A1B6B2");
            FrontDisc("Speaker tweeter",t,new Vector3(.2f,1.4f,-.24f),.3f,"263C42");
            Detail("Microphone stand",t,new Vector3(-.65f,.95f,-.4f),new Vector3(.055f,1.5f,.055f),"8DA9A1");
            Detail("Microphone foot",t,new Vector3(-.65f,.25f,-.4f),new Vector3(.58f,.06f,.4f),"526D6B");
            Detail("Microphone head",t,new Vector3(-.65f,1.73f,-.4f),new Vector3(.16f,.25f,.16f),"263C42",PrimitiveType.Sphere);
        }
        void Catapult(Transform t)
        {
            HidePlaceholder(t);
            Detail("Catapult chassis",t,new Vector3(0,.47f,0),new Vector3(1.7f,.2f,1.5f),"A38158");
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                var wheel=Detail("Catapult wheel",t,new Vector3(x*.7f,.33f,z*.72f),new Vector3(.56f,.15f,.56f),"52665B",PrimitiveType.Cylinder);wheel.localEulerAngles=new Vector3(90,0,0);
            }
            for(int s=-1;s<=1;s+=2){var beam=Detail("Catapult support",t,new Vector3(s*.45f,.87f,0),new Vector3(.15f,1.05f,.18f),"B99361");beam.localEulerAngles=new Vector3(0,0,s*18);}
            catapultArm=PigeonWorld.Group("Catapult throwing arm",t,new Vector3(0,1.1f,0)).transform;catapultArm.localEulerAngles=new Vector3(-35,0,0);
            Detail("Catapult arm beam",catapultArm,new Vector3(0,0,-.08f),new Vector3(.17f,.17f,1.8f),"CBA46D");
            Detail("Catapult spoon",catapultArm,new Vector3(0,.06f,.8f),new Vector3(.65f,.12f,.6f),"DCC28F",PrimitiveType.Cylinder);
            Detail("Catapult counterweight",catapultArm,new Vector3(0,-.25f,-.85f),new Vector3(.45f,.5f,.45f),"7C8170");
            Sock(catapultArm,new Vector3(0,.16f,.8f),.4f);
        }
        void Blower(Transform t)
        {
            HidePlaceholder(t);
            Detail("Blower housing",t,new Vector3(0,.95f,0),new Vector3(1.45f,1.15f,.85f),"8DACA1");
            FrontDisc("Blower fan shroud",t,new Vector3(0,1,-.5f),1.3f,"4F6E67");
            blowerRotor=PigeonWorld.Group("Blower propeller",t,new Vector3(0,1,-.59f)).transform;
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;var blade=Detail("Fan blade",blowerRotor,new Vector3(Mathf.Sin(a)*.28f,Mathf.Cos(a)*.28f,0),new Vector3(.18f,.63f,.07f),"D2D7BD");blade.localEulerAngles=new Vector3(0,0,-i*90);
            }
            Detail("Fan hub",blowerRotor,Vector3.zero,new Vector3(.25f,.25f,.12f),"E3BD73",PrimitiveType.Sphere);
            for(int s=-1;s<=1;s+=2)Detail("Blower foot",t,new Vector3(s*.5f,.32f,0),new Vector3(.2f,.25f,1.1f),"526D6B");
        }
        void Vault(Transform t,Transform panel)
        {
            HidePlaceholder(t);
            Detail("Vault steel shell",t,new Vector3(0,1.25f,.25f),new Vector3(1.65f,2.2f,1.2f),"819DA0");
            Detail("Vault inner darkness",t,new Vector3(0,1.12f,-.38f),new Vector3(1.4f,1.8f,.045f),"314B4C");
            for(int i=0;i<3;i++)Detail("Visible crumb reserve",t,new Vector3((i-1)*.35f,.57f,-.43f),new Vector3(.28f,.18f,.22f),"E3BD73");
            FrontDisc("Vault wheel rim",panel,new Vector3(0,0,-.14f),.6f,"526D6B");
            FrontDisc("Vault wheel inset",panel,new Vector3(0,0,-.18f),.44f,"E3BD73");
            Detail("Vault wheel spoke H",panel,new Vector3(0,0,-.23f),new Vector3(.65f,.055f,.055f),"526D6B");
            Detail("Vault wheel spoke V",panel,new Vector3(0,0,-.23f),new Vector3(.055f,.65f,.055f),"526D6B");
            Detail("Vault handle",panel,new Vector3(.42f,.1f,-.16f),new Vector3(.075f,.42f,.1f),"526D6B");
        }
        void AddEnemy(Vector3 p,int hp,string label)
        {
            var e=new ExpansionEnemy{health=hp};e.body=PigeonWorld.Bird(root,label,g.day==29?"E2E1D0":"AD9165",g.day!=29,g.day==29).transform;e.body.position=p;
            e.stars=PigeonWorld.Group("Cartoon stars",e.body,new Vector3(0,1.4f,0)).transform;
            for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;PigeonWorld.Part("Star",e.stars,new Vector3(Mathf.Sin(a)*.45f,0,Mathf.Cos(a)*.45f),Vector3.one*.14f,"E3BD73").transform.localEulerAngles=new Vector3(0,0,45);}
            e.stars.gameObject.SetActive(false);e.body.gameObject.SetActive(false);enemies.Add(e);
        }
        public void Reset()
        {
            foreach(var held in cargoVisual.Values)if(held!=null){held.gameObject.SetActive(false);UnityEngine.Object.Destroy(held.gameObject);}cargoVisual.Clear();
            if(root!=null){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}nodes.Clear();decor.Clear();enemies.Clear();ready.Clear();cargo.Clear();Array.Clear(values,0,3);Array.Clear(meters,0,3);Array.Clear(complete,0,3);Array.Clear(served,0,3);
            for(int i=0;i<3;i++)integrity[i]=1;phase=0;index=0;clock=0;pulse=0;paid=false;paidNode=-1;temperature=.8f;projectile=null;flight=0;pendingShot=0;catapultArm=null;blowerRotor=null;
            if(!Enabled)return;root=PigeonWorld.Group("EXPANSION / DAY "+g.day,g.dynamicRoot,Vector3.zero).transform;
            int z=g.day==21||g.day==24||g.day==27?0:g.day==22||g.day==25||g.day==29?1:2;
            anchor=g.SectorPoint(z)+new Vector3(0,0,-3.5f);
            switch(g.day)
            {
                case 21:
                    machine=Prop("Rehabilitation table",anchor,"BBD4B1",.5f);
                    for(int i=0;i<3;i++){var patient=Bird("Sleeping champion "+i,anchor+new Vector3((i-1)*3.5f,0,2.5f));patient.localEulerAngles=new Vector3(0,0,55);PigeonWorld.Part("Bandage",patient,new Vector3(0,.6f,.2f),new Vector3(.42f,.15f,.4f),"F0EBDD");nodes.Add(patient);}break;
                case 22:machine=Prop("Administrative paper crusher",anchor,"B19D7C",1.2f);Crusher(machine);ThreeNodes(anchor+Vector3.forward*2.5f,"Stack of forms","E9DEB8");foreach(var n in nodes)PaperStack(n);break;
                case 23:
                    anchor=new Vector3(-1,0,3);machine=Prop("Panicking refrigerator",anchor,"AED2CF",1.8f);Refrigerator(machine);nodes.Add(Prop("Ice depot",new Vector3(-7,0,4),"B8E1DC",.7f));break;
                case 24:
                    ThreeNodes(anchor,"Protected sand castle","D0B17D");machine=nodes[1];foreach(var n in nodes)SandCastle(n);
                    for(int i=0;i<4;i++){AddEnemy(anchor+new Vector3((i-1.5f)*2,0,4.5f),2,"Duck demolisher "+i);PigeonWorld.Part("Hard hat",enemies[i].body,new Vector3(0,1.17f,.23f),new Vector3(.5f,.18f,.45f),"E3BD73");}break;
                case 25:
                    ThreeNodes(anchor,"Concert stage","BAA3C2");machine=nodes[1];foreach(var n in nodes)ConcertSpeaker(n);
                    for(int i=0;i<6;i++)decor.Add(Bird("Concert audience "+i,anchor+new Vector3((i-2.5f)*1.2f,0,3)));break;
                case 26:
                    machine=Prop("Sock wrestling dummy",anchor,"BC8E7A",1.2f);for(int i=0;i<2;i++)nodes.Add(Bird("Warm-up champion "+i,anchor+new Vector3((i*2-1)*2.5f,0,2.5f)));
                    for(int i=0;i<3;i++)AddEnemy(anchor+Vector3.forward*1.5f,2+i,"Sock wrestler round "+(i+1));
                    for(int i=0;i<4;i++)PigeonWorld.Part("Ring post",root,anchor+new Vector3(i%2==0?-2.4f:2.4f,.8f,i<2?-1.8f:2.4f),new Vector3(.15f,1.6f,.15f),"D7B785");
                    Detail("Wrestling canvas",root,anchor+new Vector3(0,.12f,.3f),new Vector3(4.85f,.075f,4.3f),"9AADA0");
                    for(int level=0;level<3;level++)
                    {
                        float h=.6f+level*.4f;
                        Detail("Ring front rope",root,anchor+new Vector3(0,h,-1.8f),new Vector3(4.8f,.055f,.055f),"C67F6C");
                        Detail("Ring back rope",root,anchor+new Vector3(0,h,2.4f),new Vector3(4.8f,.055f,.055f),"C67F6C");
                        Detail("Ring left rope",root,anchor+new Vector3(-2.4f,h,.3f),new Vector3(.055f,.055f,4.2f),"C67F6C");
                        Detail("Ring right rope",root,anchor+new Vector3(2.4f,h,.3f),new Vector3(.055f,.055f,4.2f),"C67F6C");
                    }break;
                case 27:
                    machine=Prop("Laundry catapult",anchor,"AA8A60",1);Catapult(machine);ThreeNodes(anchor+Vector3.forward*2,"Lost sock","C8ADCE");
                    foreach(var n in nodes){HidePlaceholder(n);Sock(n,new Vector3(0,.82f,0),.9f);}
                    for(int i=0;i<3;i++)decor.Add(Prop("Bureaucratic banner "+i,new Vector3(5+i*4,0,5),"ACB9B2",2));break;
                case 28:
                    machine=Prop("Industrial pigeon blower",anchor,"9DBDB4",1.2f);Blower(machine);ThreeNodes(anchor+Vector3.forward*2,"Smouldering bin","C27451");
                    foreach(var n in nodes)for(int i=0;i<3;i++)PigeonWorld.Part("Flame",n,new Vector3((i-1)*.23f,1.2f+i*.12f,0),new Vector3(.3f,.6f,.3f),i%2==0?"E7BE5A":"CE7747",PrimitiveType.Sphere);break;
                case 29:
                    anchor=new Vector3(11,0,-5.5f);machine=Prop("Crumb bank vault",anchor,"8DADB0",2);door=PigeonWorld.Part("Vault door",machine,new Vector3(0,1,-.5f),new Vector3(1.2f,1.5f,.15f),"E3BD73").transform;Vault(machine,door);
                    nodes.Add(Prop("Safe deposit",new Vector3(3,0,-5),"ADCFAB",.6f));for(int i=0;i<2;i++)AddEnemy(anchor+new Vector3((i*2-1)*3,0,2.5f),3,"Crumb bank guard "+i);break;
                default:
                    for(int i=0;i<3;i++){nodes.Add(Prop("Autonomy festival stand "+i,g.SectorPoint(i)+new Vector3(0,0,-3.5f),i==0?"ADCFAB":i==1?"E3BD73":"90C2CF",.7f));decor.Add(Bird("Festival delegate "+i,nodes[i].position+Vector3.forward*2));}anchor=nodes[0].position;break;
            }
        }
        public IEnumerable<Transform> Targets {get{return enemies.Where(e=>Targetable(e.body)).Select(e=>e.body);}}
        public bool Targetable(Transform t)
        {
            if(!Enabled||Complete)return false;var e=enemies.Find(a=>a.body==t);if(e==null||e.defeated||!e.body.gameObject.activeSelf||e.stun>0)return false;
            return g.day==24&&phase==1||g.day==26&&phase==2&&Near(0,anchor,7)!=null||g.day==29&&phase==2;
        }
        public void WeaponHit(Transform t){if(g.running&&!g.InputBlocked&&Targetable(t))Hit(enemies.Find(e=>e.body==t),null);}
        void Hit(ExpansionEnemy e,BirdState b)
        {
            if(e==null||!Targetable(e.body))return;e.health--;e.stun=.7f;e.stars.gameObject.SetActive(true);
            if(b!=null){b.energy=Mathf.Max(.18f,b.energy-(g.day==26?.07f:.025f));b.exposure=Mathf.Clamp01(b.exposure+.015f);b.resultKey="j.result.hit";b.resultTime=2;}
            g.AddLog("x.log.hit");PigeonSound.Impact();
            if(e.health<=0)
            {
                e.defeated=true;e.body.localEulerAngles=new Vector3(0,0,65);
                if(g.day==24)values[1]++;
                if(g.day==26){values[2]++;if(values[2]<3){int next=Mathf.RoundToInt(values[2]);enemies[next].body.gameObject.SetActive(true);}}
            }
        }
        void Advance()
        {
            if(machine!=null&&(g.day==21&&phase==0||g.day==22&&phase==1||g.day==23&&phase==0||g.day==27&&phase==1||g.day==28&&phase==1))
                PigeonWorld.Part("Operational seal",machine,new Vector3(0,2.1f,0),Vector3.one*.3f,"ADCFAB",PrimitiveType.Sphere);
            foreach(var held in cargoVisual.Values)if(held!=null){held.gameObject.SetActive(false);UnityEngine.Object.Destroy(held.gameObject);}cargoVisual.Clear();
            values[phase]=GoalCount(phase);phase++;g.AddLog("x.log.stage",phase);PigeonSound.Success();index=0;pulse=0;paid=false;paidNode=-1;Array.Clear(meters,0,3);Array.Clear(complete,0,3);ready.Clear();cargo.Clear();
            if(phase>=3)return;
            if(g.day==24&&phase==1||g.day==29&&phase==2)foreach(var e in enemies)e.body.gameObject.SetActive(true);
            if(g.day==26&&phase==2)enemies[0].body.gameObject.SetActive(true);
        }
        bool BuildWork(float dt,int cost,float need,Vector3 p)
        {
            var builder=Near(4,p);if(builder==null)return false;
            if(!paid){if(g.tech.materials<cost)return false;g.tech.materials-=cost;paid=true;}
            float workers=g.birds.Count(b=>Available(b)&&b.action==4&&b.sector==Zone(p)&&Flat(b.body.position,p)<3.3f);
            pulse+=dt*workers*(Near(0,p)!=null?1.3f:1);return pulse>=need;
        }
        bool Channel(float dt,int role,float need,Vector3 p)
        {
            var bird=Near(role,p);if(bird==null)return false;pulse+=dt;
            if(role==6)bird.energy=Mathf.Max(.18f,bird.energy-dt*.003f);
            return pulse>=need;
        }
        void CompleteNode()
        {
            if(index<nodes.Count){var t=nodes[index];var renderer=t.GetComponentInChildren<Renderer>();if(renderer!=null)renderer.sharedMaterial=PigeonWorld.Mat("ADCFAB");}
            index++;pulse=0;paid=false;paidNode=-1;
        }
        void Courier(float dt,Vector3 from,Vector3 to,int count)
        {
            foreach(var b in g.birds)
            {
                if(!Available(b)||b.action!=1||b.sector!=Zone(from))continue;
                if(!cargo.ContainsKey(b)&&Flat(b.body.position,from)<2.2f)
                {
                    cargo[b]=1;cargoVisual[b]=PigeonWorld.Part(g.day==23?"Carried ice":"Carried crumb bag",b.body,new Vector3(.32f,.42f,-.08f),new Vector3(.32f,.38f,.4f),g.day==23?"B8E1DC":"C4A372").transform;PigeonSound.Click();
                }
                else if(cargo.ContainsKey(b)&&Flat(b.body.position,to)<2.2f)
                {
                    cargo.Remove(b);Transform held;if(cargoVisual.TryGetValue(b,out held)){if(held!=null){held.gameObject.SetActive(false);UnityEngine.Object.Destroy(held.gameObject);}cargoVisual.Remove(b);}
                    values[1==phase?1:2]++;if(g.day==23)temperature=Mathf.Max(0,temperature-.2f);
                    PigeonWorld.Part("Delivered cargo",root,to+new Vector3((values[phase]%3-1)*.4f,.8f+(int)(values[phase]/3)*.25f,.45f),new Vector3(.32f,.25f,.3f),g.day==23?"B8E1DC":"C4A372");PigeonSound.Coo();
                }
                if(g.day==29&&enemies.Any(e=>!e.defeated&&Flat(e.body.position,b.body.position)<2.5f))b.exposure=Mathf.Clamp01(b.exposure+dt*.006f);
                if(values[phase]>=count)break;
            }
        }
        public void Tick(float dt)
        {
            if(!Enabled||Complete||!g.running||g.InputBlocked||dt<=0)return;clock+=dt;
            if(catapultArm!=null)catapultArm.localRotation=Quaternion.Euler(-35+(phase==2?Mathf.Sin(clock*2)*8:0),0,0);
            if(blowerRotor!=null&&phase==2)blowerRotor.localRotation=Quaternion.Euler(0,0,clock*420);
            foreach(var e in enemies){e.stun=Mathf.Max(0,e.stun-dt);e.stars.gameObject.SetActive(e.defeated||e.stun>0);e.stars.localRotation=Quaternion.Euler(0,clock*160,0);}
            foreach(var b in g.birds)
            {
                if(!Available(b)||b.action!=5||b.sector!=Sector)continue;float next;ready.TryGetValue(b,out next);if(clock<next)continue;
                var enemy=Targets.OrderBy(t=>Flat(t.position,b.body.position)).FirstOrDefault();
                if(enemy!=null&&Flat(enemy.position,b.body.position)<2.4f){Hit(enemies.Find(e=>e.body==enemy),b);ready[b]=clock+g.tech.AttackCooldown(b);}
            }
            switch(g.day)
            {
                case 21:
                    if(phase==0){if(BuildWork(dt,3,12,anchor))Advance();}
                    else if(phase==1)
                    {
                        if(Channel(dt,6,6,Focus)){nodes[index].localRotation=Quaternion.identity;values[1]++;if(g.stock>0){g.stock--;g.foodSpentToday++;}CompleteNode();if(values[1]>=3)Advance();}
                    }
                    else if(Duo(0,6,anchor)){values[2]+=dt;for(int i=0;i<nodes.Count;i++)nodes[i].localEulerAngles=new Vector3(0,Mathf.Sin(clock*4+i)*25,Mathf.Sin(clock*5+i)*12);if(values[2]>=8)Advance();}break;
                case 22:
                    if(phase==0){if(Channel(dt,2,2,Focus)){nodes[index].gameObject.SetActive(false);values[0]++;CompleteNode();if(values[0]>=3)Advance();}}
                    else if(phase==1){if(BuildWork(dt,4,12,anchor))Advance();}
                    else if(Duo(1,4,anchor)){pulse+=dt;if(pulse>=2){pulse=0;g.tech.materials=Mathf.Min(30,g.tech.materials+2);values[2]++;machine.localRotation=Quaternion.Euler(0,values[2]*15,0);if(values[2]>=3)Advance();}}break;
                case 23:
                    temperature=Mathf.Min(1,temperature+dt*.002f);
                    if(phase==0){if(BuildWork(dt,3,10,anchor))Advance();}
                    else if(phase==1){Courier(dt,nodes[0].position,anchor,4);if(values[1]>=4)Advance();}
                    else
                    {
                        if(Duo(6,0,anchor)){temperature=Mathf.Max(0,temperature-dt*.04f);if(temperature<=.4f)values[2]+=dt;}
                        else values[2]=Mathf.Max(0,values[2]-dt*.25f);
                        if(values[2]>=12)Advance();
                    }break;
                case 24:
                    if(phase==0)
                    {
                        if(BuildWork(dt,2,6,Focus)){PigeonWorld.Part("Sand battlements",nodes[index],new Vector3(0,1.3f,0),new Vector3(1.4f,.25f,.8f),"E3BD73");values[0]++;CompleteNode();if(values[0]>=3)Advance();}
                    }
                    else if(phase==1)
                    {
                        for(int i=0;i<enemies.Count;i++)
                        {
                            var e=enemies[i];if(e.defeated||e.stun>0)continue;var target=nodes[i%3];e.body.position=Vector3.MoveTowards(e.body.position,target.position,dt*.6f);
                            if(Flat(e.body.position,target.position)<1.6f)integrity[i%3]=Mathf.Max(.25f,integrity[i%3]-dt*.018f);
                        }
                        if(values[1]>=4)Advance();
                    }
                    else
                    {
                        int worst=RepairIndex();var helper=Near(6,nodes[worst].position);
                        if(helper!=null){integrity[worst]=Mathf.Min(1,integrity[worst]+dt*.12f);helper.energy=Mathf.Max(.18f,helper.energy-dt*.003f);}
                        if(integrity.All(h=>h>=.8f)&&helper!=null)values[2]+=dt;
                        if(values[2]>=8)Advance();
                    }break;
                case 25:
                    if(phase==0){if(Channel(dt,0,3,Focus)){values[0]++;CompleteNode();if(values[0]>=3)Advance();}}
                    else if(phase==1){if(BuildWork(dt,1,5,Focus)){PigeonWorld.Part("Tuned loudspeaker",nodes[index],new Vector3(0,1.4f,0),new Vector3(.7f,.7f,.5f),"6C7A83");values[1]++;CompleteNode();if(values[1]>=3)Advance();}}
                    else
                    {
                        int[] pair=RequiredRoles;if(Duo(pair[0],pair[1],Focus))pulse+=dt;
                        if(pulse>=4){values[2]++;CompleteNode();if(values[2]>=3)Advance();}
                        foreach(var t in decor)t.position=new Vector3(t.position.x,.12f+Mathf.Abs(Mathf.Sin(clock*5))*.2f,t.position.z);
                    }break;
                case 26:
                    if(phase==0)
                    {
                        var fighter=Near(5,anchor);if(fighter!=null){float next;ready.TryGetValue(fighter,out next);if(clock>=next){values[0]++;ready[fighter]=clock+2.5f;PigeonSound.Impact();machine.localRotation=Quaternion.Euler(0,0,Mathf.Sin(values[0])*20);if(values[0]>=3)Advance();}}
                    }
                    else if(phase==1){if(Channel(dt,6,4,Focus)){values[1]++;CompleteNode();if(values[1]>=2)Advance();}}
                    else if(values[2]>=3)Advance();break;
                case 27:
                    if(phase==0){if(Channel(dt,2,2,Focus)){values[0]++;nodes[index].gameObject.SetActive(false);CompleteNode();if(values[0]>=3)Advance();}}
                    else if(phase==1){if(BuildWork(dt,4,12,anchor))Advance();}
                    else
                    {
                        if(projectile==null&&Duo(0,5,anchor))
                        {
                            pulse+=dt;if(pulse>=4){pulse=0;pendingShot=Mathf.RoundToInt(values[2]);shotStart=anchor+Vector3.up;shotEnd=decor[pendingShot].position+Vector3.up;
                                projectile=Sock(root,shotStart,.8f);projectile.name="Flying sock";flight=0;PigeonSound.Impact();}
                        }
                        if(projectile!=null)
                        {
                            flight+=dt;float t=Mathf.Clamp01(flight/2.5f);projectile.position=Vector3.Lerp(shotStart,shotEnd,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*6;
                            if(t>=1){decor[pendingShot].localEulerAngles=new Vector3(0,0,75);UnityEngine.Object.Destroy(projectile.gameObject);projectile=null;values[2]++;if(values[2]>=3)Advance();}
                        }
                    }break;
                case 28:
                    if(phase==0){if(Channel(dt,0,3,Focus)){values[0]++;CompleteNode();if(values[0]>=3)Advance();}}
                    else if(phase==1){if(BuildWork(dt,3,12,anchor))Advance();}
                    else
                    {
                        if(Channel(dt,6,4,Focus))
                        {
                            foreach(var part in nodes[index].GetComponentsInChildren<Transform>())if(part.name=="Flame")part.gameObject.SetActive(false);
                            values[2]++;CompleteNode();if(values[2]>=3)Advance();
                        }
                        else if(Near(6,Focus)==null)pulse=Mathf.Max(0,pulse-dt*.15f);
                    }break;
                case 29:
                    if(phase==0){if(Channel(dt,0,6,anchor))Advance();}
                    else if(phase==1){if(BuildWork(dt,4,12,anchor)){door.localEulerAngles=new Vector3(0,85,0);Advance();}}
                    else{Courier(dt,anchor,nodes[0].position,3);if(values[2]>=3)Advance();}break;
                default:
                    if(phase==0)
                    {
                        if(Duo(0,4,Focus))
                        {
                            if(!paid){if(g.tech.materials<2)break;g.tech.materials-=2;paid=true;}
                            pulse+=dt;if(pulse>=5){PigeonWorld.Part("Festival canopy",nodes[index],new Vector3(0,1.5f,0),new Vector3(2,.15f,1.5f),"ADCFAB");values[0]++;CompleteNode();if(values[0]>=3)Advance();}
                        }
                    }
                    else if(phase==1)
                    {
                        if(g.stock>0&&Near(1,Focus)!=null){pulse+=dt;if(pulse>=2){pulse=0;g.stock--;g.foodSpentToday++;values[1]++;served[index]++;if(served[index]>=3)CompleteNode();if(values[1]>=9)Advance();}}
                    }
                    else
                    {
                        int role=index==0?0:index==1?6:5;if(Near(role,Focus)!=null)pulse+=dt;
                        if(pulse>=6){values[2]++;decor[index].localEulerAngles=new Vector3(0,0,15);CompleteNode();if(values[2]>=3)Advance();}
                    }break;
            }
        }
    }
}

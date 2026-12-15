using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    [Serializable] public sealed class CityProgress
    {
        public int version=1;public int[] levels=new int[12];
        public CityProgress(){levels[0]=1;}
    }
    public sealed class CitySystem
    {
        readonly PigeonGame g;
        public static readonly int[] Max={3,2,2,2,2,2,3,2,2,2,2,2};
        static readonly int[] Price={180,150,100,90,100,140,90,100,120,80,160,120};
        static readonly int[] Step={80,80,60,60,80,80,50,60,60,50,80,80};
        public static readonly Vector3[] Positions={
            // Every plot sits on a lawn, clear of the paths, the café square and the pond.
            new Vector3(2.6f,0,-9.6f),new Vector3(-11,0,-9.6f),new Vector3(-14.6f,0,3.6f),new Vector3(15,0,-9.6f),
            new Vector3(-16,0,12),new Vector3(16,0,12),new Vector3(17,0,4.3f),new Vector3(5.2f,0,13.4f),
            new Vector3(-8.4f,0,13.2f),new Vector3(-15,0,-9.6f),new Vector3(11,0,-9.6f),new Vector3(7,0,-9.6f)};
        static readonly string[] Colors={"849AA5","ADCFAB","86B8C5","D5A36C","BFD4C0","C6BDA0","E3BD73","94B9A2","7FADB4","9AB876","B78772","B9A4C5"};
        readonly Transform[] buildings=new Transform[12];
        readonly int[] rendered=Enumerable.Repeat(-1,12).ToArray();
        readonly Dictionary<Transform,float> frightened=new Dictionary<Transform,float>();
        bool resumeAfterCity;
        Camera mapCamera;public RenderTexture mapView;bool showingAgent;
        Transform portrait;BirdState portraitBird;int portraitUtility=-1,portraitWeapon=-1;
        public CitySystem(PigeonGame game){g=game;CreateMapCamera();Ensure(false);RefreshBuildings();foreach(var b in g.birds)Mount(b);}
        void CreateMapCamera()
        {
            mapView=new RenderTexture(1024,768,24){name="Pigeon city overview"};mapView.Create();
            mapCamera=new GameObject("CITY OVERVIEW").AddComponent<Camera>();mapCamera.transform.SetParent(g.dynamicRoot);
            mapCamera.transform.position=new Vector3(1,40,2);mapCamera.transform.rotation=Quaternion.Euler(90,0,0);
            mapCamera.orthographic=true;mapCamera.orthographicSize=20;mapCamera.aspect=46f/40f;mapCamera.nearClipPlane=.1f;mapCamera.farClipPlane=120;
            mapCamera.targetTexture=mapView;mapCamera.clearFlags=CameraClearFlags.SolidColor;mapCamera.backgroundColor=PigeonWorld.Hex("29413B");mapCamera.depth=-50;mapCamera.enabled=false;
        }
        public void ShowOverview()
        {
            if(!showingAgent||mapCamera==null)return;showingAgent=false;
            mapCamera.orthographic=true;mapCamera.orthographicSize=20;mapCamera.aspect=46f/40f;mapCamera.cullingMask=~0;
            if(portrait!=null)portrait.gameObject.SetActive(false);
            mapCamera.transform.position=new Vector3(1,40,2);mapCamera.transform.rotation=Quaternion.Euler(90,0,0);
        }
        public void ShowAgent(BirdState bird)
        {
            if(mapCamera==null||bird.body==null)return;
            if(portrait==null||portraitBird!=bird||portraitUtility!=bird.utility||portraitWeapon!=bird.weapon)
            {
                if(portrait!=null){portrait.gameObject.SetActive(false);UnityEngine.Object.Destroy(portrait.gameObject);}
                portrait=UnityEngine.Object.Instantiate(bird.body.gameObject,g.dynamicRoot).transform;
                portrait.name="Equipment portrait";portrait.position=new Vector3(80,-30,80);portrait.rotation=Quaternion.identity;
                foreach(var part in portrait.GetComponentsInChildren<Transform>(true)){part.gameObject.layer=30;if(part.name=="Muzzle flash")part.gameObject.SetActive(false);}
                foreach(var renderer in portrait.GetComponentsInChildren<Renderer>(true))renderer.forceRenderingOff=false;
                foreach(var trace in portrait.GetComponentsInChildren<LineRenderer>(true))trace.enabled=false;
                portraitBird=bird;portraitUtility=bird.utility;portraitWeapon=bird.weapon;
            }
            portrait.gameObject.SetActive(true);showingAgent=true;mapCamera.orthographic=false;mapCamera.fieldOfView=35;mapCamera.aspect=826f/286f;mapCamera.cullingMask=1<<30;
            mapCamera.transform.position=portrait.TransformPoint(new Vector3(1.3f,1.05f,1.7f));mapCamera.transform.LookAt(portrait.position+Vector3.up*.58f);
        }
        public void SetMapVisible(bool visible){if(mapCamera!=null)mapCamera.enabled=visible;if(!visible&&portrait!=null)portrait.gameObject.SetActive(false);}
        public void Dispose(){if(portrait!=null)UnityEngine.Object.Destroy(portrait.gameObject);if(mapView!=null){mapView.Release();UnityEngine.Object.Destroy(mapView);}if(mapCamera!=null)UnityEngine.Object.Destroy(mapCamera.gameObject);}
        public void Ensure(bool migrate)
        {
            if(g.cityProgress==null)g.cityProgress=new CityProgress();
            if(g.cityProgress.levels==null||g.cityProgress.levels.Length!=12)g.cityProgress.levels=new int[12];
            for(int i=0;i<12;i++)g.cityProgress.levels[i]=Mathf.Clamp(g.cityProgress.levels[i],0,Max[i]);
            g.cityProgress.levels[0]=Mathf.Max(1,g.cityProgress.levels[0]);
            if(migrate){g.cityProgress.levels[0]=Mathf.Clamp(g.bunker+1,1,3);g.cityProgress.levels[1]=Mathf.Clamp(g.birds.Count-3,0,2);g.cityProgress.levels[2]=Mathf.Clamp(g.lens,0,2);}
            g.lens=Level(2);g.bunker=Level(0)-1;RefreshBuildings();
        }
        public int Level(int id){return g.cityProgress!=null&&g.cityProgress.levels!=null?g.cityProgress.levels[Mathf.Clamp(id,0,11)]:0;}
        public int Cost(int id){return Price[id]+Mathf.Max(0,Level(id)-(id==0?1:0))*Step[id];}
        public float CooperationRange {get{return 12+Level(11)*2;}}
        public float Speed(BirdState b){return PigeonRisk.Speed(b.risk)*(1+Level(7)*.06f+(b.utility==3?.15f:0)-(b.weapon==5?.06f:b.weapon==6?.12f:0));}
        public float RestBonus {get{return 1+Level(4)*.2f;}}
        public int BonusCache {get{return Level(9)*2;}}
        public int SalePrice {get{return 3+Level(6);}}
        public int Parent(int id){return id==5?2:id==7?1:id==8?5:id==10||id==11?3:0;}
        public ActionReadiness CanUpgrade(int id)
        {
            if(id<0||id>=12||Level(id)>=Max[id])return ActionReadiness.No("ct.max");
            if(!g.campaignActive||g.finished)return ActionReadiness.No("ct.campaign");
            if(g.running&&!g.paused)return ActionReadiness.No("ct.pauseBuild");
            if(id==1&&g.birds.Count>=5)return ActionReadiness.No("ct.max");
            int parent=Parent(id);
            if(id!=0&&Level(parent)<1)return ActionReadiness.No("ct.requires",L.T("ct.name."+parent),1);
            if(id==10&&Level(0)<2)return ActionReadiness.No("ct.requires",L.T("ct.name.0"),2);
            return g.funds<Cost(id)?ActionReadiness.No("ui.needCredits",g.funds,Cost(id)):ActionReadiness.Yes();
        }
        public bool Upgrade(int id)
        {
            if(!CanUpgrade(id).allowed)return false;int cost=Cost(id);g.funds-=cost;g.cityProgress.levels[id]++;
            g.lens=Level(2);g.bunker=Level(0)-1;
            if(id==1)g.AddCityRecruit();
            RefreshBuildings();g.PersistCity(cost);g.AddLog("ct.log.build",id,Level(id));PigeonSound.Coo();return true;
        }
        public bool GearUnlocked(int gear)
        {
            return gear==0||gear==1&&Level(3)>=1||gear==2&&Level(3)>=1||gear==3&&Level(3)>=2||gear==4&&Level(4)>=2||gear==5&&Level(10)>=1||gear==6&&Level(10)>=2;
        }
        public int GearBuilding(int gear){return gear==4?4:gear>=5?10:3;}
        public int GearLevel(int gear){return gear==3||gear==4||gear==6?2:1;}
        public bool Equip(BirdState b,int gear)
        {
            if(b==null||gear<0||gear>6||!GearUnlocked(gear)||g.finished)return false;
            if(gear>=5)b.weapon=gear;else b.utility=gear;
            Mount(b);g.PersistCity(0);PigeonSound.Click();return true;
        }
        public void Clear(BirdState b,bool weapon){if(weapon)b.weapon=0;else b.utility=0;Mount(b);g.PersistCity(0);}
        public bool ComboUnlocked(int id){return id<4||id==4&&Level(5)>0||id==5&&Level(9)>0||id==6&&Level(8)>0;}
        public int ComboBuilding(int id){return id==4?5:id==5?9:8;}
        public string Effect(int id,int level)
        {
            if(id==3||id==4||id==10)return L.T("ct.effect."+id+"."+Mathf.Clamp(level,1,2));
            int a=id==0?Mathf.Max(18,40-(level-1)*10):id==1?3+level:id==2?24+level*6:id==4?level*20:id==6?3+level:id==7?level*6:id==9?level*2:id==11?12+level*2:level;
            return L.F("ct.effect."+id,a);
        }
        public void Open(){g.opsOpen=false;resumeAfterCity=g.running&&!g.paused;if(g.running)g.paused=true;g.upgrades=true;SetMapVisible(true);}
        public void Close(){g.upgrades=false;SetMapVisible(false);if(resumeAfterCity)g.paused=false;resumeAfterCity=false;}
        public void ResetDay(){SetMapVisible(false);frightened.Clear();foreach(var b in g.birds){b.utilityCooldown=0;b.weaponCooldown=0;b.shots=0;b.flash=0;if(b.tracer!=null)b.tracer.enabled=false;if(b.muzzle!=null)b.muzzle.gameObject.SetActive(false);}}
        public bool IsScared(Transform enemy){float left;return frightened.TryGetValue(enemy,out left)&&left>0;}
        public void Scare(Transform enemy,float seconds){if(enemy!=null)frightened[enemy]=seconds;}
        public Vector3 EnemyPosition(Transform enemy,Vector3 normal)
        {
            float left;return frightened.TryGetValue(enemy,out left)&&left>0?normal+new Vector3(normal.x<0?-9:9,3,12):normal;
        }
        public void RefreshBuildings()
        {
            if(g.dynamicRoot==null)return;
            for(int i=0;i<12;i++)
            {
                int level=Level(i);if(rendered[i]==level)continue;rendered[i]=level;
                if(buildings[i]!=null){buildings[i].gameObject.SetActive(false);UnityEngine.Object.Destroy(buildings[i].gameObject);}
                if(level==0){buildings[i]=null;continue;}
                var root=PigeonWorld.Group("CITY "+i,g.dynamicRoot,Positions[i]).transform;buildings[i]=root;
                AgencyBuildings.Raise(root,i,level,Colors[i]);
                if(i==8)PigeonWorld.Bird(root,"Duck representative","4B8D83",true).transform.localPosition=new Vector3(1.8f,.1f,0);
            }
        }
        // A constructed building never hides the pigeon that its camera follows.
        readonly List<Renderer> hidden=new List<Renderer>();
        public void HideBetween(Vector3 eye,Vector3 bird)
        {
            var ray=new Ray(eye,bird-eye);float reach=Vector3.Distance(eye,bird);
            foreach(var root in buildings)
            {
                if(root==null)continue;
                foreach(var r in root.GetComponentsInChildren<Renderer>())
                {
                    var box=r.bounds;box.Expand(.4f);float hit;
                    if(!box.Contains(eye)&&!(box.IntersectRay(ray,out hit)&&hit<reach))continue;
                    r.forceRenderingOff=true;hidden.Add(r);
                }
            }
        }
        public void ShowHidden(){foreach(var r in hidden)if(r!=null)r.forceRenderingOff=false;hidden.Clear();}
        public void Mount(BirdState b)
        {
            if(b.body==null)return;
            b.flash=0;if(b.tracer!=null)b.tracer.enabled=false;
            if(b.utility<0||b.utility>4)b.utility=0;if(b.weapon!=0&&b.weapon!=5&&b.weapon!=6)b.weapon=0;
            if(b.equipment!=null){b.equipment.gameObject.SetActive(false);UnityEngine.Object.Destroy(b.equipment.gameObject);}
            b.utility=GearUnlocked(b.utility)?b.utility:0;b.weapon=GearUnlocked(b.weapon)?b.weapon:0;
            var root=PigeonWorld.Group("Automatic loadout",b.body,Vector3.zero).transform;b.equipment=root;
            if(b.utility>0)
            {
                string color=b.utility==1?"8CB3C0":b.utility==4?"C9867E":"B7AC75";
                PigeonWorld.Part("Utility pack",root,new Vector3(-.3f,.48f,0),new Vector3(.2f,.38f,.4f),color);
                if(b.utility==4){PigeonWorld.Part("Medical cross",root,new Vector3(-.41f,.48f,0),new Vector3(.025f,.28f,.07f),"EFE9D8");PigeonWorld.Part("Medical cross",root,new Vector3(-.42f,.48f,0),new Vector3(.025f,.07f,.27f),"EFE9D8");}
            }
            if(b.weapon>=5)
            {
                var gun=PigeonWorld.Group(b.weapon==5?"PISTOL":"CARBINE",root,new Vector3(.31f,.54f,.18f)).transform;
                PigeonWorld.Part("Receiver",gun,Vector3.zero,new Vector3(.15f,.14f,b.weapon==5?.35f:.5f),"344746");
                PigeonWorld.Part("Barrel",gun,new Vector3(0,.04f,b.weapon==5?.24f:.4f),new Vector3(.065f,.065f,b.weapon==5?.23f:.4f),"B2B7AE");
                PigeonWorld.Part("Grip",gun,new Vector3(0,-.13f,-.04f),new Vector3(.1f,.23f,.11f),"8D704F");
                b.muzzle=PigeonWorld.Part("Muzzle flash",gun,new Vector3(0,.04f,b.weapon==5?.4f:.68f),new Vector3(.17f,.17f,.22f),"F1C465",PrimitiveType.Sphere).transform;
                b.muzzle.gameObject.SetActive(false);
            }
            else b.muzzle=null;
            if(b.tracer==null)
            {
                var obj=new GameObject("Automatic shot "+b.name);obj.transform.SetParent(b.body,false);
                b.tracer=obj.AddComponent<LineRenderer>();b.tracer.sharedMaterial=PigeonWorld.Mat("F1C465");b.tracer.positionCount=2;b.tracer.generateLightingData=true;b.tracer.startWidth=.045f;b.tracer.endWidth=.02f;b.tracer.useWorldSpace=true;b.tracer.enabled=false;
            }
        }
        public void Tick(float dt)
        {
            if(!g.running||g.InputBlocked)return;
            foreach(var enemy in frightened.Keys.ToArray())frightened[enemy]=Mathf.Max(0,frightened[enemy]-dt);
            foreach(var b in g.birds)
            {
                b.utilityCooldown=Mathf.Max(0,b.utilityCooldown-dt);b.weaponCooldown=Mathf.Max(0,b.weaponCooldown-dt);b.flash=Mathf.Max(0,b.flash-dt);
                if(b.tracer!=null)b.tracer.enabled=b.flash>0;if(b.muzzle!=null)b.muzzle.gameObject.SetActive(b.flash>0);
                if(b.caught>0||b.recall>0||b.action==3)continue;
                if(b.utility==1&&b.utilityCooldown<=0&&b.exposure>=.65f){b.exposure=Mathf.Max(0,b.exposure-.22f);b.utilityCooldown=18;g.AddLog("ct.log.gear",b.name,1);}
                if((b.utility==2||b.utility==4)&&b.utilityCooldown<=0)
                {
                    var target=g.birds.Where(a=>a.caught<=0&&a.energy<(b.utility==2?.6f:.45f)&&Vector3.Distance(a.body.position,b.body.position)<14).OrderBy(a=>a.energy).FirstOrDefault();
                    if(target!=null&&(b.utility==4||g.stock>0))
                    {
                        if(b.utility==2){g.stock--;g.foodSpentToday++;}target.energy=Mathf.Min(1,target.energy+(b.utility==4?.22f:.12f));
                        b.utilityCooldown=b.utility==4?25:18;g.AddLog("ct.log.gear",b.name,b.utility);PigeonSound.Eat();
                    }
                }
                if(b.weapon<5||b.weaponCooldown>0||b.energy<.25f||b.exposure>.72f||g.threat<.45f)continue;
                var targetEnemy=g.extension.Targets.Concat(g.comic.Targets).Concat(g.gulls).Concat(g.rivals).Where(t=>t!=null&&t.gameObject.activeInHierarchy&&(!frightened.ContainsKey(t)||frightened[t]<=0)&&Vector3.Distance(t.position,b.body.position)<(b.weapon==5?16:20)).OrderBy(t=>Vector3.Distance(t.position,b.body.position)).FirstOrDefault();
                if(targetEnemy==null)continue;
                if(g.comic.Targetable(targetEnemy))g.comic.WeaponHit(targetEnemy);
                if(g.extension.Targetable(targetEnemy))g.extension.WeaponHit(targetEnemy);
                bool rifle=b.weapon==6;frightened[targetEnemy]=rifle?7:4;
                if(rifle)foreach(var enemy in g.gulls.Concat(g.rivals))if(enemy.gameObject.activeInHierarchy&&Vector3.Distance(enemy.position,targetEnemy.position)<6)frightened[enemy]=7;
                b.weaponCooldown=rifle?14:8;b.energy=Mathf.Max(.08f,b.energy-(rifle?.06f:.03f));b.exposure=Mathf.Clamp01(b.exposure+(rifle?.14f:.08f));
                if(b.muzzle!=null){b.muzzle.parent.LookAt(targetEnemy.position+Vector3.up*.4f);b.muzzle.gameObject.SetActive(true);}
                b.shots++;g.threat=Mathf.Max(.02f,g.threat-(rifle?.1f:.06f));b.flash=.18f;
                if(b.tracer!=null){b.tracer.SetPosition(0,b.muzzle!=null?b.muzzle.position:b.body.position+Vector3.up*.6f);b.tracer.SetPosition(1,targetEnemy.position+Vector3.up*.4f);b.tracer.enabled=true;}
                g.AddLog("ct.log.shot",b.name,b.weapon);PigeonSound.Shot();
            }
        }
    }
}

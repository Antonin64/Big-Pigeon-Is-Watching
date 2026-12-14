using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
namespace BigPigeon
{
    public enum BirdActivity { Waiting,WatchMove,Watching,FoodMove,Collecting,Exploring,Returning,Resting,Captured,Defected,Distracted,Guarding,Pursuing,Brawling,FeedingDucks,Building,Helping }
    [Serializable] public class BirdState
    {
        public string name; public float spy=.65f,steal=.25f,curiosity=.4f,risk=.3f,energy=1;
        public float construction,combat,support;public int buildSite,buildPlan;
        public float exposure,inspectionSeconds;
        public int utility,weapon;
        [NonSerialized] public float utilityCooldown,weaponCooldown,flash;
        [NonSerialized] public int shots;
        [NonSerialized] public Transform equipment,muzzle;
        [NonSerialized] public LineRenderer tracer;
        public int sector,fries,scans,captures; public float distance,away,decision,work,recall,caught,obsession;
        [NonSerialized] public Transform body; [NonSerialized] public Camera camera; [NonSerialized] public RenderTexture feed;
        [NonSerialized] public Vector3 destination,focus; [NonSerialized] public int action=-1;
        [NonSerialized] public BirdActivity activity;
        [NonSerialized] public string resultKey; [NonSerialized] public int resultAmount; [NonSerialized] public float resultTime;
        [NonSerialized] public Renderer[] renderers; [NonSerialized] public Transform head,neck;
        public string status="action.wait";
        public float ActionProgress { get { return activity==BirdActivity.Collecting?Mathf.Clamp01(work/PigeonRisk.CollectSeconds(risk)):activity==BirdActivity.Watching?Mathf.Clamp01(work/PigeonRisk.ScanSeconds(risk)):activity==BirdActivity.Captured?1-Mathf.Clamp01(caught/12):0; } }
    }
    [Serializable] public class CampaignSave { public int day=1,funds=240,stock=12,lens,bunker;public BirdState[] birds;public SeagullStory story;public CityProgress city; }
    public class DayMission
    {
        public int day,kind,required;
        public string title {get{return L.T("c.d"+day+".title");}}
        public string body {get{return L.T("c.d"+day+".story");}}
        public string goal {get{return PigeonGame.Instance!=null&&PigeonGame.Instance.campaign!=null?PigeonGame.Instance.campaign.Objective:L.T("c.open");}}
        public string eventName {get{return L.T("c.act."+(day<=6?1:day<=12?2:day<=17?3:day<=20?4:5));}}
        public DayMission(int d,int k,int n){day=d;kind=k;required=SeagullCampaign.Day(d).Length;}
    }
    public partial class PigeonGame : MonoBehaviour
    {
        public static PigeonGame Instance;
        public GameObject birdPrefab;
        public List<BirdState> birds=new List<BirdState>();
        public List<AgencyLog> log=new List<AgencyLog>();
        public int day=1,funds=240,stock=12,lens,bunker,selected,progress,todayFries,penalties,successfulDays;
        public float elapsed,duration=150,speed=1,threat;
        public bool running,paused,briefing,report,finished,help,upgrades,targetConfirmed;
        public bool mainMenu=true,optionsOpen,campaignActive,endedAtDeadline;
        public string reportText="",lastNotice="";
        public Transform[] humans=new Transform[5];
        public List<Transform> rivals=new List<Transform>(),gulls=new List<Transform>();
        public ComicScenarios comic;public PigeonTechnology tech;public ExpansionCampaign extension;
        public CityProgress cityProgress=new CityProgress();public CitySystem city;
        public PigeonPolicy policy;public PigeonSynergies synergies;public Transform dynamicRoot;
        public int ReportReward,ReportCost;
        float dangerTick;Transform mayor;Font worldFont;Material signText;bool ownsWorldFont;
        public const int LastDay=30;
        public const string SaveKey="BigPigeon.Campaign.v1";
#if UNITY_EDITOR
        public static bool ValidationMode;
#endif
        public static string ActiveSaveKey
        {
            get {
#if UNITY_EDITOR
                if(ValidationMode)return "BigPigeon.EditorTests.Campaign.v0.6";
#endif
                return SaveKey;
            }
        }
        readonly Vector3[] zones={new Vector3(-7,0,-2),new Vector3(9,0,0),new Vector3(-4,0,7)};
        public static readonly DayMission[] Missions={
            new DayMission(1,0,1),new DayMission(2,1,24),new DayMission(3,2,3),new DayMission(4,0,1),new DayMission(5,3,2),
            new DayMission(6,1,28),new DayMission(7,4,8),new DayMission(8,0,1),new DayMission(9,1,32),new DayMission(10,5,3),
            new DayMission(11,0,1),new DayMission(12,1,36),new DayMission(13,2,4),new DayMission(14,6,1),new DayMission(15,0,1),
            new DayMission(16,5,4),new DayMission(17,1,40),new DayMission(18,3,2),new DayMission(19,2,4),new DayMission(20,7,1),
            new DayMission(21,8,3),new DayMission(22,8,3),new DayMission(23,8,3),new DayMission(24,8,3),new DayMission(25,8,3),
            new DayMission(26,8,3),new DayMission(27,8,3),new DayMission(28,8,3),new DayMission(29,8,3),new DayMission(30,8,3)
        };
        public DayMission Mission {get{return Missions[Mathf.Clamp(day-1,0,Missions.Length-1)];}}
        public bool Success {get{return campaign!=null&&campaign.Complete;}}
        public bool Defeat {get{return finished&&(funds< -100||!Success);}}
        public bool HasSave {get{return ReadSave()!=null;}}
        public bool InputBlocked {get{return mainMenu||optionsOpen||help||upgrades||briefing||report||paused;}}
        public string TimeLabel {get{int m=9*60+Mathf.FloorToInt(Mathf.Clamp01(elapsed/duration)*8*60);return (m/60).ToString("00")+":"+(m%60).ToString("00");}}
        public string Hint {get{return campaign==null?L.T("c.open"):campaign.ShortHint;}}
        public string OutcomeReason
        {
            get
            {
                if(finished&&funds< -100)return L.F("reason.bankrupt",funds);
                if(comic!=null&&!string.IsNullOrEmpty(comic.Failure))return L.T(comic.Failure);
                if(finished)return L.T(Success?"reason.victory":"reason.final");
                return L.F(Success?"reason.success":endedAtDeadline?"reason.deadline":"reason.early",Mathf.Min(progress,Mission.required),Mission.required);
            }
        }
        void Awake(){Instance=this;}
        void Start()
        {
            PigeonOptions.Load();RefreshWorldLanguage();policy=new PigeonPolicy();
            if(!policy.Ready){Debug.LogError("PPO policy missing");enabled=false;return;}
            dynamicRoot=new GameObject("BP | LIVE SIMULATION").transform;
            for(int i=0;i<5;i++)humans[i]=PigeonWorld.Human(dynamicRoot,i).transform;
            for(int i=0;i<3;i++){var r=PigeonWorld.Bird(dynamicRoot,"Rival "+i,"AC6759");rivals.Add(r.transform);r.SetActive(false);}
            for(int i=0;i<5;i++){var r=PigeonWorld.Bird(dynamicRoot,"Anti surveillance gull "+i,"E2E1D0",false,true);gulls.Add(r.transform);r.SetActive(false);}
            SetDefaultBirds();foreach(var b in birds)Spawn(b);
            city=new CitySystem(this);synergies=new PigeonSynergies(this);comic=new ComicScenarios(this);tech=new PigeonTechnology(this);extension=new ExpansionCampaign(this);campaign=new CampaignDirector(this);ResetDay();mainMenu=true;briefing=false;campaignActive=false;
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;RenderPipelineManager.endCameraRendering+=AfterCamera;
            AddLog("log.ready");
        }
        public CampaignSave ReadSave()
        {
            if(!PlayerPrefs.HasKey(ActiveSaveKey))return null;
            try
            {
                var s=JsonUtility.FromJson<CampaignSave>(PlayerPrefs.GetString(ActiveSaveKey));
                if(s==null||s.day<1||s.day>LastDay||s.birds==null||s.birds.Length<1||s.birds.Length>5)return null;
                foreach(var b in s.birds)if(b==null||string.IsNullOrEmpty(b.name))return null;
                return s;
            }
            catch{return null;}
        }
        void SetDefaultBirds()
        {
            birds=new List<BirdState>{
                new BirdState{name="Breadcrumb",spy=.8f,steal=.15f,sector=0},
                new BirdState{name="Kevin",spy=.2f,steal=.85f,risk=.6f,sector=1},
                new BirdState{name="Agent 004",spy=.45f,steal=.3f,curiosity=.8f,sector=2}};
        }
        void ClearBirds()
        {
            foreach(var b in birds)
            {
                if(b.feed!=null){b.feed.Release();Destroy(b.feed);}
                if(b.camera!=null)Destroy(b.camera.gameObject);
                if(b.body!=null)Destroy(b.body.gameObject);
            }
            birds.Clear();
        }
        public void NewCampaign()
        {
            ClearBirds();SetDefaultBirds();foreach(var b in birds)Spawn(b);
            cityProgress=new CityProgress();city.Ensure(false);story=new SeagullStory();day=1;funds=240;stock=12;lens=0;bunker=0;successfulDays=0;selected=0;
            mainMenu=false;campaignActive=true;running=false;finished=false;report=false;paused=false;optionsOpen=false;upgrades=false;briefing=true;
            log.Clear();ResetDay();help=false;guidedStart=PigeonOptions.Current.tutorial;
        }
        public void ContinueCampaign()
        {
            var s=ReadSave();if(s==null)return;
            ClearBirds();birds=new List<BirdState>(s.birds);day=s.day;funds=s.funds;stock=s.stock;lens=s.lens;bunker=s.bunker;story=s.story??new SeagullStory();cityProgress=s.city??new CityProgress();city.Ensure(s.city==null);
            foreach(var b in birds){tech.Normalize(b);b.sector=Mathf.Clamp(b.sector,0,2);b.spy=Mathf.Clamp01(b.spy);b.steal=Mathf.Clamp01(b.steal);b.curiosity=Mathf.Clamp01(b.curiosity);b.risk=Mathf.Clamp01(b.risk);Spawn(b);}
            selected=0;mainMenu=false;campaignActive=true;running=false;finished=false;report=false;paused=false;optionsOpen=false;help=false;upgrades=false;briefing=true;
            log.Clear();ResetDay();
        }
        public void ReturnToMenu(){lesson=Lesson.Off;opsOpen=false;mainMenu=true;campaignActive=false;running=false;paused=false;briefing=false;report=false;optionsOpen=false;help=false;upgrades=false;}
        public void OpenOptions(){optionsOpen=true;if(running)paused=true;}
        public void CloseOptions(){PigeonOptions.Save();ApplyOptions();optionsOpen=false;}
        public void ToggleView(){PigeonOptions.Current.cameraMode=1-PigeonOptions.Current.cameraMode;PigeonOptions.Save();ApplyOptions();}
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        void Spawn(BirdState b)
        {
            var obj=birdPrefab!=null?Instantiate(birdPrefab,dynamicRoot):PigeonWorld.Bird(dynamicRoot,b.name);
            obj.name=b.name;b.body=obj.transform;b.body.position=zones[Mathf.Clamp(b.sector,0,2)]+new Vector3(.6f*birds.IndexOf(b),.12f,-2);
            PigeonWorld.FitLenses(b.body);
            b.renderers=obj.GetComponentsInChildren<Renderer>();b.head=obj.transform.Find("Head");b.neck=obj.transform.Find("Neck");
            b.camera=new GameObject("POV | "+b.name).AddComponent<Camera>();b.camera.transform.SetParent(dynamicRoot);
            b.camera.nearClipPlane=.04f;b.camera.farClipPlane=150;b.camera.clearFlags=CameraClearFlags.Skybox;b.camera.depth=-10-birds.IndexOf(b);
            SetFeedResolution(b);b.destination=b.body.position;b.focus=b.body.position+Vector3.forward*8;b.decision=0;if(city!=null)city.Mount(b);FollowCamera(b,true);
        }
        void SetFeedResolution(BirdState b)
        {
            int width=PigeonOptions.Current.feedWidth;
            if(b.feed!=null&&b.feed.width==width)return;
            if(b.feed!=null){b.feed.Release();Destroy(b.feed);}
            b.feed=new RenderTexture(width,width*9/16,24){name="Live_"+b.name,antiAliasing=4};b.feed.Create();b.camera.targetTexture=b.feed;
        }
        public void RefreshWorldLanguage()
        {
            var root=GameObject.Find("BP | PARC DES MIETTES");if(root==null)return;
            if(ownsWorldFont&&worldFont!=null)Destroy(worldFont);
            ownsWorldFont=PigeonOptions.Current.language!=2;
            worldFont=BunkerTerminal.TextFont(Font.GetOSInstalledFontNames(),48,!ownsWorldFont);
            if(worldFont==null)return;
            string text=L.T("world.fries");if(signText==null){var shader=Resources.Load<Shader>("City/SignText");if(shader!=null)signText=new Material(shader);}if(signText!=null)signText.mainTexture=worldFont.material.mainTexture;worldFont.RequestCharactersInTexture(text,48,FontStyle.Normal);
            foreach(var mesh in root.GetComponentsInChildren<TextMesh>(true)){mesh.font=worldFont;mesh.fontSize=48;mesh.text=text;mesh.GetComponent<Renderer>().sharedMaterial=signText!=null?signText:worldFont.material;}
        }
        public void ApplyOptions(){RefreshWorldLanguage();foreach(var b in birds)if(b.camera!=null){SetFeedResolution(b);FollowCamera(b,true);}}
        void ResetDay()
        {
            guidedStart=false;lesson=Lesson.Off;
            opsOpen=false;foodSpentToday=0;ReportSales=0;
            duration=PigeonOptions.Current.daySeconds;speed=PigeonOptions.Current.defaultSpeed;
            dangerTick=0;elapsed=0;progress=0;todayFries=0;penalties=0;threat=.12f;targetConfirmed=false;endedAtDeadline=false;
            if(mayor!=null){mayor.gameObject.SetActive(false);mayor.name="Retired mayor";Destroy(mayor.gameObject);mayor=null;}
            foreach(var b in birds){b.energy=1;b.exposure=0;b.inspectionSeconds=0;b.work=0;b.fries=0;b.scans=0;b.captures=0;b.distance=0;b.away=0;b.recall=0;b.caught=0;b.decision=0;b.obsession=0;b.action=-1;b.resultTime=0;SetActivity(b,BirdActivity.Waiting);}
            foreach(var r in rivals)r.gameObject.SetActive(day<=20&&(day==7||day==13||day==19));
            foreach(var r in gulls)r.gameObject.SetActive(day>=6&&day<=20);
            
            if(day==14)
            {
                var b=birds[0];foreach(var a in birds)if(a.spy+a.steal>b.spy+b.steal)b=a;
                b.caught=999;SetActivity(b,BirdActivity.Defected);AddLog("log.defect",b.name);
            }
            if(day==20)
            {
                var m=PigeonWorld.Bird(dynamicRoot,"MAYOR_KEVIN","A4B9BC");mayor=m.transform;mayor.position=new Vector3(-5,.8f,-1);
                PigeonWorld.Part("Mayor podium",mayor,new Vector3(0,-.4f,0),new Vector3(1.6f,.8f,1.3f),"A27D53");
                var sash=PigeonWorld.Part("Golden sash",mayor,new Vector3(0,.55f,.28f),new Vector3(.55f,.13f,.09f),"F2C764");sash.transform.localEulerAngles=new Vector3(0,0,-28);
            }
            city.ResetDay();comic.Reset();tech.Reset();extension.Reset();campaign.Reset();PositionHumans(0);
            foreach(var b in birds){b.body.position=zones[b.sector]+new Vector3(0,.12f,-3);b.destination=b.body.position;b.focus=TargetPosition();FollowCamera(b,true);}
            if(campaignActive)Save();
        }
        public void Launch(){BeginLesson();opsOpen=false;mainMenu=false;campaignActive=true;PigeonSound.Coo();briefing=false;running=true;paused=false;upgrades=false;AddLog("log.launch",day);}
        public void AddLog(string key,params object[] args)
        {
            var values=new string[args.Length];for(int i=0;i<args.Length;i++)values[i]=Convert.ToString(args[i],System.Globalization.CultureInfo.InvariantCulture);
            log.Insert(0,new AgencyLog{time=TimeLabel,key=key,args=values});if(log.Count>40)log.RemoveAt(log.Count-1);lastNotice=key;
        }
        public void Select(int i){selected=Mathf.Clamp(i,0,birds.Count-1);}
        public void Sector(int s){var b=birds[selected];b.sector=Mathf.Clamp(s,0,2);if(b.buildSite>0&&tech.sites.Count>=b.buildSite&&tech.sites[b.buildSite-1].zone!=b.sector)b.buildSite=0;b.decision=0;AddLog("log.sector",b.name,b.sector);}
        public void Preset(int p)
        {
            var b=birds[selected];
            if(p==0){b.spy=.95f;b.steal=.05f;b.curiosity=.15f;b.risk=.25f;}
            if(p==1){b.spy=.1f;b.steal=.95f;b.curiosity=.1f;b.risk=.5f;}
            if(p==2){b.spy=.45f;b.steal=.25f;b.curiosity=.9f;b.risk=.35f;}
            if(p<3){b.construction=0;b.combat=0;b.support=0;}
            if(p>=3&&p<=5)
            {
                if(!tech.Known(p==3?0:p==4?1:3))return;
                if(p==3)tech.PrepareBuilder(b);
                b.spy=.2f;b.steal=.1f;b.curiosity=.15f;b.construction=p==3?.95f:0;b.combat=p==4?.95f:0;b.support=p==5?.95f:0;b.risk=p==4?.55f:.25f;
            }
            b.decision=0;
        }
        public void Recall()
        {
            var b=birds[selected];if(!running||InputBlocked||b.caught>0||b.recall>0)return;
            float oldThreat=threat;b.recall=Mathf.Max(9,Vector3.Distance(b.body.position,new Vector3(0,.12f,-10))/city.Speed(b)+4);b.decision=0;b.work=0;b.destination=new Vector3(0,.12f,-10);b.focus=b.destination+Vector3.up;SetActivity(b,BirdActivity.Returning);
            campaign.OnRecall(selected,oldThreat);AddLog("log.recall",b.name);
        }
        void Rescue(){foreach(var b in birds)if(b.caught>900){b.caught=0;b.energy=1;b.exposure=0;b.decision=0;SetActivity(b,BirdActivity.Waiting);}campaign.OnRescue();PigeonSound.Coo();AddLog("log.rescue");}
        public void OpenCity(){city.Open();}
        public void CloseCity(){city.Close();}
        public void BuyBird(){city.Upgrade(1);}
        public void BuyLens(){city.Upgrade(2);}
        public void BuyBunker(){city.Upgrade(0);}
        public void AddCityRecruit()
        {
            if(birds.Count>=5)return;var b=new BirdState{name=birds.Count==3?"Miette 005":"Colonel Biscotte",sector=1};
            birds.Add(b);Spawn(b);
        }
        public void PersistCity(int paid)
        {
            if(!campaignActive||finished)return;
            if(!running){Save();return;}
            var checkpoint=ReadSave();if(checkpoint==null||checkpoint.day!=day)return;
            checkpoint.story=checkpoint.story??new SeagullStory();checkpoint.story.technologies=story.technologies;
            checkpoint.city=JsonUtility.FromJson<CityProgress>(JsonUtility.ToJson(cityProgress));
            checkpoint.funds-=paid;checkpoint.lens=lens;checkpoint.bunker=bunker;
            var list=new List<BirdState>(checkpoint.birds);
            foreach(var actor in birds)
            {
                var saved=list.Find(b=>b.name==actor.name);
                if(saved==null){saved=new BirdState{name=actor.name,spy=actor.spy,steal=actor.steal,curiosity=actor.curiosity,risk=actor.risk,sector=actor.sector};list.Add(saved);}
                saved.utility=actor.utility;saved.weapon=actor.weapon;saved.construction=actor.construction;saved.combat=actor.combat;saved.support=actor.support;saved.buildPlan=actor.buildPlan;saved.buildSite=actor.buildSite;
            }
            checkpoint.birds=list.ToArray();PlayerPrefs.SetString(ActiveSaveKey,JsonUtility.ToJson(checkpoint));PlayerPrefs.Save();
        }
        public void ConfirmHuman(int id)
        {
            if(!running||InputBlocked||id<0||id>=humans.Length||birds[selected].caught>0)return;
            if(campaign.Confirm(id,selected)){if(Guiding&&Success)lesson=Lesson.Finish;PigeonSound.Coo();Result(birds[selected],"action.proof");AddLog("log.confirm");}
        }
        public void ConfirmMayor(){if(running&&!InputBlocked&&birds[selected].caught<=0&&campaign.Confirm(5,selected)){Result(birds[selected],"action.proof");AddLog("log.mayor");}}
        public void EndDay(){EndDay(false);}
        public void EndDay(bool deadline)
        {
            if(!running)return;lesson=Lesson.Off;endedAtDeadline=deadline;running=false;paused=false;report=true;briefing=false;
            ReportReward=Success?100+day*4:15;ReportCost=Mathf.Max(18,40-bunker*10)+birds.Count*6;
            if(Success)successfulDays++;
            int sold=Mathf.Min(Mathf.Max(0,todayFries-foodSpentToday),Mathf.Max(0,stock-birds.Count*2));
            ReportSales=sold*city.SalePrice;funds+=ReportReward+ReportSales-ReportCost;stock=Mathf.Max(0,stock-sold-birds.Count*2);
            campaign.Settle(Success);opsOpen=false;
            finished=day>=LastDay||funds< -100;
            reportText=OutcomeReason;
            if(finished){PlayerPrefs.DeleteKey(ActiveSaveKey);PlayerPrefs.Save();}else Save(day+1);
            AddLog("log.end",ReportSales);
        }
        public void NextDay(){if(finished)return;day++;report=false;briefing=true;upgrades=false;ResetDay();}
        public void Restart(){NewCampaign();}
        void Save(int next=0)
        {
            if(!campaignActive||finished)return;
            PlayerPrefs.SetString(ActiveSaveKey,JsonUtility.ToJson(new CampaignSave{day=next>0?next:(report?Mathf.Min(LastDay,day+1):day),funds=funds,stock=stock,lens=lens,bunker=bunker,birds=birds.ToArray(),story=story,city=cityProgress}));PlayerPrefs.Save();
        }
        void Update()
        {
            var k=Keyboard.current;
            if(k!=null)
            {
                if(k.escapeKey.wasPressedThisFrame)
                {
                    if(opsOpen)opsOpen=false;else if(optionsOpen)CloseOptions();else if(help)help=false;else if(upgrades)CloseCity();else if(running)paused=!paused;
                }
                if(!InputBlocked&&!Guiding)
                {
                    if(k.digit1Key.wasPressedThisFrame)Select(0);if(k.digit2Key.wasPressedThisFrame)Select(1);if(k.digit3Key.wasPressedThisFrame)Select(2);
                    if(k.digit4Key.wasPressedThisFrame)Select(3);if(k.digit5Key.wasPressedThisFrame)Select(4);
                    if(k.rKey.wasPressedThisFrame)Recall();if(k.vKey.wasPressedThisFrame)ToggleView();if(k.oKey.wasPressedThisFrame)opsOpen=!opsOpen;
                }
                if(k.spaceKey.wasPressedThisFrame&&running&&!mainMenu&&!help&&!optionsOpen&&!briefing&&!upgrades)paused=!paused;
            }
            if(city!=null){city.SetMapVisible(upgrades||mainMenu);if(mainMenu&&!upgrades)city.ShowOverview();}
            Step(Time.deltaTime*speed);
            foreach(var b in birds)if(b.camera!=null&&b.body!=null)FollowCamera(b,false);
        }
        public void Step(float dt)
        {
            if(!running||InputBlocked||LessonWaiting)return;
            elapsed+=dt;PositionHumans(elapsed);
            bool hostile=campaign.Hostile;threat=Mathf.Clamp01(threat+dt*(hostile?.006f+story.pressure*.0008f:.001f)+(story.approach==2?dt*.002f:0));
            synergies.Tick(dt);city.Tick(dt);
            for(int i=0;i<rivals.Count;i++){var r=rivals[i];r.position=city.EnemyPosition(r,new Vector3(Mathf.Sin(elapsed*.23f+i*2)*10,.3f,Mathf.Cos(elapsed*.2f+i*2)*5));r.rotation=Quaternion.Euler(0,elapsed*18+i*80,0);}
            for(int i=0;i<gulls.Count;i++)
            {
                var r=gulls[i];int z=i%3;var bait=synergies.Attention(z);bool repel=synergies.active[z,3];
                Vector3 anchor=repel?SectorPoint(z)+new Vector3(0,0,18):bait!=null?bait.body.position:SectorPoint(z);
                r.position=city.EnemyPosition(r,anchor+new Vector3(Mathf.Sin(elapsed*.7f+i)*(repel?3:5),4+Mathf.Sin(elapsed+i),Mathf.Cos(elapsed*.7f+i)*4));
                r.rotation=Quaternion.Euler(0,elapsed*40+i*70,0);
            }
            foreach(var b in birds)TickBird(b,dt);
            tech.Tick(dt);comic.Tick(dt);extension.Tick(dt);campaign.Tick(dt);
            CheckScan();
            dangerTick+=dt;
            if(dangerTick>12){dangerTick=0;if(threat>.82f&&hostile){funds-=8;penalties+=8;AddLog("log.damage");threat-=.12f;}}
            if(elapsed>=duration)EndDay(true);
        }
        Vector3 TargetPosition(){return campaign!=null?campaign.Focus:humans[0].position;}
        void PositionHumans(float time)
        {
            for(int i=0;i<humans.Length;i++)
            {
                Vector3 origin=i==0?new Vector3(-6,0,0):i==3?new Vector3(-4,0,8):new Vector3(4+i*2,0,-2+i);
                float a=time*.035f+i*2;humans[i].position=origin+new Vector3(Mathf.Sin(a)*2,.12f,Mathf.Cos(a)*1.5f);humans[i].rotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+90,0);
                int z=i==0?0:i==3?2:1;var bait=synergies==null?null:synergies.Attention(z);
                if(bait!=null)humans[i].rotation=Quaternion.LookRotation(bait.body.position-humans[i].position);
                if(day==11&&i==4&&birds.Count>0&&(comic==null||!comic.Enabled))
                {
                    BirdState followed=birds[0];foreach(var agent in birds)if(agent.fries>followed.fries)followed=agent;
                    if(bait!=null)followed=bait;
                    if(followed.recall<=0)humans[i].position=Vector3.Lerp(humans[i].position,followed.body.position+new Vector3(2,0,1),.6f);
                }
            }
        }
        Vector3 Food(BirdState b)
        {
            if(synergies.cacheLeft[b.sector]>0)return synergies.CachePoint(b.sector);
            Vector3 center=zones[b.sector];
            float angle=(Mathf.FloorToInt(elapsed/16)+birds.IndexOf(b))*1.7f;
            return center+new Vector3(Mathf.Sin(angle)*2.3f,0,Mathf.Cos(angle)*2.3f);
        }
        void Result(BirdState b,string key,int amount=0){b.resultKey=key;b.resultAmount=amount;b.resultTime=4;}
        public static void SetActivity(BirdState b,BirdActivity a)
        {
            b.activity=a;
            string[] keys={"action.wait","action.watchMove","action.watch","action.foodMove","action.food","action.explore","action.return","action.rest","action.caught","action.defect","action.bin","j.action.guard","j.action.chase","j.action.peck","j.action.feed","t.action.build","t.action.help"};b.status=keys[(int)a];
        }
        void TickBird(BirdState b,float dt)
        {
            b.resultTime=Mathf.Max(0,b.resultTime-dt);b.inspectionSeconds=Mathf.Max(0,b.inspectionSeconds-dt);
            if(b.caught>900){SetActivity(b,BirdActivity.Defected);return;}
            if(b.caught>0){b.caught=Mathf.Max(0,b.caught-dt);SetActivity(b,BirdActivity.Captured);if(b.caught<=0)b.decision=0;return;}
            if(b.recall>0)
            {
                b.recall=Mathf.Max(0,b.recall-dt);b.energy=Mathf.Min(1,b.energy+dt*.055f*city.RestBonus);
                SetActivity(b,Vector3.Distance(b.body.position,b.destination)>1?BirdActivity.Returning:BirdActivity.Resting);
            }
            else
            {
                b.energy=Mathf.Max(.08f,b.energy-dt*(.0012f+b.risk*.0008f));b.decision-=dt;
                if(b.decision<=0)
                {
                    b.decision=3.8f+birds.IndexOf(b)*.35f;Vector3 target=TargetPosition();
                    float food=1-Mathf.Clamp01(Vector3.Distance(b.body.position,Food(b))/25),near=1-Mathf.Clamp01(Vector3.Distance(b.body.position,target)/25);
                    float[] x={b.spy,b.steal,b.curiosity,b.risk,food,near,threat,b.energy,Mathf.Clamp01(b.fries/20f),Mission.kind==0?.8f:.2f,b.obsession};
                    int action=PigeonRisk.Retreat(b)?3:tech.Decide(b,policy.DecideIntent(x));if(action!=b.action)b.work=0;b.action=action;Vector3 sector=zones[b.sector];
                    if(b.obsession>0){b.destination=new Vector3(-11,.12f,-.5f);b.focus=b.destination+Vector3.up;}
                    else if(b.action==0){b.destination=(b.sector==campaign.RequiredSector?target:sector)+new Vector3(Mathf.Sin(elapsed+b.sector)*.8f,0,-PigeonRisk.Standoff(b.risk));b.focus=(b.sector==campaign.RequiredSector?target:sector)+Vector3.up*1.7f;}
                    else if(b.action==1){b.destination=Food(b)+new Vector3(0,0,-1.3f);b.focus=Food(b)+Vector3.up*1.2f;}
                    else if(b.action==2){b.destination=sector+new Vector3(Mathf.Sin(elapsed*.3f+birds.IndexOf(b))*PigeonRisk.ExploreRadius(b.risk),0,Mathf.Cos(elapsed*.3f)*PigeonRisk.ExploreRadius(b.risk));b.focus=b.destination+Vector3.up;}
                    else{b.destination=new Vector3(0,0,-10);b.focus=b.destination+Vector3.up;}
                    b.destination.y=.12f;
                }
                bool encounterAction=extension.Steer(b)||tech.Steer(b)||comic.Steer(b);
                float dist=Vector3.Distance(b.body.position,b.destination);
                if(encounterAction){}
                else if(b.obsession>0)SetActivity(b,BirdActivity.Distracted);
                else if(b.action==0)SetActivity(b,dist<2?BirdActivity.Watching:BirdActivity.WatchMove);
                else if(b.action==1)SetActivity(b,dist<2?BirdActivity.Collecting:BirdActivity.FoodMove);
                else if(b.action==2)SetActivity(b,BirdActivity.Exploring);
                else SetActivity(b,dist<2?BirdActivity.Resting:BirdActivity.Returning);
                if(b.action==3&&b.obsession<=0)b.energy=Mathf.Min(1,b.energy+dt*.018f*city.RestBonus);
                if(dist<2&&b.obsession<=0&&!extension.Controls(b)&&(!encounterAction||b.action!=1))
                {
                    b.work+=dt*synergies.WorkRate(b);
                    if(b.action==1&&b.work>PigeonRisk.CollectSeconds(b.risk)){b.work=0;int consumed=foodSpentToday;int n=synergies.Collect(b,2+(b.risk>.5f?1:0));int gross=n+foodSpentToday-consumed;b.fries+=gross;todayFries+=gross;stock+=n;tech.Salvage();Result(b,"action.foodResult",n);PigeonSound.Eat();AddLog("log.food",b.name,n);}
                    if(b.action==0&&b.work>PigeonRisk.ScanSeconds(b.risk)){b.work=0;b.scans++;campaign.Scan(b);Result(b,"action.scanResult",1+synergies.ScanBonus(b)+(tech.NearPlan(b,2)?1:0));if(campaign.Npc>=0&&b.sector==campaign.RequiredSector)AddLog("log.clue",b.name);threat=Mathf.Max(0,threat-.035f);}
                }
            }
            float nearest=100;Transform closest=null;
            foreach(var h in humans){float d=Vector3.Distance(h.position,b.body.position);if(d<nearest){nearest=d;closest=h;}}
            if(b.recall>0||b.action==3)b.exposure=Mathf.Max(0,b.exposure-dt*.08f);
            else b.exposure=Mathf.Clamp01(b.exposure+dt*PigeonRisk.ExposureRate(b.risk,nearest,threat,campaign.Hostile,campaign.Covered(b.sector,b))*synergies.ExposureFactor(b));
            if(b.exposure>=1)
            {
                b.exposure=0;b.caught=12;b.captures++;b.energy=Mathf.Max(.25f,b.energy-.2f);
                int lost=Mathf.Min(4,b.fries);b.fries-=lost;todayFries=Mathf.Max(0,todayFries-lost);stock=Mathf.Max(0,stock-lost);
                funds-=10;penalties+=10;SetActivity(b,BirdActivity.Captured);PigeonSound.Alert();AddLog("log.capture",b.name,lost);return;
            }
            Vector3 delta=b.destination-b.body.position;delta.y=0;
            if(delta.magnitude>.3f)
            {
                if(b.risk<.4f&&closest!=null&&nearest<3&&delta.magnitude>3&&Vector3.Dot(delta.normalized,(closest.position-b.body.position).normalized)>.3f)
                    delta=delta+Vector3.Cross(Vector3.up,delta.normalized)*3;
                float move=Mathf.Min(delta.magnitude,dt*city.Speed(b));b.body.position+=delta.normalized*move;b.distance+=move;campaign.Moved(b,move);
                b.body.rotation=Quaternion.Slerp(b.body.rotation,Quaternion.LookRotation(delta),dt*4);
                b.body.position=new Vector3(b.body.position.x,.12f+(PigeonOptions.Current.reduceMotion?0:Mathf.Abs(Mathf.Sin(elapsed*9+birds.IndexOf(b)))*.055f),b.body.position.z);
            }
            if(b.head!=null)b.head.localEulerAngles=b.activity==BirdActivity.Collecting?new Vector3(20+Mathf.Sin(elapsed*11)*20,0,0):b.activity==BirdActivity.Watching?new Vector3(0,Mathf.Sin(elapsed*2)*25,0):Vector3.zero;
            FollowCamera(b,false,dt);
        }
        public void FollowCamera(BirdState b,bool instant,float simulationDelta=-1)
        {
            var s=PigeonOptions.Current;b.camera.fieldOfView=s.fieldOfView;
            Vector3 pos,look;
            if(s.cameraMode==1)
            {
                pos=b.body.position+Vector3.up*1.03f+b.body.forward*.3f;
                look=(b.inspectionSeconds>0||b.action==0||b.action==1||b.obsession>0)?b.focus:pos+b.body.forward*8;
                if(Vector3.Distance(pos,look)<1)look=pos+b.body.forward*5;
            }
            else {pos=b.body.position+new Vector3(-.64f*s.cameraDistance,.71f*s.cameraDistance,-s.cameraDistance);look=b.inspectionSeconds>0?b.focus:b.body.position+new Vector3(0,1,2.8f);}
            bool snap=instant||s.reduceMotion;float t=Mathf.Clamp01((simulationDelta>=0?simulationDelta:Time.unscaledDeltaTime)*5);
            b.camera.transform.position=snap?pos:Vector3.Lerp(b.camera.transform.position,pos,t);
            Quaternion rot=Quaternion.LookRotation(look-b.camera.transform.position);
            b.camera.transform.rotation=snap?rot:Quaternion.Slerp(b.camera.transform.rotation,rot,t);
        }
        void BeforeCamera(ScriptableRenderContext context,Camera cam)
        {
            foreach(var b in birds)
            {
                if(b.renderers!=null)foreach(var r in b.renderers)if(r!=null)r.forceRenderingOff=PigeonOptions.Current.cameraMode==1&&cam==b.camera;
                if(cam==b.camera&&PigeonOptions.Current.cameraMode!=1&&city!=null)city.HideBetween(cam.transform.position,b.body.position+Vector3.up*.6f);
            }
        }
        void AfterCamera(ScriptableRenderContext context,Camera cam){if(city!=null)city.ShowHidden();foreach(var b in birds)if(b.renderers!=null)foreach(var r in b.renderers)if(r!=null)r.forceRenderingOff=false;}
        void OnDestroy()
        {
            if(city!=null)city.Dispose();
            if(ownsWorldFont&&worldFont!=null)Destroy(worldFont);
            if(signText!=null)Destroy(signText);
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;RenderPipelineManager.endCameraRendering-=AfterCamera;
            foreach(var b in birds)if(b.feed!=null){b.feed.Release();Destroy(b.feed);}if(Instance==this)Instance=null;
        }
    }
}

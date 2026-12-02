using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public enum ComicMode { None, Baguette, Impostor, Briefcase, FryKing, Wedding }
    public sealed class ComicDuck
    {
        public Transform body,stars;public int health=2;public float stun,attackAt,spawnAt;public bool defeated,active;
    }
    // These encounters use the existing behavioral priorities. No manual shooting or new consumables.
    public sealed class ComicScenarios
    {
        readonly PigeonGame g;
        Transform root,vip;Vector3[] route;int waypoint,realSuspect,lastZone;
        readonly List<Transform> crowd=new List<Transform>();
        readonly float[] clues=new float[7];readonly float[] peckAt=new float[5],feedAt=new float[5];
        float marked,clock,pathLength,traveled;
        public readonly List<ComicDuck> ducks=new List<ComicDuck>();
        public ComicMode Mode {get;private set;}
        public int SelectedSuspect {get;private set;}
        public int Repelled {get;private set;}
        public int Bribes {get;private set;}
        public float Health {get;private set;}
        public bool Escorted {get;private set;}
        public bool Exposed {get;private set;}
        public bool Caught {get;private set;}
        public string Failure {get;private set;}
        public bool Enabled {get{return Mode!=ComicMode.None;}}
        public bool EscortMode {get{return Mode==ComicMode.Baguette||Mode==ComicMode.Wedding;}}
        public bool Resolved {get{return EscortMode?Escorted&&Repelled>=(Mode==ComicMode.Wedding?6:3):Caught;}}
        public float Clock {get{return clock;}}
        public float Marked {get{return marked;}}
        public float RouteProgress {get{return Mathf.Clamp01(traveled/Mathf.Max(1,pathLength));}}
        float TimeLimit {get{return Mode==ComicMode.Impostor?100:Mode==ComicMode.FryKing?110:90;}}
        public Transform Carrier {get{return EscortMode?vip:null;}}
        public float EscapeLeft
        {
            get
            {
                float deadline=Mathf.Max(0,TimeLimit-clock);
                if(EscortMode||Mode==ComicMode.Impostor&&!Exposed||ducks.Count==0||route==null)return deadline;
                if(waypoint>=route.Length||Caught)return 0;
                float remaining=Vector3.Distance(ducks[0].body.position,route[waypoint]);
                for(int i=waypoint+1;i<route.Length;i++)remaining+=Vector3.Distance(route[i-1],route[i]);
                float wait=Mode==ComicMode.FryKing&&Bribes<3?Mathf.Max(0,40-clock):Mode==ComicMode.Briefcase?Mathf.Max(0,6-clock):0;
                return Mathf.Min(deadline,wait+ducks[0].stun+remaining/(Mode==ComicMode.FryKing?.82f:1.05f));
            }
        }
        public IList<Transform> Crowd {get{return crowd.AsReadOnly();}}
        public Vector3 Focus {get{return EscortMode&&vip!=null?vip.position:Mode==ComicMode.Impostor&&!Exposed&&SelectedSuspect>=0?crowd[SelectedSuspect].position:Mode==ComicMode.Impostor&&!Exposed?g.SectorPoint(0):ducks.Count>0?ducks[0].body.position:g.SectorPoint(1);}}
        public int Sector {get{return Zone(Focus);}}
        public ComicScenarios(PigeonGame game){g=game;}
        public static int Zone(Vector3 p)
        {
            float a=Vector3.Distance(p,new Vector3(-7,0,-2)),b=Vector3.Distance(p,new Vector3(9,0,0)),c=Vector3.Distance(p,new Vector3(-4,0,7));
            return a<b&&a<c?0:b<c?1:2;
        }
        public bool Handles(TaskKind k){return k==TaskKind.Escort||k==TaskKind.RepelDucks||k==TaskKind.Unmask||k==TaskKind.CatchDuck||k==TaskKind.BribeDuck;}
        public float Metric(TaskKind k){return k==TaskKind.Escort?(Escorted?1:0):k==TaskKind.RepelDucks?Repelled:k==TaskKind.Unmask?(Exposed?1:0):k==TaskKind.CatchDuck?(Caught?1:0):k==TaskKind.BribeDuck?Bribes:0;}
        public void Reset()
        {
            if(root!=null){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}
            ducks.Clear();crowd.Clear();Array.Clear(clues,0,clues.Length);Array.Clear(peckAt,0,5);Array.Clear(feedAt,0,5);
            Mode=g.day==7?ComicMode.Baguette:g.day==9?ComicMode.Impostor:g.day==11?ComicMode.Briefcase:g.day==13?ComicMode.FryKing:g.day==18?ComicMode.Wedding:ComicMode.None;
            SelectedSuspect=-1;Repelled=0;Bribes=0;Health=100;Escorted=false;Exposed=false;Caught=false;Failure="";marked=0;clock=0;waypoint=0;traveled=0;pathLength=0;lastZone=-1;
            if(!Enabled)return;
            root=PigeonWorld.Group("COMIC ENCOUNTER / "+Mode,g.dynamicRoot,Vector3.zero).transform;
            if(EscortMode)
            {
                vip=PigeonWorld.Human(root,2).transform;vip.name="VIP / "+Mode;vip.position=new Vector3(-11,.12f,-3);
                route=Mode==ComicMode.Baguette?new[]{new Vector3(-4,.12f,-3),new Vector3(6,.12f,-3),new Vector3(9,.12f,2)}:new[]{new Vector3(-3,.12f,-3),new Vector3(7,.12f,-3),new Vector3(7,.12f,5),new Vector3(1,.12f,6)};
                if(Mode==ComicMode.Baguette)
                    PigeonWorld.Part("The last baguette",vip,new Vector3(.52f,1.02f,.25f),new Vector3(.18f,.18f,1.7f),"E3BD73").transform.localEulerAngles=new Vector3(0,0,32);
                else
                {
                    PigeonWorld.Part("Wedding cake tray",vip,new Vector3(0,1,.62f),new Vector3(1.4f,.1f,1),"849AA5");
                    for(int tier=0;tier<3;tier++)PigeonWorld.Part("Cake tier",vip,new Vector3(0,1.2f+tier*.23f,.62f),new Vector3(1.05f-tier*.25f,.23f,.8f-tier*.18f),tier%2==0?"F5EAD8":"D89DA1",PrimitiveType.Cylinder);
                    PigeonWorld.Bird(vip,"Tiny wedding pigeon","E7E6D2").transform.localPosition=new Vector3(0,1.7f,.62f);
                    vip.Find("Tiny wedding pigeon").localScale=Vector3.one*.25f;
                }
                Vector3 prev=vip.position;foreach(var point in route){pathLength+=Vector3.Distance(prev,point);prev=point;}
                for(int i=0;i<(Mode==ComicMode.Wedding?8:6);i++)AddDuck(i,2,i<2?2:8+(i-2)*7);
                CreateExit(route[route.Length-1]);
            }
            else if(Mode==ComicMode.Impostor)
            {
                realSuspect=UnityEngine.Random.Range(0,7);
                for(int i=0;i<7;i++)
                {
                    var person=PigeonWorld.Human(root,i%5).transform;person.name="CROWD / "+(i+1);crowd.Add(person);
                    if(i==realSuspect)
                    {
                        PigeonWorld.Part("Suspicious beak",person,new Vector3(0,1.73f,.25f),new Vector3(.28f,.1f,.22f),"DDA853");
                        PigeonWorld.Part("Webbed shoe",person,new Vector3(.18f,.12f,.18f),new Vector3(.4f,.1f,.5f),"DDA853");
                    }
                }
                AddDuck(0,3,0);ducks[0].body.gameObject.SetActive(false);ducks[0].active=false;
                route=new[]{new Vector3(-13,.12f,-3),new Vector3(-13,.12f,-7),new Vector3(6,.12f,-7),new Vector3(6,.12f,6),new Vector3(-17,.12f,10)};CreateExit(route[route.Length-1]);PositionCrowd();
            }
            else
            {
                AddDuck(0,Mode==ComicMode.FryKing?4:3,0);ducks[0].active=true;ducks[0].body.gameObject.SetActive(true);
                ducks[0].body.position=new Vector3(12,.12f,-3);
                route=new[]{new Vector3(6,.12f,-3),new Vector3(-7,.12f,-3),new Vector3(-7,.12f,10),new Vector3(-17,.12f,12)};
                if(Mode==ComicMode.Briefcase)PigeonWorld.Part("Stolen briefcase",ducks[0].body,new Vector3(.4f,.47f,0),new Vector3(.2f,.5f,.6f),"A4774C");
                else
                {
                    PigeonWorld.Part("Fry crown",ducks[0].body,new Vector3(0,1.2f,.25f),new Vector3(.5f,.23f,.4f),"E3BD73");
                    for(int i=0;i<3;i++)PigeonWorld.Part("Crown fry",ducks[0].body,new Vector3((i-1)*.18f,1.4f,.25f),new Vector3(.1f,.3f,.1f),"E3BD73");
                    PigeonWorld.Part("Chip armor",ducks[0].body,new Vector3(0,.48f,0),new Vector3(.68f,.4f,.85f),"D4A56A");
                }
                CreateExit(route[route.Length-1]);
            }
        }
        void CreateExit(Vector3 p)
        {
            var exit=PigeonWorld.Group("COMIC EXIT",root,p).transform;
            for(int s=-1;s<=1;s+=2)PigeonWorld.Part("Finish post",exit,new Vector3(s*1.2f,1,0),new Vector3(.14f,2,.14f),"ADCFAB");
            PigeonWorld.Part("Finish ribbon",exit,new Vector3(0,1.7f,0),new Vector3(2.5f,.22f,.12f),"E3BD73");
        }
        void AddDuck(int i,int health,float at)
        {
            var d=new ComicDuck{health=health,spawnAt=at};d.body=PigeonWorld.Bird(root,"DUCK TROUBLE / "+i,"A89168",true).transform;
            d.stars=PigeonWorld.Group("Cartoon stars",d.body,new Vector3(0,1.45f,0)).transform;
            for(int s=0;s<3;s++){float a=s*Mathf.PI*2/3;var star=PigeonWorld.Part("Star",d.stars,new Vector3(Mathf.Sin(a)*.5f,0,Mathf.Cos(a)*.5f),new Vector3(.14f,.14f,.14f),"F1C465");star.transform.localEulerAngles=new Vector3(0,0,45);}
            d.stars.gameObject.SetActive(false);d.body.gameObject.SetActive(false);ducks.Add(d);
        }
        void PositionCrowd()
        {
            for(int i=0;i<crowd.Count;i++)if(crowd[i].gameObject.activeSelf)
            {
                float a=i*Mathf.PI*2/7+Mathf.Sin(clock*.12f+i)*.16f;
                crowd[i].position=new Vector3(-7+Mathf.Sin(a)*3.2f,.12f,-2+Mathf.Cos(a)*3.2f);
                crowd[i].rotation=Quaternion.Euler(0,(a+Mathf.PI)*Mathf.Rad2Deg,0);
            }
            if(ducks.Count>0&&!Exposed)ducks[0].body.position=crowd[realSuspect].position;
        }
        bool Available(BirdState b){return b.caught<=0&&b.recall<=0&&b.action!=3&&b.energy>=.18f&&b.obsession<=0;}
        public bool WantsAction(BirdState b){return Enabled&&!Resolved&&string.IsNullOrEmpty(Failure)&&Available(b)&&b.sector==Sector;}
        public bool Steer(BirdState b)
        {
            if(!WantsAction(b))return false;
            Vector3 p=Focus;
            if(g.tech.Fighter(b))
            {
                var enemy=ducks.Where(d=>Targetable(d.body)).OrderBy(d=>Vector3.Distance(b.body.position,d.body.position)).FirstOrDefault();
                if(enemy==null)return false;p=enemy.body.position;b.destination=p;b.focus=p+Vector3.up*.6f;
                b.activity=Vector3.Distance(b.body.position,p)<2?BirdActivity.Brawling:BirdActivity.Pursuing;
                b.status=b.activity==BirdActivity.Brawling?"j.action.peck":"j.action.chase";
            }
            else if(b.action==0)
            {
                b.destination=p+new Vector3(-2,0,-2);b.focus=p+Vector3.up;
                b.activity=EscortMode?BirdActivity.Guarding:BirdActivity.Watching;b.status=EscortMode?"j.action.guard":"j.action.inspect";
            }
            else if(b.action==1&&g.stock>0&&(EscortMode||Mode==ComicMode.FryKing&&Bribes<3))
            {
                b.destination=p+new Vector3(2,0,-1);b.focus=p+Vector3.up*.6f;
                b.activity=BirdActivity.FeedingDucks;b.status="j.action.feed";
            }
            else return false;
            b.destination.y=.12f;return true;
        }
        public bool Targetable(Transform t)
        {
            var d=ducks.Find(a=>a.body==t);return Enabled&&!Resolved&&string.IsNullOrEmpty(Failure)&&d!=null&&d.active&&!d.defeated&&(Mode!=ComicMode.Impostor||Exposed)&&(Mode!=ComicMode.FryKing||Bribes>=3);
        }
        public IEnumerable<Transform> Targets {get{return ducks.Where(d=>Targetable(d.body)).Select(d=>d.body);}}
        public void WeaponHit(Transform t){var d=ducks.Find(a=>a.body==t);if(d!=null&&Targetable(t))Hit(d,null);}
        void Hit(ComicDuck d,BirdState attacker)
        {
            if(d.defeated)return;d.health--;d.stun=1.8f;d.stars.gameObject.SetActive(true);
            if(attacker!=null)
            {
                attacker.energy=Mathf.Max(.08f,attacker.energy-.025f);attacker.exposure=Mathf.Clamp01(attacker.exposure+.025f);
                attacker.resultKey="j.result.hit";attacker.resultAmount=1;attacker.resultTime=2;
                d.body.position+=Vector3.ClampMagnitude(d.body.position-attacker.body.position,1)*.8f;
            }
            PigeonSound.Impact();
            if(d.health<=0)
            {
                d.defeated=true;Repelled++;d.body.localEulerAngles=new Vector3(0,d.body.eulerAngles.y,65);
                if(!EscortMode){Caught=true;g.AddLog("j.log.caught");PigeonSound.Success();}else g.AddLog("j.log.repel",Repelled);
            }
        }
        public float Evidence(int i){return i>=0&&i<7?Mathf.Clamp01(clues[i]/4):0;}
        public string Clue(int i){return L.T(Evidence(i)<1?"j.clue.wait":i==realSuspect?"j.clue.duck":"j.clue.human."+(i%3));}
        public bool SelectSuspect(int i)
        {
            if(!g.running||g.InputBlocked||Mode!=ComicMode.Impostor||Exposed||i<0||i>=crowd.Count)return false;
            SelectedSuspect=i;foreach(var b in g.birds)b.decision=0;g.FocusOperation();return true;
        }
        public bool Accuse()
        {
            if(!g.running||g.InputBlocked||Mode!=ComicMode.Impostor||Exposed||SelectedSuspect<0||Evidence(SelectedSuspect)<1)return false;
            if(SelectedSuspect!=realSuspect)
            {
                g.funds-=15;g.penalties+=15;g.AddLog("j.log.innocent");PigeonSound.Mistake();return false;
            }
            Exposed=true;waypoint=0;
            var d=ducks[0];d.active=true;d.body.position=crowd[realSuspect].position;d.body.gameObject.SetActive(true);crowd[realSuspect].gameObject.SetActive(false);
            g.AddLog("j.log.unmask");PigeonSound.Alert();return true;
        }
        void Fail(string key)
        {
            if(!string.IsNullOrEmpty(Failure)||Resolved)return;Failure=key;g.AddLog(key);PigeonSound.Alert();g.EndDay(true);
        }
        void Move(Transform t,Vector3 dest,float distance)
        {
            Vector3 delta=dest-t.position;delta.y=0;if(delta.sqrMagnitude<.001f)return;
            t.position=Vector3.MoveTowards(t.position,dest,distance);t.rotation=Quaternion.LookRotation(delta);
        }
        void FollowRoute(Transform body,float dt,float speed,bool human)
        {
            if(waypoint>=route.Length)return;Vector3 prev=body.position;Move(body,route[waypoint],dt*speed);traveled+=Vector3.Distance(prev,body.position);
            if(Vector3.Distance(body.position,route[waypoint])<.3f)waypoint++;
            if(waypoint>=route.Length)
            {
                if(human){Escorted=true;g.AddLog("j.log.escort");PigeonSound.Success();}
                else Fail("j.fail.escape");
            }
        }
        public void Tick(float dt)
        {
            if(!Enabled||!g.running||g.InputBlocked||Resolved||!string.IsNullOrEmpty(Failure))return;
            clock+=dt;marked=Mathf.Max(0,marked-dt*.35f);
            if(lastZone>=0&&Sector!=lastZone){g.AddLog("j.log.zone");PigeonSound.Coo();}lastZone=Sector;
            if(Mode==ComicMode.Impostor)PositionCrowd();
            if(EscortMode)
            {
                for(int i=0;i<ducks.Count;i++)
                {
                    var d=ducks[i];if(!d.active&&clock>=d.spawnAt)
                    {d.active=true;d.body.gameObject.SetActive(true);float a=i*2.4f;d.body.position=vip.position+new Vector3(Mathf.Sin(a)*8,0,Mathf.Cos(a)*8);d.body.position=new Vector3(d.body.position.x,.12f,d.body.position.z);}
                }
            }
            foreach(var b in g.birds)
            {
                if(!WantsAction(b))continue;int id=g.birds.IndexOf(b);float distance=Vector3.Distance(b.body.position,Focus);
                if(b.action==0&&b.risk<=.5f&&distance<11)
                {
                    marked=Mathf.Min(8,marked+dt);
                    if(Mode==ComicMode.Impostor&&!Exposed)for(int i=0;i<crowd.Count;i++)if(Vector3.Distance(b.body.position,crowd[i].position)<11)clues[i]=Mathf.Min(4,clues[i]+dt);
                }
                if(b.action==1&&clock>=feedAt[id]&&g.stock>0&&distance<5&&(EscortMode||Mode==ComicMode.FryKing&&Bribes<3))
                {
                    var close=ducks.Where(d=>d.active&&!d.defeated&&Vector3.Distance(d.body.position,b.body.position)<7).FirstOrDefault();
                    if(close!=null)
                    {
                        feedAt[id]=clock+7;g.stock--;g.foodSpentToday++;close.stun=5;close.stars.gameObject.SetActive(true);
                        if(Mode==ComicMode.FryKing){Bribes++;if(Bribes==3){var armor=ducks[0].body.Find("Chip armor");if(armor!=null)armor.gameObject.SetActive(false);}}
                        b.resultKey="j.result.bribe";b.resultAmount=1;b.resultTime=3;g.AddLog("j.log.bribe",b.name);PigeonSound.Eat();
                    }
                }
                if(g.tech.Fighter(b)&&clock>=peckAt[id])
                {
                    var enemy=ducks.Where(d=>Targetable(d.body)&&Vector3.Distance(d.body.position,b.body.position)<2.2f).OrderBy(d=>Vector3.Distance(d.body.position,b.body.position)).FirstOrDefault();
                    if(enemy!=null){peckAt[id]=clock+g.tech.AttackCooldown(b)*(marked>=2?.7f:1);Hit(enemy,b);}
                }
            }
            foreach(var d in ducks)
            {
                if(!d.active)continue;d.stun=Mathf.Max(0,d.stun-dt);
                d.stars.gameObject.SetActive(d.stun>0||d.defeated);d.stars.localRotation=Quaternion.Euler(0,clock*160,0);
                if(d.defeated||d.stun>0)continue;
                if(EscortMode)
                {
                    Move(d.body,vip.position,dt*1.05f);
                    if(!Escorted&&Vector3.Distance(d.body.position,vip.position)<1.5f&&clock>=d.attackAt)
                    {
                        d.attackAt=clock+4;bool guard=g.birds.Any(b=>WantsAction(b)&&b.action==0&&b.risk<=.5f&&Vector3.Distance(b.body.position,vip.position)<6);
                        Health=Mathf.Max(0,Health-(guard?4:10));g.AddLog("j.log.vipHit");PigeonSound.Impact();
                    }
                }
            }
            if(Resolved)return;
            if(EscortMode)
            {
                if(Health<=0){Fail(Mode==ComicMode.Wedding?"j.fail.cake":"j.fail.baguette");return;}
                bool blocked=ducks.Any(d=>d.active&&!d.defeated&&d.stun<=0&&Vector3.Distance(d.body.position,vip.position)<2.4f);
                if(!blocked)FollowRoute(vip,dt,Mode==ComicMode.Wedding?.58f:.62f,true);
            }
            else
            {
                var d=ducks[0];bool canFlee=Mode==ComicMode.Impostor?Exposed:Mode==ComicMode.FryKing?Bribes>=3||clock>40:clock>6;
                if(canFlee&&d.stun<=0)FollowRoute(d.body,dt,Mode==ComicMode.FryKing?.82f:1.05f,false);
                if(clock>=TimeLimit)Fail(Mode==ComicMode.Impostor&&!Exposed?"j.fail.disguise":"j.fail.escape");
            }
        }
    }
}

#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
namespace BigPigeon
{
    public static class ComicValidation
    {
        static readonly System.Reflection.BindingFlags Flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        static void Reset(PigeonGame g,int day)
        {
            g.NewCampaign();g.help=false;g.day=day;typeof(PigeonGame).GetMethod("ResetDay",Flags).Invoke(g,null);g.Launch();g.opsOpen=false;
            foreach(var b in g.birds){b.action=3;b.decision=1000;b.destination=b.body.position;b.spy=0;b.steal=0;b.curiosity=0;}
        }
        static BirdState Role(PigeonGame g,int i,int role,float risk,Vector3 p)
        {
            g.Select(i);g.Preset(role==5?4:role);var b=g.birds[i];b.action=role;b.decision=100;b.risk=risk;b.sector=g.comic.Sector;b.body.position=p;b.destination=p;return b;
        }
        public static string Run()
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Play mode required");
            bool mode=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string production=PlayerPrefs.GetString(PigeonGame.SaveKey,""),productionOptions=PlayerPrefs.GetString("BigPigeon.Options.v2","");
            string save=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),options=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hadSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hadOptions=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            int checks=0;var report=new StringBuilder("# Comic encounters v0.8\n\n");
            Action<bool,string> check=(ok,label)=>{checks++;report.AppendLine((ok?"PASS / ":"FAIL / ")+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current=new AgencyOptions{tutorial=false,daySeconds=240,reduceMotion=true,master=0};
                Reset(g,11);var duck=g.comic.ducks[0];Vector3 p=duck.body.position;
                Role(g,0,1,1,p);g.comic.Tick(1);check(duck.health==3,"high risk forager does not become a melee fighter");
                Role(g,0,2,.59f,p);g.comic.Tick(1);check(duck.health==3,"explorer never replaces the explicit Combat priority");
                Role(g,0,5,.1f,p);g.comic.Tick(.1f);check(duck.health==2&&duck.stun>0&&duck.stars.gameObject.activeSelf,"explicit low-risk fighter pecks, stuns and shows physical cartoon stars");
                int hp=duck.health;g.comic.Tick(.1f);check(duck.health==hp,"melee cooldown prevents frame-rate-dependent repeated hits");
                g.birds[0].recall=9;check(!g.comic.Steer(g.birds[0]),"returning agents cannot chase");
                Reset(g,9);check(g.comic.Crowd.Count==7&&!g.comic.Exposed&&!g.comic.ducks[0].active,"impostor starts hidden among seven visible people");
                g.comic.SelectSuspect(0);check(!g.comic.Accuse(),"accusation requires observed evidence");
                g.paused=true;float clock=g.comic.Clock;g.comic.Tick(10);check(clock==g.comic.Clock,"pause freezes encounter and escape clocks");g.paused=false;
                Role(g,0,0,.25f,g.SectorPoint(0));g.comic.Tick(4.2f);
                check(Enumerable.Range(0,7).All(i=>g.comic.Evidence(i)>=1),"nearby cautious scout reveals the crowd's readable clues");
                int real=Enumerable.Range(0,7).First(i=>g.comic.Clue(i)==L.T("j.clue.duck"));int innocent=(real+1)%7;
                int funds=g.funds;g.comic.SelectSuspect(innocent);check(!g.comic.Accuse()&&g.funds==funds-15&&!g.comic.Exposed,"wrong accusation charges apology without targeting a human");
                g.comic.SelectSuspect(real);check(g.comic.Accuse()&&g.comic.Exposed&&g.comic.ducks[0].active&&!g.comic.Crowd[real].gameObject.activeSelf,"correct accusation replaces disguise with fleeing duck");
                check(!g.Success,"revealing identity alone cannot win interception mission");
                check(g.comic.EscapeLeft>0&&g.comic.EscapeLeft<100-g.comic.Clock,"escape HUD estimates the actual physical route instead of an unrelated larger timer");
                Role(g,1,5,.7f,g.comic.Focus+Vector3.left*2);check(g.comic.Steer(g.birds[1])&&g.birds[1].status=="j.action.chase","automatic pursuit has a clear action state");
                Reset(g,13);var supplier=Role(g,0,1,.4f,g.comic.Focus);g.stock=0;
                check(!g.comic.Steer(supplier),"empty stock sends the forager back to normal food collection");
                g.stock=1;check(g.comic.Steer(supplier),"available stock lets the forager approach and feed the king");g.Step(5);
                check(g.todayFries==0&&g.foodSpentToday==1,"feeding does not simultaneously generate imaginary harvested fries");
                Reset(g,13);duck=g.comic.ducks[0];check(!g.comic.Targetable(duck.body),"Fry King's armor blocks both melee and equipment targeting");
                var forager=Role(g,0,1,.4f,duck.body.position);int stock=g.stock;int spent=g.foodSpentToday;
                for(int i=0;i<3;i++){forager.body.position=duck.body.position;g.comic.Tick(i==0?.1f:7.1f);}
                check(g.comic.Bribes==3&&g.stock==stock-3&&g.foodSpentToday==spent+3,"three bribes consume three actual stored fries");
                check(!duck.body.Find("Chip armor").gameObject.activeSelf&&g.comic.Targetable(duck.body),"three portions visibly remove armor and enable combat");
                forager.body.position=duck.body.position;g.comic.Tick(1);check(g.comic.Bribes==3&&g.foodSpentToday==spent+3,"satisfied king no longer drains food");
                Reset(g,9);g.comic.Tick(101);check(g.report&&!g.Success&&g.comic.Failure=="j.fail.disguise"&&g.OutcomeReason==L.T("j.fail.disguise"),"unobserved infiltrator escape ends the day with explicit reason");
                Reset(g,11);for(int tick=0;tick<1000&&g.running;tick++)g.comic.Tick(.1f);
                check(g.report&&g.comic.Failure=="j.fail.escape"&&g.comic.Clock<90&&g.comic.EscapeLeft<1,"unopposed thief reaches the physical exit with an accurate final countdown");
                Reset(g,7);for(int tick=0;tick<1500&&g.running;tick++)g.Step(.1f);
                check(g.report&&g.comic.Health<=0&&g.comic.Failure=="j.fail.baguette","unprotected moving VIP genuinely loses cargo and fails");
                Reset(g,18);check(g.comic.ducks.Count==8&&g.comic.EscortMode,"wedding escort has eight staggered physical attackers");
                Reset(g,2);check(!g.comic.Enabled&&g.comic.ducks.Count==0&&g.comic.Crowd.Count==0,"tutorial reset removes all encounter actors and rules");
                check(PlayerPrefs.GetString(PigeonGame.SaveKey,"")==production&&PlayerPrefs.GetString("BigPigeon.Options.v2","")==productionOptions,"all scenarios preserve the actual user's save and options");
                report.AppendLine("\n"+checks+" checks passed. Behavioral movement and the full 20-day campaign are additionally covered by BehaviorCampaignValidation.");
            }
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/ComicValidation-v0.8.md",report.ToString());
                if(hadSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,save);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hadOptions)PlayerPrefs.SetString(PigeonOptions.ActiveKey,options);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);g.ReturnToMenu();PigeonGame.ValidationMode=mode;
            }
            return report.ToString();
        }
    }
}
#endif

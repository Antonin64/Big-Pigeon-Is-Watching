#if UNITY_EDITOR
using System;
using System.Linq;
using System.Text;
using UnityEngine;
namespace BigPigeon
{
    public static class BuilderRegression
    {
        static readonly System.Reflection.BindingFlags Flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        static void Begin(PigeonGame g)
        {
            g.NewCampaign();g.help=false;g.day=4;typeof(PigeonGame).GetMethod("ResetDay",Flags).Invoke(g,null);g.Launch();g.speed=0;
            for(int i=1;i<g.birds.Count;i++){var b=g.birds[i];b.action=3;b.decision=999;b.destination=b.body.position;}
        }
        public static string Run()
        {
            var g=PigeonGame.Instance;if(g==null)throw new Exception("Play mode required");
            bool previous=PigeonGame.ValidationMode;PigeonGame.ValidationMode=true;
            string production=PlayerPrefs.GetString(PigeonGame.SaveKey,""),productionOptions=PlayerPrefs.GetString("BigPigeon.Options.v2","");
            string save=PlayerPrefs.GetString(PigeonGame.ActiveSaveKey,""),options=PlayerPrefs.GetString(PigeonOptions.ActiveKey,""),live=JsonUtility.ToJson(PigeonOptions.Current);
            bool hasSave=PlayerPrefs.HasKey(PigeonGame.ActiveSaveKey),hasOptions=PlayerPrefs.HasKey(PigeonOptions.ActiveKey);
            int count=0;var report=new StringBuilder("# Builder regression\n\n");
            Action<bool,string> check=(ok,label)=>{count++;report.AppendLine((ok?"PASS":"FAIL")+" / "+label);if(!ok)throw new Exception(label);};
            try
            {
                PigeonOptions.Current=new AgencyOptions{tutorial=false,daySeconds=240,reduceMotion=true,master=0};
                Begin(g);
                check(g.tech.constructed==0&&g.tech.materials==12&&g.tech.sites.All(s=>!s.built&&!s.paid&&s.model==null),"starting day four creates no completed perch or paid scaffold");
                check(g.tech.sites.All(s=>s.root.GetComponentsInChildren<Renderer>().All(r=>r.transform.localScale.y<.02f)),"empty sites contain flat painted outlines only, no upright perch-like posts");
                g.Select(0);g.Preset(3);g.Sector(0);var bird=g.birds[0];
                var predicted=g.tech.Job(bird);g.tech.Job(bird);
                check(predicted!=null&&bird.buildSite==0,"UI job queries do not start or change a construction order");
                g.Step(.1f);int pinned=bird.buildSite;
                check(pinned>0&&g.tech.Job(bird)!=null&&g.tech.Job(bird).id+1==pinned,"builder locks its first chosen site before travelling or working");
                for(int tick=0;tick<600&&g.running&&g.tech.constructed<1;tick++)g.Step(.1f);
                check(g.tech.constructed==1&&g.tech.materials==8&&g.tech.sites.Count(s=>s.paid)==1,"one Builder order constructs one perch and charges four materials once");
                var site=g.tech.sites[pinned-1];Vector3 anchor=site.root.position,model=site.model.position;Bounds bounds=site.model.GetComponentsInChildren<Renderer>().First().bounds;
                check(site.root.parent.name=="FIELD CONSTRUCTIONS"&&site.model.parent==site.root&&!g.birds.Any(b=>site.root.IsChildOf(b.body)),"the completed model is parented to a fixed world site, never to a pigeon");
                for(int tick=0;tick<600&&g.running;tick++)g.Step(.1f);
                check(g.tech.constructed==1&&g.tech.materials==8&&g.tech.sites.Count(s=>s.paid)==1,"remaining a builder for a minute does not queue the two other perches");
                check(bird.buildSite==pinned&&g.tech.Job(bird)==null&&bird.status=="t.action.done"&&bird.activity==BirdActivity.Waiting,"completed builder retains its assignment and visibly waits for another order");
                Vector3 start=bird.body.position;g.Preset(0);g.Sector(1);
                for(int tick=0;tick<180&&g.running;tick++)g.Step(.1f);
                check(Vector3.Distance(start,bird.body.position)>8,"pigeon really moves into another district during the anchoring check");
                check(Vector3.Distance(site.root.position,anchor)<.0001f&&Vector3.Distance(site.model.position,model)<.0001f&&Vector3.Distance(site.model.GetComponentsInChildren<Renderer>().First().bounds.center,bounds.center)<.0001f,"moving a pigeon does not move the perch root, mesh or world bounds");
                foreach(int view in new[]{0,1}){PigeonOptions.Current.cameraMode=view;g.FollowCamera(bird,true);}
                g.city.ShowAgent(bird);g.city.ShowOverview();
                check(Vector3.Distance(site.root.position,anchor)<.0001f&&Vector3.Distance(site.model.position,model)<.0001f,"both camera modes and equipment preview leave existing construction transforms untouched");
                int materials=g.tech.materials;g.paused=true;
                check(g.tech.AssignNearest(bird)&&bird.construction>.9f&&bird.buildSite!=pinned&&g.tech.sites[bird.buildSite-1].zone==1,"nearby-site button gives an explicit new fixed assignment and activates Builder");
                g.Step(5);g.tech.Tick(5);check(g.tech.materials==materials&&g.tech.constructed==1,"planning while paused does not spend materials or construct instantly");g.paused=false;
                for(int tick=0;tick<600&&g.running&&g.tech.constructed<2;tick++)g.Step(.1f);
                check(g.tech.constructed==2&&g.tech.materials==4,"a deliberate second order builds exactly one additional installation");
                int second=bird.buildSite;for(int tick=0;tick<150&&g.running;tick++)g.Step(.1f);
                check(g.tech.constructed==2&&bird.buildSite==second&&g.tech.materials==4,"the second order also stops without an automatic third build");
                check(Vector3.Distance(site.root.position,anchor)<.0001f&&Vector3.Distance(site.model.position,model)<.0001f,"assigning and building elsewhere leaves the first perch in its original location");
                check(!g.tech.AssignSite(bird,pinned-1,0)&&g.tech.materials==4,"finished sites cannot be rebuilt, moved or charged again");
                // Re-selecting Builder is an explicit player order and can choose another unfinished site.
                g.Preset(3);g.Step(.1f);
                check(bird.buildSite!=second&&g.tech.Job(bird)!=null,"selecting Builder again explicitly starts a fresh single-site order");
                check(PlayerPrefs.GetString(PigeonGame.SaveKey,"")==production&&PlayerPrefs.GetString("BigPigeon.Options.v2","")==productionOptions,"regression uses isolated save slots and preserves the player's real data");
                report.AppendLine("\n"+count+" checks passed. Actual movement, resource costs, world transforms, camera changes and repeated explicit orders checked.");
            }
            finally
            {
                System.IO.File.WriteAllText("Assets/BigPigeon/Documentation/BuilderRegression.md",report.ToString());
                if(hasSave)PlayerPrefs.SetString(PigeonGame.ActiveSaveKey,save);else PlayerPrefs.DeleteKey(PigeonGame.ActiveSaveKey);
                if(hasOptions)PlayerPrefs.SetString(PigeonOptions.ActiveKey,options);else PlayerPrefs.DeleteKey(PigeonOptions.ActiveKey);
                PlayerPrefs.Save();PigeonOptions.Current=JsonUtility.FromJson<AgencyOptions>(live);g.ReturnToMenu();PigeonGame.ValidationMode=previous;
            }
            return report.ToString();
        }
    }
}
#endif

using System.Linq;
using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        void Operations()
        {
            if(G.campaign==null)return;var c=G.campaign;var s=c.Current;
            Shade();Box(new Rect(150,65,1300,885),panel);Border(new Rect(150,65,1300,885),line);
            Text(192,96,890,56,L.T("c.dossier")+" / "+G.Mission.title,27,ink,true,title);
            if(Btn(new Rect(1105,99,128,43),L.T(G.paused?"resume":"pause"),G.paused,G.running,L.T("help.pause"),L.T("ui.startFirst")))G.paused=!G.paused;
            if(Btn(new Rect(1245,99,163,43),L.T(G.briefing?"ui.closeDossier":"ui.seeCameras"),false,true,L.T("help.close")))G.opsOpen=false;
            Text(192,164,1216,40,L.F("b.status",G.stock,G.story.intel,Mathf.RoundToInt(G.threat*100),c.CompletedCount,c.Total),17,mint);
            Small(192,216,740,L.T(c.Parallel?"b.parallel":"b.learning"),gold);
            for(int i=0;i<c.Total;i++)
            {
                float y=252+i*62;bool current=c.index==i&&!c.Complete,active=c.Active(i);
                string prefix=c.Done(i)?"✓ ":active?"• ":"→ ";
                if(Btn(new Rect(192,y,740,54),prefix+c.Describe(c.tasks[i]),current,active,L.T(c.Done(i)?"b.doneHelp":active?"b.focusHelp":"b.lockedHelp"),L.T(c.Done(i)?"b.doneHelp":"b.lockedHelp")))c.FocusTask(i);
            }
            Bar(new Rect(192,510,740,5),c.CompletedCount/(float)c.Total,mint);
            Text(192,535,740,112,c.Hint,18,ink);
            if(s!=null&&s.kind==TaskKind.Choice)
            {
                for(int i=0;i<3;i++)
                {
                    var state=c.Check((InterfaceAction)((int)InterfaceAction.Choice0+i));
                    if(Btn(new Rect(192,660+i*79,740,70),c.ChoiceText(i),false,state.allowed,c.ChoiceText(i),state.Message))c.Choose(i);
                }
            }
            else
            {
                Small(192,666,740,L.T("ui.requirements"),mint);RequirementRows(192,698,740);
                bool photo=s!=null&&(s.kind==TaskKind.Identify||s.kind==TaskKind.Follow||s.kind==TaskKind.Angles||s.kind==TaskKind.Photo);
                Text(192,825,740,42,L.T(c.Complete?"ui.completed":photo?"ui.clickFeed":"b.automatic"),17,photo?gold:mint);
                if(Btn(new Rect(192,877,photo?360:740,44),L.T("ui.seeCameras"),false,G.running,L.T("help.ui.seeCameras"),L.T("ui.startFirst")))G.opsOpen=false;
                if(photo&&Btn(new Rect(568,877,364,44),L.T("ui.focusClue"),false,G.running,L.T("help.ui.focusClue"),L.T("ui.startFirst")))G.FocusOperation();
            }
            if(Btn(new Rect(974,216,211,48),L.T("ui.agentsTab"),operationTab==0,true,L.T("help.ui.agentsTab")))operationTab=0;
            if(Btn(new Rect(1197,216,211,48),L.T("b.synergiesTab"),operationTab==1,true,L.T("b.synergiesHelp")))operationTab=1;
            if(operationTab==0)OperationAgents();else OperationSynergies();
            if(G.briefing&&Btn(new Rect(974,882,434,44),L.T("start"),true,true,L.T("help.start")))G.Launch();
            Text(192,927,1216,22,!string.IsNullOrEmpty(c.lastMessage)?c.lastMessage:G.paused?L.T("paused"):L.T(c.Parallel?"b.liveParallel":"b.liveLearn"),13,!string.IsNullOrEmpty(c.lastMessage)?red:gold);
        }
        void OperationAgents()
        {
            float x=974;var b=G.birds[G.selected];
            Small(x,294,434,L.T("ui.agentSelect"),mint);
            float width=(434-(G.birds.Count-1)*8)/G.birds.Count;
            for(int i=0;i<G.birds.Count;i++)if(Btn(new Rect(x+i*(width+8),326,width,39),(i+1).ToString(),G.selected==i,true,G.birds[i].name))G.Select(i);
            Text(x,383,434,43,b.name,29,ink,true,title);
            Small(x,446,434,L.T("ui.profile"),mint);
            for(int i=0;i<3;i++)if(Btn(new Rect(x+i*148,478,138,43),L.T(new[]{"scout","thief","explorer"}[i]),i==0?b.spy>.8f&&b.steal<.2f:i==1?b.steal>.8f:b.curiosity>.8f))G.Preset(i);
            Small(x,546,434,L.T("ui.assignment"),mint);
            for(int i=0;i<3;i++)if(Btn(new Rect(x+i*148,578,138,43),L.Sector(i),b.sector==i))G.Sector(i);
            Small(x,650,340,L.T("risk"),gold);Text(x+355,645,79,29,Mathf.RoundToInt(b.risk*100)+"%",20,gold,true,mono);
            float old=b.risk;ValueSlider(new Rect(x,681,434,23),ref b.risk,0,1,gold,400);if(old!=b.risk)b.decision=0;
            RegisterHover(new Rect(x,645,434,63),L.T("help.risk"));
            int combo=G.synergies.SelectedCombo(b);
            Text(x,718,434,65,combo>=0?L.T("s.name."+combo)+" / "+G.synergies.Partners(b.sector,combo):L.T("b.waitPartners"),16,combo>=0?mint:muted);
            Text(x,798,434,34,L.F("energy",Mathf.RoundToInt(b.energy*100))+" / "+L.F("c.exposure",Mathf.RoundToInt(b.exposure*100)),16,ink);
            if(!G.briefing)ActionButton(new Rect(x,852,434,50),"ui.recall",InterfaceAction.Recall,()=>G.Recall());
        }
        void OperationSynergies()
        {
            float x=974;var b=G.birds[G.selected];
            Text(x,282,434,47,L.T("b.sameSector")+" / "+L.Sector(b.sector),17,mint,true);
            for(int i=0;i<4;i++)
            {
                float y=337+i*120;bool on=G.synergies.active[b.sector,i];bool known=(G.story.discoveredCombos&(1<<i))!=0;
                Box(new Rect(x,y,434,111),bg);Border(new Rect(x,y,434,111),on?mint:line);
                Text(x+12,y+9,410,29,L.T("s.name."+i)+(on?" ✓":""),17,on?mint:gold,true);
                Text(x+12,y+42,410,62,L.T(known||G.day<=6?"s.recipe."+i:"s.clue."+i),15,ink);
                RegisterHover(new Rect(x,y,434,111),L.T("s.recipe."+i)+"\n"+L.T("s.effect."+i)+(on?"\n"+G.synergies.Partners(b.sector,i):""));
            }
            Text(x,829,434,43,L.F("b.cacheStatus",G.synergies.CacheCount,G.synergies.sharedMeals),15,muted);
        }
        void OperationMarkers(Rect view,BirdState b)
        {
            var c=G.campaign;if(c==null||c.Current==null||c.Current.kind!=TaskKind.Photo)return;
            int index=c.Current.target;Transform target=c.props[index];Rect hit;
            if(Vector3.Distance(b.body.position,target.position)>24+G.lens*6||!SubjectBounds(b.camera,target,index==2?3.4f:1.8f,view,out hit))return;
            Border(hit,gold);Text(Mathf.Clamp(hit.x,view.x+4,view.xMax-250),Mathf.Min(hit.yMax+3,view.yMax-65),248,35,L.T("c.object."+index),13,gold,true);
            if(GUI.Button(hit,GUIContent.none,GUIStyle.none)&&c.Photo(index))PigeonSound.Coo();
        }
    }
}

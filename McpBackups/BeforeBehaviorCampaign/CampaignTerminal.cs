using UnityEngine;
namespace BigPigeon
{
    public partial class BunkerTerminal
    {
        void Operations()
        {
            if(G.campaign==null)return;var c=G.campaign;var s=c.Current;
            string stageKey=G.day+"/"+c.index;
            if(operationStage!=stageKey)
            {
                operationStage=stageKey;
                operationTab=s!=null&&(s.kind==TaskKind.Prepare||s.kind==TaskKind.Relay||s.kind==TaskKind.Jam||s.kind==TaskKind.Transmit||s.kind==TaskKind.Recharge||s.kind==TaskKind.Choice)?1:0;
            }
            Shade();Box(new Rect(150,65,1300,885),panel);Border(new Rect(150,65,1300,885),line);
            Text(192,96,890,56,L.T("c.dossier")+" / "+G.Mission.title,27,ink,true,title);
            if(Btn(new Rect(1105,99,128,43),L.T(G.paused?"resume":"pause"),G.paused,G.running,L.T("help.resume"),G.running?null:L.T("ui.startFirst")))G.paused=!G.paused;
            if(Btn(new Rect(1245,99,163,43),L.T(G.briefing?"ui.closeDossier":"ui.seeCameras"),false,true,L.T(G.briefing?"help.close":"help.ui.seeCameras")))G.opsOpen=false;
            Text(192,166,1216,37,L.F("c.status",c.RelayCount,G.story.support,G.story.duckTrust,G.story.pressure),17,mint);
            Small(192,216,740,L.T("ui.currentStep")+" / "+L.F("c.stage",Mathf.Min(c.index+1,c.Total),c.Total),gold);
            Text(192,250,740,76,c.Objective,25,ink,true,title);
            Bar(new Rect(192,332,740,5),c.index/(float)c.Total,mint);
            for(int i=0;i<c.tasks.Length;i++)
            {
                float y=350+i*39;Color color=i<c.index?mint:i==c.index?gold:muted;
                Box(new Rect(192,y+7,9,9),i<c.index?mint:i==c.index?gold:line);
                Text(214,y,718,36,(i+1)+". "+c.Describe(c.tasks[i]),15,color,i==c.index);
            }
            string instruction=c.Hint;
            if(s!=null&&s.kind==TaskKind.Deduce)instruction=L.T("c.analysisClue."+G.day);
            if(s!=null&&s.kind==TaskKind.Follow&&c.stepValue>0)instruction+=" "+L.F("c.photoNext",c.PhotoWait);
            Text(192,523,740,76,instruction,18,ink);
            bool action=G.running&&!G.InputBlocked;
            if(s!=null&&s.kind==TaskKind.Choice)
            {
                for(int i=0;i<3;i++)
                {
                    var state=c.Check((InterfaceAction)((int)InterfaceAction.Choice0+i));
                    if(Btn(new Rect(192,613+i*88,740,56),c.ChoiceText(i),false,state.allowed,c.ChoiceText(i)+"\n"+state.Message,state.Message))c.Choose(i);
                    Text(200,674+i*88,724,27,state.allowed?L.T("ui.ready"):state.Message,14,state.allowed?mint:gold);
                }
            }
            else if(s!=null&&(s.kind==TaskKind.Decode||s.kind==TaskKind.Deduce))
            {
                for(int i=0;i<3;i++)
                {
                    Rect buttonRect=s.kind==TaskKind.Decode?new Rect(192+i*250,634,240,56):new Rect(192,613+i*74,740,60);
                    string caption=s.kind==TaskKind.Decode?L.Sector(i):L.T("c.answer."+i);
                    string reason=!action?L.T(G.running?"ui.resumeFirst":"ui.startFirst"):c.actionCooldown>0?L.F("ui.cooldown",c.actionCooldown):"";
                    if(Btn(buttonRect,caption,false,action&&c.actionCooldown<=0,L.T("c.hint."+s.kind)+"\n"+reason,reason))c.Deduce(i);
                }
                if(c.actionCooldown>0)Text(192,854,740,36,L.F("ui.cooldown",c.actionCooldown),17,gold);
            }
            else
            {
                Small(192,604,740,L.T("ui.requirements"),mint);RequirementRows(192,632,740);
                bool executable=s!=null&&(s.kind==TaskKind.Relay||s.kind==TaskKind.Synchronize||s.kind==TaskKind.Transmit||s.kind==TaskKind.Sabotage||s.kind==TaskKind.Jam||s.kind==TaskKind.Recharge);
                if(executable)
                {
                    var state=c.Check(InterfaceAction.Execute);
                    ActionButton(new Rect(192,789,740,53),c.PrimaryKey,InterfaceAction.Execute,()=>c.Execute(),true);
                    string cost=s.kind==TaskKind.Relay?L.T("ui.costRelay"):s.kind==TaskKind.Sabotage?L.T("ui.costSabotage"):s.kind==TaskKind.Jam?L.T("ui.costJam"):s.kind==TaskKind.Recharge?L.T("ui.costBattery"):s.kind==TaskKind.Transmit?L.F("ui.costIntel",s.count):"";
                    Text(192,850,740,26,cost,15,muted);
                    Text(192,880,740,37,state.allowed?L.T("ui.ready"):state.Message,16,state.allowed?mint:gold);
                }
                else
                {
                    bool manualPhoto=s!=null&&(s.kind==TaskKind.Identify||s.kind==TaskKind.Follow||s.kind==TaskKind.Angles||s.kind==TaskKind.Photo);
                    Text(192,769,740,42,s==null?L.T("ui.completed"):L.T(manualPhoto?"ui.clickFeed":"ui.automatic"),17,manualPhoto?gold:mint);
                    if(Btn(new Rect(192,827,manualPhoto&&s.kind==TaskKind.Photo?360:740,50),L.T("ui.seeCameras"),false,G.running,L.T("help.ui.seeCameras"),L.T("ui.startFirst")))G.opsOpen=false;
                    if(manualPhoto&&s.kind==TaskKind.Photo&&Btn(new Rect(568,827,364,50),L.T("ui.focusClue"),false,action,L.T("help.ui.focusClue"),L.T("ui.resumeFirst")))G.FocusOperation();
                }
            }
            if(Btn(new Rect(974,216,211,48),L.T("ui.agentsTab"),operationTab==0,true,L.T("help.ui.agentsTab")))operationTab=0;
            if(Btn(new Rect(1197,216,211,48),L.T("ui.stockTab"),operationTab==1,true,L.T("help.ui.stockTab")))operationTab=1;
            if(operationTab==0)OperationAgents();else OperationSupplies();
            if(G.briefing)
            {
                if(Btn(new Rect(974,882,434,44),L.T("start"),true,true,L.T("help.start")))G.Launch();
            }
            Text(192,925,1216,22,!string.IsNullOrEmpty(c.lastMessage)?c.lastMessage:G.paused?L.T("paused"):G.briefing?L.T("brief"):L.T("c.live"),13,!string.IsNullOrEmpty(c.lastMessage)?red:gold);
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
            Text(x,719,434,59,L.F("c.riskProfile",PigeonRisk.ScanSeconds(b.risk),PigeonRisk.Standoff(b.risk),PigeonRisk.Speed(b.risk)),16,muted);
            Text(x,794,434,34,L.F("energy",Mathf.RoundToInt(b.energy*100))+" / "+L.F("c.exposure",Mathf.RoundToInt(b.exposure*100)),16,ink);
            if(!G.briefing)ActionButton(new Rect(x,852,434,50),"ui.recall",InterfaceAction.Recall,()=>G.Recall());
        }
        void OperationSupplies()
        {
            float x=974;var story=G.story;
            Text(x,277,434,28,L.F("ui.availableCredits",G.funds),17,gold,true);
            Box(new Rect(x,314,211,73),bg);Small(x+12,324,187,L.T("c.food"),mint);Text(x+12,350,187,35,G.stock.ToString(),27,ink,true,title);
            Box(new Rect(x+223,314,211,73),bg);Small(x+235,324,187,L.T("c.intel"),mint);Text(x+235,350,187,35,story.intel.ToString(),27,ink,true,title);
            Small(x,394,434,L.T("ui.supply"),mint);
            for(int i=0;i<4;i++)
            {
                int[] price={20,12,15,18};int[] available={story.kits,story.charges,story.batteries,G.stock};int[] cap={6,8,6,60};
                float cx=x+(i%2)*223,cy=427+(i/2)*126;var a=(InterfaceAction)((int)InterfaceAction.BuyKit+i);var state=G.campaign.Check(a);
                Box(new Rect(cx,cy,211,116),bg);Text(cx+12,cy+8,187,34,L.T("c.item."+i),15,ink,true);
                Text(cx+12,cy+43,187,25,L.F("ui.stockCount",available[i],cap[i]),16,muted);
                string help=L.T("ui.buyHelp."+i)+"\n"+state.Message;
                if(Btn(new Rect(cx+12,cy+76,187,32),L.F("ui.buy",price[i]),false,state.allowed,help,state.Message))G.campaign.Resupply(i);
            }
            ActionButton(new Rect(x,698,211,54),"ui.decoy",InterfaceAction.Decoy,()=>G.campaign.Decoy(),false,null,L.T("ui.decoy")+"\n"+L.T("ui.shortDecoy"));
            ActionButton(new Rect(x+223,698,211,54),"ui.recharge",InterfaceAction.Recharge,()=>G.campaign.Battery(),false,null,L.T("ui.recharge")+"\n"+L.T("ui.shortBattery"));
            ActionButton(new Rect(x,766,211,54),"ui.deploy",InterfaceAction.Relay,()=>G.campaign.DeployRelay(),false,null,L.T("ui.deploy")+"\n"+L.T("ui.shortKit"));
            ActionButton(new Rect(x+223,766,211,54),"ui.jam",InterfaceAction.Jam,()=>G.Jam(),false,null,L.T("ui.jam")+"\n"+L.T("ui.shortJam"));
            if(!G.briefing)ActionButton(new Rect(x,837,434,43),"ui.recall",InterfaceAction.Recall,()=>G.Recall());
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

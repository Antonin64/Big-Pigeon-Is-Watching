using System;
using System.Collections.Generic;
using UnityEngine;
namespace BigPigeon
{
    [Serializable] public class InterfaceMeasurement
    {
        public string text;public Rect rect;public float requiredHeight;public int size;public bool button,enabled;public string help;
    }
    [Serializable] public class InterfaceMeasurements {public int language;public InterfaceMeasurement[] controls;}
    public partial class BunkerTerminal
    {
        public Action InterfaceRepaint;
        public readonly List<InterfaceMeasurement> interfaceMeasurements=new List<InterfaceMeasurement>();
        int operationTab;
        string hoverText="",lastHover="";float hoverStart;Vector2 hoverPoint;
        void BeginInterfaceLayer(){hoverText="";interfaceMeasurements.Clear();}
        void RegisterHover(Rect r,string message)
        {
            if(!string.IsNullOrEmpty(message)&&r.Contains(Event.current.mousePosition)){hoverText=message;hoverPoint=Event.current.mousePosition;}
        }
        void DrawHoverHelp()
        {
            if(string.IsNullOrEmpty(hoverText)){lastHover="";return;}
            if(lastHover!=hoverText){lastHover=hoverText;hoverStart=Time.realtimeSinceStartup;}
            if(Time.realtimeSinceStartup-hoverStart<.25f)return;
            Use(Sheet);
            var style=new GUIStyle(label){font=sans,fontSize=17,wordWrap=true,padding=new RectOffset(14,14,14,12)};
            style.normal.textColor=ink;
            float width=440,height=Mathf.Max(64,style.CalcHeight(new GUIContent(hoverText),width));
            float x=Mathf.Clamp(hoverPoint.x+18,CanvasBounds.xMin+12,CanvasBounds.xMax-width-12),y=hoverPoint.y+24;
            if(y+height>985)y=Mathf.Max(12,hoverPoint.y-height-15);
            var rect=new Rect(x,y,width,height);PaperSheet(rect,PigeonWorld.Hex("F5EFDC"));Box(new Rect(rect.x,rect.y,rect.width,4),red);GUI.Label(rect,hoverText,style);
        }
        string HelpFor(string caption)
        {
            string[] keys={"new","continue","options","guide","quit","resume","menu","start","scout","thief","explorer","view.short","view1","view3","enlarge","reduce","finish","recall","equipment","defaults","c.dossier","sector0","sector1","sector2","close","pause","next","gotIt","nextDay","retry","cancel"};
            foreach(string k in keys)if(caption==L.T(k))return L.T("help."+k);
            if(caption.StartsWith("×"))return L.T("help.speed");
            return "";
        }
        bool ActionButton(Rect rect,string key,InterfaceAction action,Action run,bool primary=false,string effect=null,string caption=null)
        {
            ActionReadiness state=G.campaign.Check(action);
            string description=effect??L.T("help."+key);
            string help=state.allowed?description:description+"\n\n"+state.Message;
            if(Btn(rect,caption??L.T(key),primary,state.allowed,help,state.Message)){run();return true;}return false;
        }
        void RequirementRows(float x,float y,float width)
        {
            var rows=G.campaign.Requirements();
            float rowY=y;
            for(int i=0;i<rows.Count;i++)
            {
                var item=rows[i];Color c=item.met?mint:gold;
                Box(new Rect(x,rowY+5,10,10),item.met?mint:line);Border(new Rect(x,rowY+5,10,10),c);
                label.font=sans;label.fontSize=16;label.fontStyle=FontStyle.Normal;
                float height=Mathf.Max(27,label.CalcHeight(new GUIContent(item.text),width-25));
                Text(x+22,rowY,width-25,height,item.text,16,c);rowY+=height+5;
            }
        }
    }
}



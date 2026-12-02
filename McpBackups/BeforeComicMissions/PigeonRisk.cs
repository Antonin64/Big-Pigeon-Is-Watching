using UnityEngine;
namespace BigPigeon
{
    public static class PigeonRisk
    {
        public static float Speed(float risk){return Mathf.Lerp(1.35f,2.8f,Mathf.Clamp01(risk));}
        public static float ScanSeconds(float risk){return Mathf.Lerp(8,3,Mathf.Clamp01(risk));}
        public static float CollectSeconds(float risk){return Mathf.Lerp(4.2f,2.5f,Mathf.Clamp01(risk));}
        public static float Standoff(float risk){return Mathf.Lerp(5,1.25f,Mathf.Clamp01(risk));}
        public static float ExploreRadius(float risk){return Mathf.Lerp(2.8f,7.5f,Mathf.Clamp01(risk));}
        public static float ExposureRate(float risk,float humanDistance,float threat,bool hostile,bool covered)
        {
            float human=Mathf.Clamp01((6-humanDistance)/6);
            return (human*.06f+(hostile?threat*.016f:0))*Mathf.Lerp(.25f,2,Mathf.Clamp01(risk))*(covered?.55f:1);
        }
        public static bool Retreat(BirdState b){return b.energy<.18f||b.exposure>.82f&&b.risk<.7f;}
    }
    public partial class PigeonGame
    {
        public SeagullStory story=new SeagullStory();
        [System.NonSerialized] public CampaignDirector campaign;
        public bool opsOpen;
        public int foodSpentToday,ReportSales;
        public Vector3 SectorPoint(int sector){return zones[Mathf.Clamp(sector,0,2)];}
        public void RescueFromStory(){Rescue();}
        public void OpenOperations(){opsOpen=true;}
        public void FocusOperation()
        {
            if(campaign==null)return;var b=birds[selected];b.focus=campaign.Focus+Vector3.up*1.3f;b.inspectionSeconds=12;
            b.camera.transform.LookAt(b.focus);opsOpen=false;
        }
    }
}
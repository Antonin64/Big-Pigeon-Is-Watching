using System;
using UnityEngine;
namespace BigPigeon
{
    [Serializable] public sealed class AgencyOptions
    {
        public int language, cameraMode, feedWidth=960, defaultSpeed=1, daySeconds=240;
        public float master=.8f, effects=.65f, ambience=.35f, music=.3f, fieldOfView=65, cameraDistance=7.2f;
        public bool scanlines=true, markers=true, detailedActions=true, reduceMotion, tutorial=true;
    }
    public static class PigeonOptions
    {
        public const string Key="BigPigeon.Options.v2";
        public static string ActiveKey
        {
            get {
#if UNITY_EDITOR
                if(PigeonGame.ValidationMode)return "BigPigeon.EditorTests.Options.v0.6";
#endif
                return Key;
            }
        }
        public static AgencyOptions Current=new AgencyOptions();
        public static void Load()
        {
            try { Current=PlayerPrefs.HasKey(ActiveKey)?JsonUtility.FromJson<AgencyOptions>(PlayerPrefs.GetString(ActiveKey)):new AgencyOptions(); }
            catch { Current=new AgencyOptions(); }
            if(Current==null)Current=new AgencyOptions();
            Current.language=Mathf.Clamp(Current.language,0,2);Current.cameraMode=Mathf.Clamp(Current.cameraMode,0,1);
            if(PlayerPrefs.HasKey(ActiveKey)&&!PlayerPrefs.GetString(ActiveKey).Contains("\"music\""))Current.music=.3f;
            Current.music=Mathf.Clamp01(Current.music);Current.master=Mathf.Clamp01(Current.master);Current.effects=Mathf.Clamp01(Current.effects);Current.ambience=Mathf.Clamp01(Current.ambience);
            Current.fieldOfView=Mathf.Clamp(Current.fieldOfView,55,85);Current.cameraDistance=Mathf.Clamp(Current.cameraDistance,5,11);
            if(Current.feedWidth!=640&&Current.feedWidth!=960&&Current.feedWidth!=1280)Current.feedWidth=960;
            if(Current.daySeconds!=240&&Current.daySeconds!=300&&Current.daySeconds!=420)Current.daySeconds=240;
            if(Current.defaultSpeed!=1&&Current.defaultSpeed!=2&&Current.defaultSpeed!=4)Current.defaultSpeed=1;
        }
        public static void Save(){PlayerPrefs.SetString(ActiveKey,JsonUtility.ToJson(Current));PlayerPrefs.Save();}
        public static void Reset(){Current=new AgencyOptions();Save();if(PigeonGame.Instance!=null)PigeonGame.Instance.ApplyOptions();}
        public static void Language(int index){Current.language=Mathf.Clamp(index,0,2);Save();if(PigeonGame.Instance!=null)PigeonGame.Instance.RefreshWorldLanguage();}
    }
}




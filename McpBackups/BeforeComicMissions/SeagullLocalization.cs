using System;
using UnityEngine;
namespace BigPigeon
{
    [Serializable] public class CampaignTextRow {public string key;public string[] text;}
    [Serializable] public class CampaignTextFile {public CampaignTextRow[] entries;}
    public static partial class L
    {
        static L()
        {
            var file=Resources.Load<TextAsset>("SeagullCampaignText");
            if(file==null)return;
            var data=JsonUtility.FromJson<CampaignTextFile>(file.text);
            foreach(var row in data.entries)if(row.text!=null&&row.text.Length==3)catalog[row.key]=row.text;
        }
    }
}

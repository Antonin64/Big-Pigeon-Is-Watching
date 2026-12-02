using UnityEngine;
namespace BigPigeon
{
    public class PigeonSound : MonoBehaviour
    {
        static PigeonSound instance;
        AudioSource speaker,ambience;AudioClip tick,coo;public static bool muted {get{return PigeonOptions.Current.master<=0;}}
        void Awake()
        {
            instance=this;speaker=gameObject.AddComponent<AudioSource>();speaker.volume=.16f;
            tick=Tone(740,.065f,false);coo=Tone(240,.38f,true);
            ambience=gameObject.AddComponent<AudioSource>();ambience.loop=true;ambience.volume=.035f;
            int rate=22050;var clip=AudioClip.Create("Bunker hum",rate*8,1,rate,false);var data=new float[rate*8];
            var rng=new System.Random(18);float brown=0;
            for(int i=0;i<data.Length;i++){float t=i/(float)rate;brown=.99f*brown+.01f*((float)rng.NextDouble()*2-1);data[i]=.35f*Mathf.Sin(t*Mathf.PI*2*55)+.15f*Mathf.Sin(t*Mathf.PI*2*110)+brown*2;}
            clip.SetData(data,0);ambience.clip=clip;ambience.Play();
        }
        AudioClip Tone(float hz,float duration,bool bird)
        {
            int rate=22050;var clip=AudioClip.Create(bird?"Pigeon coo":"Terminal",Mathf.CeilToInt(rate*duration),1,rate,false);var data=new float[clip.samples];
            for(int i=0;i<data.Length;i++){float t=i/(float)rate;float env=Mathf.Sin(Mathf.PI*i/(float)data.Length);data[i]=Mathf.Sin(2*Mathf.PI*(hz*t+(bird?6*Mathf.Sin(t*17):0)))*env*.5f;}
            clip.SetData(data,0);return clip;
        }
        public static void Click(){if(instance!=null&&!muted)instance.speaker.PlayOneShot(instance.tick);}
        public static void Coo(){if(instance!=null&&!muted)instance.speaker.PlayOneShot(instance.coo);}
        public static void Toggle(){PigeonOptions.Current.master=muted?.8f:0;PigeonOptions.Save();}
        void Update(){var o=PigeonOptions.Current;AudioListener.volume=o.master;if(speaker!=null)speaker.volume=o.effects*.22f;if(ambience!=null)ambience.volume=o.ambience*.1f;}
        void OnDestroy(){if(tick!=null)Destroy(tick);if(coo!=null)Destroy(coo);if(ambience!=null&&ambience.clip!=null)Destroy(ambience.clip);instance=null;}
    }
}

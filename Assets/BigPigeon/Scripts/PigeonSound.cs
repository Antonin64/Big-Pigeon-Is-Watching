using UnityEngine;
namespace BigPigeon
{
    public partial class PigeonSound : MonoBehaviour
    {
        static PigeonSound instance;
        AudioSource ui,ambience,alert;readonly AudioSource[] voices=new AudioSource[2];
        AudioClip tick,fallback,shot;AudioClip[] eating,coos;AudioClip distress,thud,laugh;AudioClip[] reactions;
        float nextCoo,nextAlert;int lastCoo=-1,lastEat=-1,lastReaction=-1;
        bool pausedVoices;
        public static bool AlertPlaying {get{return instance!=null&&instance.alert!=null&&instance.alert.isPlaying;}}
        public static int ReactionVariants {get{return instance==null||instance.reactions==null?0:instance.reactions.Length;}}
        public static bool muted {get{return PigeonOptions.Current.master<=0;}}
        public static int EatingVariants {get{return instance==null||instance.eating==null?0:instance.eating.Length;}}
        public static int CooVariants {get{return instance==null||instance.coos==null?0:instance.coos.Length;}}
        public static bool HasAlert {get{return instance!=null&&instance.distress!=null;}}
        public static int PlayingVoices {get{if(instance==null)return 0;int n=0;foreach(var s in instance.voices)if(s!=null&&s.isPlaying)n++;return n;}}
        void Awake()
        {
            instance=this;ui=gameObject.AddComponent<AudioSource>();ui.playOnAwake=false;
            for(int i=0;i<voices.Length;i++){voices[i]=gameObject.AddComponent<AudioSource>();voices[i].playOnAwake=false;voices[i].spatialBlend=0;}
            alert=gameObject.AddComponent<AudioSource>();alert.playOnAwake=false;alert.priority=32;
            tick=Clack();fallback=Tone(240,.38f,true);
            shot=AudioClip.Create("Cartoon shot",3308,1,22050,false);var crack=new float[3308];var noise=new System.Random(62);
            for(int i=0;i<crack.Length;i++)crack[i]=((float)noise.NextDouble()*2-1)*Mathf.Exp(-i/330f)*.6f;shot.SetData(crack,0);
            eating=Resources.LoadAll<AudioClip>("PigeonAudio/Eating");
            coos=Resources.LoadAll<AudioClip>("PigeonAudio/Coo");
            distress=Resources.Load<AudioClip>("PigeonAudio/OUINOUINOUIN");
            thud=Resources.Load<AudioClip>("PigeonAudio/SFX/Thud");laugh=Resources.Load<AudioClip>("PigeonAudio/SFX/Laugh");
            reactions=new[]{distress,Resources.Load<AudioClip>("PigeonAudio/SFX/Fah"),Resources.Load<AudioClip>("PigeonAudio/SFX/Scream"),Resources.Load<AudioClip>("PigeonAudio/SFX/NoWay")};
            if(GetComponent<PigeonMusic>()==null)gameObject.AddComponent<PigeonMusic>();
            ambience=gameObject.AddComponent<AudioSource>();ambience.loop=true;ambience.playOnAwake=false;
            int rate=22050;var clip=AudioClip.Create("Bunker hum",rate*8,1,rate,false);var data=new float[rate*8];
            var rng=new System.Random(18);float brown=0;
            for(int i=0;i<data.Length;i++){float t=i/(float)rate;brown=.99f*brown+.01f*((float)rng.NextDouble()*2-1);data[i]=.35f*Mathf.Sin(t*Mathf.PI*2*55)+.15f*Mathf.Sin(t*Mathf.PI*2*110)+brown*2;}
            clip.SetData(data,0);ambience.clip=clip;ApplyVolumes();ambience.Play();nextCoo=Time.unscaledTime+9;
        }
        AudioClip Tone(float hz,float duration,bool bird)
        {
            int rate=22050;var clip=AudioClip.Create(bird?"Pigeon fallback":"Terminal",Mathf.CeilToInt(rate*duration),1,rate,false);var data=new float[clip.samples];
            for(int i=0;i<data.Length;i++){float t=i/(float)rate;data[i]=Mathf.Sin(2*Mathf.PI*(hz*t+(bird?6*Mathf.Sin(t*17):0)))*Mathf.Sin(Mathf.PI*i/(float)data.Length)*.5f;}
            clip.SetData(data,0);return clip;
        }
        // Typebar hitting the platen: a sharp tap, a low thump, and the return tick.
        AudioClip Clack()
        {
            int rate=22050;var clip=AudioClip.Create("Typewriter key",rate/9,1,rate,false);var data=new float[clip.samples];var rng=new System.Random(47);
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,late=Mathf.Max(0,t-.045f),grit=(float)rng.NextDouble()*2-1;
                data[i]=grit*Mathf.Exp(-t*420)*.9f+Mathf.Sin(t*Mathf.PI*2*170)*Mathf.Exp(-t*70)*.5f+(t>.045f?grit*Mathf.Exp(-late*600)*.35f:0);
            }
            clip.SetData(data,0);return clip;
        }
        static bool Audible {get{return !muted&&PigeonOptions.Current.effects>0;}}
        AudioClip Variant(AudioClip[] clips,ref int previous)
        {
            if(clips==null||clips.Length==0)return fallback;
            int pick=Random.Range(0,clips.Length);
            if(clips.Length>1&&pick==previous)pick=(pick+1+Random.Range(0,clips.Length-1))%clips.Length;
            previous=pick;return clips[pick];
        }
        void Voice(AudioClip clip,float gain)
        {
            if(!Audible||clip==null||pausedVoices)return;ApplyVolumes();
            foreach(var source in voices)if(!source.isPlaying){source.clip=clip;source.volume=PigeonOptions.Current.effects*gain;source.pitch=1;source.Play();return;}
        }
        public static void Click(){if(instance!=null&&Audible){instance.ApplyVolumes();instance.ui.PlayOneShot(instance.tick);}}
        public static void Coo(){if(instance!=null&&Audible)instance.Voice(instance.Variant(instance.coos,ref instance.lastCoo),.55f);}
        public static void Line(){if(instance!=null&&Audible){instance.ApplyVolumes();instance.ui.PlayOneShot(instance.tick);instance.ui.PlayOneShot(instance.Variant(instance.coos,ref instance.lastCoo));}}
        public static void Eat(){if(instance!=null&&Audible)instance.Voice(instance.Variant(instance.eating,ref instance.lastEat),.48f);}
        public static void Alert()
        {
            if(instance==null||!Audible||Time.unscaledTime<instance.nextAlert)return;
            instance.nextAlert=Time.unscaledTime+4;instance.ApplyVolumes();
            foreach(var voice in instance.voices)voice.Stop();
            if(instance.thud!=null)instance.ui.PlayOneShot(instance.thud,.45f);
            instance.alert.PlayOneShot(instance.Variant(instance.reactions,ref instance.lastReaction),.65f);
        }
        public static void Impact(){if(instance!=null&&Audible&&instance.thud!=null){instance.ApplyVolumes();instance.ui.PlayOneShot(instance.thud,.4f);}}
        public static void Shot(){if(instance!=null&&Audible&&instance.shot!=null){instance.ApplyVolumes();instance.ui.PlayOneShot(instance.shot,.7f);}}
        public static void Mistake(){if(instance!=null&&Audible&&instance.thud!=null){instance.ApplyVolumes();instance.ui.PlayOneShot(instance.thud,.65f);}}
        public static void Success(){if(instance!=null&&Audible&&instance.laugh!=null&&!AlertPlaying){instance.ApplyVolumes();instance.alert.PlayOneShot(instance.laugh,.38f);}}
        public static void Toggle(){PigeonOptions.Current.master=muted?.8f:0;PigeonOptions.Save();}
        void ApplyVolumes()
        {
            var o=PigeonOptions.Current;AudioListener.volume=o.master;
            if(ui!=null)ui.volume=o.effects*.22f;if(alert!=null)alert.volume=o.effects;
            if(ambience!=null)ambience.volume=o.ambience*.1f;
        }
        void Update()
        {
            ApplyVolumes();var game=PigeonGame.Instance;
            if(game==null||game.mainMenu||game.briefing)
            {
                foreach(var source in voices)source.Stop();alert.Stop();pausedVoices=false;nextCoo=Time.unscaledTime+6;return;
            }
            if(game.report){foreach(var source in voices)source.Stop();if(pausedVoices)alert.UnPause();pausedVoices=false;nextCoo=Time.unscaledTime+6;return;}
            bool suspend=game.InputBlocked||!game.running;
            if(suspend!=pausedVoices)
            {
                pausedVoices=suspend;
                foreach(var source in voices){if(suspend)source.Pause();else source.UnPause();}
                if(suspend)alert.Pause();else alert.UnPause();
            }
            if(suspend){nextCoo=Time.unscaledTime+6;return;}
            if(Time.unscaledTime>=nextCoo){Coo();nextCoo=Time.unscaledTime+Random.Range(8,14);}
        }
        void OnDestroy()
        {
            if(shot!=null)Destroy(shot);if(tick!=null)Destroy(tick);if(fallback!=null)Destroy(fallback);
            if(ambience!=null&&ambience.clip!=null)Destroy(ambience.clip);ReleaseDesk();if(instance==this)instance=null;
        }
    }
}

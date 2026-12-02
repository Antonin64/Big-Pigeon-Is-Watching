using UnityEngine;
namespace BigPigeon
{
    public sealed class PigeonMusic : MonoBehaviour
    {
        static PigeonMusic instance;
        static readonly string[] names={"Ambient","WaitingRoom","Cafe","Lounge","Lofi","Evening"};
        readonly AudioClip[] clips=new AudioClip[6];readonly AudioSource[] channels=new AudioSource[2];
        int current=-1,channel;string context="";float fade=1,started;
        public static int TrackCount {get{if(instance==null)return 0;int n=0;foreach(var c in instance.clips)if(c!=null)n++;return n;}}
        public static string CurrentTitle {get{return instance==null||instance.current<0?L.T("music.none"):L.T("music.track."+names[instance.current]);}}
        public static float CurrentVolume {get{return instance==null?0:instance.channels[instance.channel].volume;}}
        void Awake()
        {
            instance=this;
            for(int i=0;i<2;i++){channels[i]=gameObject.AddComponent<AudioSource>();channels[i].playOnAwake=false;channels[i].priority=192;channels[i].spatialBlend=0;}
            for(int i=0;i<names.Length;i++)clips[i]=Resources.Load<AudioClip>("PigeonAudio/Music/"+names[i]);
        }
        void Select(int index,bool loop)
        {
            if(index<0||index>=clips.Length||clips[index]==null)return;
            int incoming=1-channel;channels[incoming].Stop();channels[incoming].clip=clips[index];channels[incoming].loop=loop;channels[incoming].volume=0;channels[incoming].Play();
            channel=incoming;current=index;fade=0;started=Time.unscaledTime;
        }
        public static void Next()
        {
            if(instance==null)return;
            instance.Select((instance.current+1)%names.Length,true);
        }
        void Update()
        {
            var game=PigeonGame.Instance;string state=game==null||game.mainMenu?"menu":game.briefing?"brief":game.report?"report":"day"+game.day;
            if(state!=context)
            {
                context=state;
                int pick=state=="menu"?0:state=="brief"?1:state=="report"?5:2+(game.day-1)%4;
                Select(pick,!state.StartsWith("day"));
            }
            if(current<0)return;
            if(fade>=1&&!channels[channel].isPlaying&&Time.unscaledTime-started>2)Select(current<2?current:2+(current-1)%4,!state.StartsWith("day"));
            fade=Mathf.Min(1,fade+Time.unscaledDeltaTime/1.8f);
            float gain=PigeonOptions.Current.music*.5f;
            if(game!=null&&game.paused)gain*=.65f;
            if(PigeonSound.AlertPlaying)gain*=.6f;
            channels[channel].volume=gain*fade;channels[1-channel].volume=gain*(1-fade);
            if(fade>=1&&channels[1-channel].isPlaying)channels[1-channel].Stop();
        }
        void OnDestroy(){if(instance==this)instance=null;}
    }
}


using UnityEngine;
using UnityEngine.SceneManagement;
namespace Aterna.Audio
{
    // Quiet regional texture, mixed independently from music and combat cues.
    public sealed class RegionalAmbience:MonoBehaviour
    {
        static RegionalAmbience instance;AudioSource[] voices;int current;float mix=1;bool paused;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Init(){if(!instance)new GameObject("Regional ambience").AddComponent<RegionalAmbience>();}
        void Awake(){if(instance&&instance!=this){Destroy(gameObject);return;}instance=this;DontDestroyOnLoad(gameObject);voices=new AudioSource[2];for(int i=0;i<2;i++){voices[i]=gameObject.AddComponent<AudioSource>();voices[i].loop=true;voices[i].playOnAwake=false;voices[i].spatialBlend=0;voices[i].volume=0;voices[i].priority=180;}SceneManager.sceneLoaded+=Loaded;}
        void Loaded(Scene scene,LoadSceneMode mode){string region=scene.name=="Batava"?"CopperWater":scene.name=="Arama"||scene.name=="Traning"?"ForestAir":null;var clip=region==null?null:Resources.Load<AudioClip>("Audio/Ambience/"+region);if(voices[current].clip==clip)return;current=1-current;voices[current].Stop();voices[current].clip=clip;voices[current].volume=0;if(clip)voices[current].Play();mix=0;paused=false;}
        void Update(){bool stop=Time.timeScale<=0;if(stop!=paused){paused=stop;foreach(var voice in voices){if(stop)voice.Pause();else voice.UnPause();}}mix=Mathf.Min(1,mix+Time.unscaledDeltaTime);float gain=.11f;if(AternaAudio.Instance&&AternaAudio.Instance.Bank&&AternaAudio.Instance.Bank.bossMusic&&AternaAudio.Instance.MusicName==AternaAudio.Instance.Bank.bossMusic.name)gain=.045f;voices[current].volume=mix*gain;voices[1-current].volume=(1-mix)*gain;if(mix==1)voices[1-current].Stop();}
        void OnDestroy(){if(instance==this){SceneManager.sceneLoaded-=Loaded;instance=null;}}
    }
}

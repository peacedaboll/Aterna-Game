using UnityEngine;
[DefaultExecutionOrder(1000)]
public sealed class EncounterCameraShake:MonoBehaviour
{
    float until,strength;Vector3 previousOffset;
    public static void Play(float seconds,float amount){if(!Camera.main)return;var shake=Camera.main.GetComponent<EncounterCameraShake>();if(!shake)shake=Camera.main.gameObject.AddComponent<EncounterCameraShake>();shake.until=Time.time+seconds;shake.strength=amount;}
    void Update(){transform.position-=previousOffset;previousOffset=Vector3.zero;}
    void LateUpdate(){if(Time.time>=until||Time.timeScale<=0)return;previousOffset=new Vector3(Mathf.Sin(Time.time*87),Mathf.Cos(Time.time*71))*strength;transform.position+=previousOffset;}
    void OnDisable(){transform.position-=previousOffset;previousOffset=Vector3.zero;}
}

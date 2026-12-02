using UnityEngine;
using Aterna.Arama;
namespace Aterna.Batava
{
 public sealed class PressureCircuit:MonoBehaviour
 {
    public SpriteRenderer[] gauges;public Sprite lowGauge,highGauge;public GameObject rewardGate;public bool[] Cells{get;private set;}=new bool[3];
    void Start(){if(BatavaProgress.Current.sluiceSolved)for(int i=0;i<3;i++)Cells[i]=true;Refresh();}
    public bool Turn(int id){if(id<0||id>2||BatavaProgress.Current.sluiceSolved)return false;Cells[id]=!Cells[id];if(id<2)Cells[id+1]=!Cells[id+1];bool solved=Cells[0]&&Cells[1]&&Cells[2];if(solved){BatavaProgress.Current.sluiceSolved=true;BatavaProgress.Save();AramaProgress.AwardExperience("batava.pressure-circuit",25);FindObjectOfType<PlayerHUD>()?.ShowNotification(BatavaProgress.Text("Давление выровнено","Pressure balanced"));}Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);Refresh();return true;}
    void Refresh(){for(int i=0;i<gauges.Length;i++){if(lowGauge&&highGauge){gauges[i].sprite=Cells[i]?highGauge:lowGauge;gauges[i].color=Color.white;}else gauges[i].color=Cells[i]?new Color(.3f,.9f,.7f):new Color(.8f,.3f,.2f);}if(rewardGate)rewardGate.SetActive(!BatavaProgress.Current.sluiceSolved);}
 }
}

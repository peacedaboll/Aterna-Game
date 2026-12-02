using UnityEngine;
using TMPro;
namespace Aterna.Batava
{
 public sealed class PressureLever:MonoBehaviour
 {
    public int id;public PressureCircuit circuit;public TMP_Text hint;
    void Update(){var p=BatavaWorld.Player;bool near=p&&Vector2.Distance(p.transform.position,transform.position+Vector3.up)<2;if(hint){hint.gameObject.SetActive(near&&!BatavaProgress.Current.sluiceSolved&&Time.timeScale>0);hint.text=BatavaProgress.Text("E · клапан","E · valve");}}
 }
}


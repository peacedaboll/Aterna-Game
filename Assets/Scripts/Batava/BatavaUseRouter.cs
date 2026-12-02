using System;
using UnityEngine;
namespace Aterna.Batava
{
 public static class BatavaUseRouter
 {
    // Resolve E once, by proximity, so talking cannot also rest or turn a valve.
    public static void Use(GameObject player){if(!player||Time.timeScale<=0||player.GetComponent<Health>().IsDead||player.GetComponent<PlayerController>().IsControlLocked||player.GetComponent<PlayerAbilities>().IsBusy)return;float best=3.2f;Action selected=null;foreach(var item in UnityEngine.Object.FindObjectsOfType<BatavaInteraction>()){if(!item.Available)continue;float d=Vector2.Distance(player.transform.position,item.transform.position);if(d<best){best=d;selected=()=>item.Use(player);}}foreach(var npc in UnityEngine.Object.FindObjectsOfType<BatavaCitizen>()){float d=Vector2.Distance(player.transform.position,npc.transform.position+Vector3.up);if(d<best&&d<2.8f){best=d;selected=npc.Talk;}}foreach(var lever in UnityEngine.Object.FindObjectsOfType<PressureLever>()){float d=Vector2.Distance(player.transform.position,lever.transform.position+Vector3.up);if(player.GetComponent<PlayerController>().IsGrounded&&!BatavaProgress.Current.sluiceSolved&&d<best&&d<2){best=d;selected=()=>lever.circuit.Turn(lever.id);}}var annex=UnityEngine.Object.FindObjectOfType<BatavaAnnex>();if(annex){float d=Vector2.Distance(player.transform.position,new Vector2(107,1.3f));if(d<2&&d<best&&BatavaProgress.Current.sluiceSolved){best=d;selected=()=>annex.Enter();}d=Vector2.Distance(player.transform.position,new Vector2(104,-12.67f));if(d<2&&d<best){selected=()=>annex.Leave();}}selected?.Invoke();}
 }
}


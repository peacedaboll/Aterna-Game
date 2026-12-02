using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName="Aterna/Player Animation Set")]
public sealed class PlayerAnimationSet:ScriptableObject
{
    [Serializable] public sealed class Action
    {
        public string name;
        public AnimationClip clip;
        public Sprite[] sprites;
        public bool loop;
        public float duration;
    }
    public RuntimeAnimatorController controller;
    public Material material;
    public Action[] actions;
    Dictionary<string,Action> lookup;
    public Action Get(string id){if(lookup==null){lookup=new Dictionary<string,Action>();foreach(var action in actions)lookup[action.name]=action;}return lookup.TryGetValue(id,out var found)?found:null;}
    void OnValidate(){lookup=null;}
}

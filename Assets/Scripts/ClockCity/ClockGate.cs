using UnityEngine;
public sealed class ClockGate:MonoBehaviour
{
    public enum Rule{Widow,Phase,Shortcut,FinalThrone,Convergence}
    public Rule rule;public int phase=1;public bool surface;
    void Update(){bool open=rule==Rule.Widow?ClockProgress.GateOpen:rule==Rule.Shortcut?ClockProgress.City.dials.Contains("crypt"):rule==Rule.FinalThrone?ClockProgress.Finale.trials.Count==3:rule==Rule.Convergence?ClockProgress.Finale.convergence:ClockProgress.City.phase==phase;foreach(var c in GetComponents<Collider2D>())c.enabled=surface||rule==Rule.Phase?open:!open;foreach(var r in GetComponentsInChildren<SpriteRenderer>())r.enabled=surface||rule==Rule.Phase?open:!open;}
}

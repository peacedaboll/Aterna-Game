using UnityEngine;
// One policy for every player-owned Vesper attack; enemy Vesper keeps his own attacks.
public static class VesperDamage
{
    public enum Kind { Melee, Pact, Blade, Charge, Eclipse }
    public static bool IsBoss(Health target)=>target&&(target.GetComponent<FinalEncounter>()||target.GetComponent<BossArenaSeal>()||target.GetComponent<Aterna.Arama.AramaBoss>()||target.GetComponent<Aterna.Arama.AramaFinalBoss>()||target.GetComponent<Aterna.Batava.BatavaBoss>()||target.GetComponent<Aterna.Batava.SluiceWarden>()||target.GetComponent<VesperEncounter>()||target.GetComponent<ClockBoss>());
    public static float Amount(Health target,float raw,Kind kind)
    {
        if(!IsBoss(target))return raw;
        float cap=kind==Kind.Eclipse?.25f:kind==Kind.Blade?.06f:kind==Kind.Charge?.18f:kind==Kind.Pact?.15f:1;
        var finale=target.GetComponent<FinalEncounter>();return Mathf.Min(raw*(finale?.025f:.06f),(finale?finale.FullHealth:target.MaxHealth)*(finale?Mathf.Min(cap,.08f):cap));
    }
    public static bool Hit(Health target,float raw,Kind kind,Vector2 from){bool hit=target&&(kind==Kind.Melee||kind==Kind.Blade?BossChallengeDefence.Hit(target,Amount(target,raw,kind),kind==Kind.Blade,true,from):target.TryTakeDamageFrom(Amount(target,raw,kind),from));if(hit&&kind==Kind.Melee){var p=GameObject.FindGameObjectWithTag("Player");if(p)p.GetComponent<VesperLegacy>()?.AshHit(target);}return hit;}
}

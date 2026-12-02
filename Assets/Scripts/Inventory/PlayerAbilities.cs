using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aterna.Arama;

[RequireComponent(typeof(Health), typeof(PlayerController), typeof(PlayerEquipment))]
[DefaultExecutionOrder(-20)]
public sealed class PlayerAbilities : MonoBehaviour
{
    public const int MaxFocus = 3;
    public int Focus { get; private set; } = MaxFocus;
    public bool IsBusy { get; private set; }
    public bool HeavyUnlocked => !VesperPlayer.Selected && (CampaignPlayer.HasProgress(gameObject) ? AramaProgress.Has(AramaProgress.CleaveRune) : equipment && equipment.hasGrappleHook);
    public bool IsHealing { get; private set; }
    public float CastStartedAt { get; private set; }
    public bool HealUnlocked => !VesperPlayer.Selected && (CampaignPlayer.HasProgress(gameObject) && AramaProgress.Has(LanternKeeper.Helped) ||
        GetComponent<TrainingStudent>() && GetComponent<TrainingStudent>().healingUnlocked);
    public float HeavyRemaining => Mathf.Max(0, nextHeavy - Time.time);
    public float HealRemaining => Mathf.Max(0, nextHeal - Time.time);
    Health health; PlayerController control; PlayerEquipment equipment; PlayerCombat combat;
    Rigidbody2D body; PlayerGrapple grapple; float nextHeavy, nextHeal, nextFocus;
    Coroutine cast;
    readonly HashSet<string> restedLanterns = new HashSet<string>();

    void Awake()
    {
        health = GetComponent<Health>(); control = GetComponent<PlayerController>();
        equipment = GetComponent<PlayerEquipment>(); combat = GetComponent<PlayerCombat>();
        body = GetComponent<Rigidbody2D>(); grapple = GetComponent<PlayerGrapple>();
    }
    void OnEnable() { if (health) { health.Damaged += Interrupted; health.Died += Cancel; } }
    void OnDisable() { if (health) { health.Damaged -= Interrupted; health.Died -= Cancel; } Cancel(); }
    void Update()
    {
        if(VesperPlayer.Selected)return;
        if (Input.GetKeyDown(KeyCode.R)&&!TryHeavy())Explain(false);
        if (Input.GetKeyDown(KeyCode.Q)&&!TryHeal())Explain(true);
    }
    void Explain(bool healing)
    {
        if(Time.timeScale<=0||!health||health.IsDead||control.IsControlLocked)return;
        string ru,en;
        if(healing?!HealUnlocked:!HeavyUnlocked){ru="Приём ещё не изучен";en="Technique not learned yet";}
        else if(!healing&&AramaSanctuaryZone.Contains(transform.position)){ru="Выйди из тихой рощи, чтобы атаковать";en="Leave the quiet grove to attack";}
        else if(IsBusy||combat&&combat.IsAttacking){ru="Заверши текущее действие";en="Finish your current action";}
        else if(!healing&&!control.IsGrounded){ru="Для размаха нужна опора";en="Cleave requires solid footing";}
        else if((healing?HealRemaining:HeavyRemaining)>0){ru="Приём восстанавливается";en="Technique is recovering";}
        else if(Focus<(healing?2:1)){ru="Недостаточно сосредоточения";en="Not enough focus";}
        else if(healing&&health.CurrentHealth>=health.MaxHealth){ru="Здоровье уже восстановлено";en="Health is already full";}
        else{ru="Сейчас нельзя применить приём";en="Cannot use this technique now";}
        var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick(ru,en));
    }
    bool CanCast() => health && !health.IsDead && !control.IsControlLocked && !IsBusy &&
        Time.timeScale > 0 && (!GetComponent<VesperPlayer>()||!GetComponent<VesperPlayer>().IsEclipsing) && (!GetComponent<Aterna.Batava.BatavaArms>()||!GetComponent<Aterna.Batava.BatavaArms>().Swimming) && (!grapple || !grapple.IsGrappling) && (!combat || !combat.IsAttacking);

    public bool TryHeavy()
    {
        if(AramaSanctuaryZone.BlockAttack(gameObject))return false;
        if (!HeavyUnlocked || !CanCast() || !control.IsGrounded || Focus < 1 || HeavyRemaining > 0) return false;
        if (!equipment.TryEquip(PlayerEquipment.EquippedItem.Sword, true)) return false;
        Focus--; nextHeavy = Time.time + 3;
        cast = StartCoroutine(Cast(false)); return true;
    }
    public bool TryHeal()
    {
        if (!HealUnlocked || !CanCast() || Focus < 2 || HealRemaining > 0 || health.CurrentHealth >= health.MaxHealth) return false;
        Focus -= 2; nextHeal = Time.time + 12;
        cast = StartCoroutine(Cast(true)); return true;
    }
    IEnumerator Cast(bool healing)
    {
        bool spear=!healing&&GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld;
        IsBusy = true;
        IsHealing=healing;CastStartedAt=Time.time;
        body.velocity = new Vector2(0, body.velocity.y);
        var animator = GetComponent<Animator>();
        if (!healing && animator) animator.SetTrigger("Attack");
        PlayerAbilityEffect.Spawn(transform, healing);
        yield return new WaitForSeconds(healing ? .6f : .25f);
        if (!health.IsDead && !control.IsControlLocked)
        {
            if (healing) health.Heal(VesperPlayer.Selected?25:GetComponent<AramaMastery>()&&AramaProgress.MasteryLevel>=3?3:2);
            else
            {
                float side = transform.localScale.x < 0 ? -1 : 1;
                Vector2 center = (Vector2)transform.position + new Vector2(side * 1.5f, 0);
                var hitTargets = new HashSet<Health>();
                foreach (var shape in Physics2D.OverlapBoxAll(center, new Vector2(2.6f, 2.4f), 0))
                {
                    var bramble=shape.GetComponentInParent<TechniqueBramble>();if(bramble){bramble.Break();continue;}
                    var target = shape.GetComponentInParent<Health>();
                    if (!target || target == health || !hitTargets.Add(target) ||
                        !CombatVisibility.Clear(transform.position, shape.bounds.center)) continue;
                    target.TryTakeDamage(combat ? combat.Damage * 1.5f : 45);
                }
                Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.BossStrike, transform.position);
            }
        }
        yield return new WaitForSeconds(spear?.4f:.2f);
        IsBusy = false; IsHealing=false; cast = null;
    }
    public void EarnFocus(Health target)
    {
        if (!target || Time.time < nextFocus || !(target.GetComponent<ClockEnemy>() || target.GetComponent<ClockBoss>() || target.GetComponent<AramaEnemy>() || target.GetComponent<EnemyAI>() ||
            target.GetComponent<RootGuard>() || target.GetComponent<AramaBoss>() || target.GetComponent<AramaFinalBoss>() || target.GetComponent<Aterna.Batava.BatavaActor>() || target.GetComponent<VesperEncounter>() || target.GetComponent<Aterna.Batava.SluiceWarden>() || target.GetComponent<Aterna.Batava.BatavaBoss>())) return;
        Focus = Mathf.Min(MaxFocus, Focus + 1); nextFocus = Time.time + .45f;
    }
    public void RestAtLantern(string id)
    {
        if (restedLanterns.Add(id)) Focus = MaxFocus;
    }
    public bool TrySpendFocus(int amount){if(amount<0||!CanCast()||Focus<amount)return false;Focus-=amount;return true;}
    public void RefillFocus() { Focus=MaxFocus; }
    public void EarnRelicFocus(){Focus=Mathf.Min(MaxFocus,Focus+1);}
    float nextVolley;public float VolleyRemaining=>Mathf.Max(0,nextVolley-Time.time);
    public bool TryVolley(){if(VesperPlayer.Selected||!AramaProgress.Has(RelicTechnique.Ink)||!CanCast()||Focus<1||Time.time<nextVolley)return false;if(!equipment.TryEquip(PlayerEquipment.EquippedItem.Sword,true))return false;Focus--;nextVolley=Time.time+6;cast=StartCoroutine(Volley());return true;}
    IEnumerator Volley(){IsBusy=true;IsHealing=false;CastStartedAt=Time.time;PlayerAbilityEffect.Spawn(transform,false);yield return new WaitForSeconds(.2f);if(!health.IsDead&&!control.IsControlLocked){float side=transform.localScale.x<0?-1:1;foreach(float angle in new[]{-12f,0,12f}){var seed=new GameObject("Relic thorn fan");seed.transform.position=transform.position+Vector3.right*side;seed.AddComponent<ThornSeed>().Launch(Quaternion.Euler(0,0,angle)*(Vector2.right*side),GetComponent<Collider2D>());}Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.ThornFire);}IsBusy=false;cast=null;}
    void Interrupted(float damage) { Cancel(); }
    void Cancel() { if (cast != null) StopCoroutine(cast); cast = null; IsBusy = false; IsHealing=false; }
}

public static class CombatVisibility
{
    public static bool Clear(Vector2 from, Vector2 to)
    {
        foreach (var hit in Physics2D.LinecastAll(from, to, 1 << 3))
            if (hit.collider && !hit.collider.isTrigger && !hit.collider.usedByEffector) return false;
        return true;
    }
}




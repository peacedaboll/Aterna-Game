using UnityEngine;
using TMPro;
using Aterna.Arama;
public sealed class VesperInventoryStats:MonoBehaviour
{
    TMP_Text[] values=new TMP_Text[6];TMP_Text note;
    void Awake()
    {
        for(int i=0;i<6;i++){
            var card=AternaUIStyle.Box(transform,"Statistic "+i,new Vector2(i%2==0?-132:132,46-i/2*69),new Vector2(253,61),new Color(.06f,.055f,.095f));
            values[i]=AternaUIStyle.Label(card.transform,"Value",Vector2.zero,new Vector2(240,58),20,null);
        }
        note=AternaUIStyle.Label(transform,"Combat rule",new Vector2(0,-162),new Vector2(520,65),19,null);
    }
    public void Show(InventoryCatalog.Entry entry,GameObject actor)
    {
        var v=actor.GetComponent<VesperPlayer>();var h=actor.GetComponent<Health>();var d=actor.GetComponent<PlayerDefence>();
        bool weapon=entry.id=="sword",sickle=entry.id==VesperLegacy.Sickle,thread=entry.id==VesperLegacy.Thread;var legacy=actor.GetComponent<VesperLegacy>();
        float price=sickle?12:thread?15:entry.id=="vesper-pact"?45:entry.id=="vesper-blades"?25:entry.id=="vesper-phase"?15:entry.id=="vesper-eclipse"?60:entry.id=="vesper-chain"?10:20;
        float cooldown=sickle?1.25f:thread?7:entry.id=="vesper-pact"?9:entry.id=="vesper-blades"?4:entry.id=="vesper-phase"?(AramaProgress.Has(RelicTechnique.CopperArm)?.8f:1.5f):entry.id=="vesper-eclipse"?10:entry.id=="vesper-chain"?.8f:6;
        float damage=sickle?600:thread?0:entry.id=="vesper-pact"?700:entry.id=="vesper-blades"?900:entry.id=="vesper-phase"?1400:entry.id=="vesper-eclipse"?3000:entry.id=="vesper-chain"?0:450;
        float remaining=sickle&&legacy?legacy.WeaponRemaining:thread&&legacy?legacy.StepRemaining:entry.id=="vesper-pact"?v.PactRemaining:entry.id=="vesper-blades"?v.BladesRemaining:entry.id=="vesper-phase"?v.PhaseRemaining:entry.id=="vesper-eclipse"?v.EclipseRemaining:entry.id==RelicTechnique.Ink?v.RiftRemaining:0;
        string L(string ru,string en)=>RootwaysText.Pick(ru,en);
        values[0].text=L("ЗДОРОВЬЕ","HEALTH")+"\n"+h.CurrentHealth.ToString("0.#")+" / "+h.MaxHealth;
        values[1].text=L("НАТИСК","ONSLAUGHT")+"\n"+v.Power.ToString("0")+" / 100";
        values[2].text=weapon?L("КОМБО","COMBO")+"\n420 / 650 / "+(AramaProgress.Has(RelicTechnique.Edge)?1320:1100):L("УРОН","DAMAGE")+"\n"+damage+(entry.id=="vesper-blades"?" × "+(AramaProgress.Has(RelicTechnique.ThornArm)?4:3):"");
        values[3].text=weapon?L("СТОЙКОСТЬ","GUARD")+"\n"+d.Guard.ToString("0.0")+" / 3":L("ЦЕНА","COST")+"\n"+price+L(" натиска"," onslaught");
        values[4].text=weapon?L("ВОССТАНОВЛЕНИЕ","REGENERATION")+"\n+3 / "+L("с","s"):L("ПЕРЕЗАРЯДКА","COOLDOWN")+"\n"+cooldown.ToString("0.##")+L(" с"," s");
        values[5].text=weapon?L("ПОПАДАНИЕ ГЛЕФОЙ","GLAIVE HIT")+"\n+6 "+L("натиска","onslaught"):L("ГОТОВНОСТЬ","READINESS")+"\n"+(remaining>0?remaining.ToString("0.0")+L(" с"," s"):v.Power>=price?L("Готово","Ready"):L("Мало натиска","Low onslaught"));
        note.text=sickle?L("ЛКМ: бросок и возврат. Каждое попадание считается отдельно.","LMB: outward and return throw. Each pass hits separately."):thread?L("V: вернуться по следу. Стены останавливают шаг.","V: retrace your step. Walls stop the return."):weapon?L("Финал: урон ×0,025. Боссы: ×0,06.","Finale: damage ×0.025. Bosses: ×0.06."):entry.id=="vesper-chain"?L("2: цепь к опоре. Стены останавливают скачок.","2: chain to anchor. Walls stop the leap."):entry.id=="vesper-pact"?L("Q: попадание возвращает 25 HP.","Q: a hit restores 25 HP."):entry.id=="vesper-blades"?L("R: веер серпов. Каждый бьёт отдельно.","R: crescent fan. Each blade hits separately."):entry.id=="vesper-phase"?L("Ctrl: удар рывком. Стены останавливают.","Ctrl: charging strike. Stops at walls."):entry.id=="vesper-eclipse"?L("F: область радиусом 6. Урон прерывает подготовку.","F: radius 6. Taking damage interrupts the cast."):L("Z: разлом перед собой.","Z: rift ahead.");
    }
}

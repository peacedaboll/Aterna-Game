using UnityEngine;
using TMPro;
namespace Aterna.Batava
{
    public sealed class BatavaInteraction:MonoBehaviour
    {
        public enum Kind{Lantern,Bell,Valve,Spear,Keeper,Exit,Hook}
        public Kind kind;public int id;public TMP_Text hint;public Vector3 spawn;
        LanternRest rest;
        void Start(){if(kind==Kind.Bell)gameObject.AddComponent<BatavaPumpMotion>();if(kind!=Kind.Lantern)return;rest=gameObject.AddComponent<LanternRest>();rest.RestCompleted+=SaveRest;}
        void SaveRest(){var world=FindObjectOfType<BatavaWorld>();BatavaProgress.Current.checkpoint=id;BatavaProgress.Save();if(world)world.SetSpawn(spawn);}
        void OnDestroy(){if(rest)rest.RestCompleted-=SaveRest;}
        public bool Available=>kind==Kind.Bell?!BatavaProgress.Bell(id):kind==Kind.Hook?!Aterna.Arama.AramaProgress.Has(Aterna.Arama.AramaProgress.Hook):kind==Kind.Spear?!BatavaProgress.Current.spear:kind==Kind.Valve?!BatavaProgress.Current.valve:true;
        public string Prompt=>kind==Kind.Hook?(Aterna.Arama.AramaProgress.Has(Aterna.Arama.AramaProgress.Hook)?BatavaProgress.Text("Крюк найден","Hook claimed"):BatavaProgress.Text("E · взять крюк","E · take hook")):kind==Kind.Lantern?BatavaProgress.Text("E · отдых и сохранение","E · rest and save"):kind==Kind.Bell?BatavaProgress.Bell(id)?BatavaProgress.Text("Насос работает","Pump running"):id==1&&BatavaProgress.Current.ferryman&&!BatavaProgress.Current.valve?BatavaProgress.Text("Нужен клапан · тяжёлое кольцо","Valve required · heavy ring"):id>0&&!BatavaProgress.Current.ferryman?BatavaProgress.Text("Нужен Якорь прилива","Tide Anchor required"):BatavaProgress.Text("E · запустить колокол","E · start pump bell"):kind==Kind.Valve?BatavaProgress.Text("E · клапан якоря","E · anchor valve"):kind==Kind.Spear?BatavaProgress.Current.spear?BatavaProgress.Text("Копьё найдено","Spear claimed"):BatavaProgress.Text("E · медное копьё","E · copper spear"):kind==Kind.Keeper?BatavaProgress.Text("E · поговорить с механиком","E · speak to the mechanic"):BatavaProgress.Text("E · выйти на карту","E · return to map");
        void Update(){bool claimed=kind==Kind.Hook&&Aterna.Arama.AramaProgress.Has(Aterna.Arama.AramaProgress.Hook)||kind==Kind.Spear&&BatavaProgress.Current.spear;if((kind==Kind.Hook||kind==Kind.Spear)&&GetComponent<SpriteRenderer>())GetComponent<SpriteRenderer>().enabled=!claimed;if(hint){var p=BatavaWorld.Player;hint.gameObject.SetActive(!claimed&&p&&Vector2.Distance(p.transform.position,transform.position)<3.5f);hint.text=rest&&rest.IsResting?BatavaProgress.Text("Отдых… стой спокойно","Resting… stay still"):Prompt;}}
        public bool Use(GameObject player)
        {
            var control=player.GetComponent<PlayerController>();var hp=player.GetComponent<Health>();if(Time.timeScale<=0||hp.IsDead||control.IsControlLocked||!control.IsGrounded||Vector2.Distance(player.transform.position,transform.position)>3.2f||player.GetComponent<PlayerAbilities>().IsBusy)return false;
            var world=FindObjectOfType<BatavaWorld>();
            if(kind==Kind.Hook){var gear=player.GetComponent<PlayerEquipment>();if(gear.hasGrappleHook)return false;gear.UnlockGrappleHook();world.Notify(BatavaProgress.Text("Крюк · 2","Hook · 2"));return true;}
            if(kind==Kind.Lantern)return rest&&rest.Rest();
            if(kind==Kind.Bell){if(id==1&&!BatavaProgress.Current.valve){world.Notify(BatavaProgress.Text("Сначала потяни тяжёлое кольцо у башни · крюк (2)","Pull the heavy ring beside the tower first · hook (2)"));return false;}if(!BatavaProgress.Ring(id))return false;world.Notify(BatavaProgress.Text("Насос запущен","Pump started"));}
            if(kind==Kind.Valve){world.Notify(BatavaProgress.Text("2 · крюк к тяжёлому кольцу","2 · hook the heavy ring"));return false;}
            if(kind==Kind.Spear){if(BatavaProgress.Current.spear)return false;BatavaProgress.Current.spear=true;BatavaProgress.Save();world.Notify(BatavaProgress.Text("Медное копьё · 4","Copper spear · 4"));}
            if(kind==Kind.Keeper){if(!Aterna.Arama.AramaProgress.Has(Aterna.Arama.LanternKeeper.Helped)){Aterna.Arama.AramaProgress.Collect(Aterna.Arama.LanternKeeper.Helped);ConversationCard.Show(transform,BatavaProgress.Text("МЕХАНИК","MECHANIC"),BatavaProgress.Text("Лечение изучено · Q\nУдары мечом восстанавливают сосредоточение","Restore learned · Q\nSword hits restore focus"));GetComponent<BatavaMechanicMotion>()?.Talk();return true;}GetComponent<BatavaMechanicMotion>()?.Talk();ConversationCard.Show(transform,BatavaProgress.Text("МЕХАНИК","MECHANIC"),BatavaProgress.Current.abbot?BatavaProgress.Text("Вода стихла. Восточный тоннель выведет тебя из топей.","The water is calm. The eastern tunnel leads out of the marsh."):BatavaProgress.CanFightAbbot?BatavaProgress.Text("Шахта осушена. Аббат ждёт внизу.","The mine is drained. The Abbot waits below."):BatavaProgress.Current.ferryman?BatavaProgress.Text("Якорь вытянет тяжёлое кольцо. Запусти оставшиеся насосы наверху.","The Anchor can pull the heavy ring. Start the remaining pumps above."):BatavaProgress.Bell(0)?BatavaProgress.Text("Первый насос работает. Дальше: переправа Перевозчика.","The first pump is running. The Ferryman guards the crossing ahead."):BatavaProgress.Text("Насосы стоят: шахта затоплена. Первый колокол за резервуаром.","The pumps have stopped. The first bell is beyond the reservoir."));}
            if(kind==Kind.Exit){if(!BatavaProgress.Current.abbot||System.Array.Exists(FindObjectsOfType<BatavaBoss>(),b=>b.abbot&&!b.DeathFinished))return false;BatavaProgress.Current.completed=true;BatavaProgress.Save();UnityEngine.SceneManagement.SceneManager.LoadScene("Map");}
            return true;
        }
    }
}



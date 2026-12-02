using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
namespace Aterna.Batava
{
    public sealed class BatavaLiveMap:MonoBehaviour
    {
        GameObject player;bool mini;int previousZone=-1;RectTransform geography,marker;float refresh;
        Vector2 Point(Vector2 p)=>mini?p*9:new Vector2((p.x-100)*6,p.y*9+50);
        public void Build(GameObject actor,bool small)
        {
            player=actor;mini=small;var go=new GameObject("Surveyed terrain",typeof(RectTransform));go.transform.SetParent(transform,false);geography=go.GetComponent<RectTransform>();
            foreach(var c in FindObjectsOfType<Collider2D>())
            {
                if(c.gameObject.layer!=3||c.isTrigger||c.GetComponent<BossArenaSeal>())continue;
                var b=c.bounds;if(b.size.x>230||b.size.y>15)continue;
                int zone=BatavaMapDiagram.Zone(b.center);
                if(!BatavaProgress.Current.rooms.Contains(zone)&&zone!=BatavaMapDiagram.Zone(player.transform.position))continue;
                AternaUIStyle.Box(geography,"Walkable masonry",Point(b.center),new Vector2(Mathf.Max(3,b.size.x*(mini?9:6)),Mathf.Max(3,b.size.y*9)),new Color(.18f,.42f,.39f));
            }
            foreach(var rest in FindObjectsOfType<BatavaInteraction>())
            {
                int zone=BatavaMapDiagram.Zone(rest.transform.position);if(!BatavaProgress.Current.rooms.Contains(zone))continue;
                if(rest.kind==BatavaInteraction.Kind.Lantern){var light=AternaUIStyle.Box(geography,"Lantern",Point(rest.transform.position)+Vector2.up*13,new Vector2(8,12),AternaUIStyle.Gold);}
            }
            var dot=AternaUIStyle.Box(geography,"Player position",Point(actor.transform.position),new Vector2(13,13),Color.white);marker=dot.rectTransform;
            if(!small)
            {
                AternaUIStyle.Label(transform,"Legend",new Vector2(0,-350),new Vector2(1250,45),21,null).text=BatavaProgress.Text("Белый · вы    Медный · пройденный путь    Золото · фонарь    M / Esc · закрыть","White · you    Copper · travelled path    Gold · lantern    M / Esc · close");
                string[] ru={"Пристань","Насосная","Резервуары","Переправа","Медные башни","Галерея","Шахта","Аббат","Нижний шлюз"};
                string[] en={"Docks","Pump hub","Reservoirs","Crossing","Copper towers","Gallery","Mine","Abbot","Lower sluice"};
                Vector2[] at={new Vector2(5,4),new Vector2(24,4),new Vector2(43,4),new Vector2(70,7),new Vector2(92,12),new Vector2(119,12),new Vector2(140,-12),new Vector2(163,-13),new Vector2(114,-18)};
                for(int i=0;i<at.Length;i++)if(BatavaProgress.Current.rooms.Contains(BatavaMapDiagram.Zone(at[i])))AternaUIStyle.Label(geography,"Place",Point(at[i]),new Vector2(190,35),18,null).text=BatavaProgress.Text(ru[i],en[i]);
            }
        }
        void RefreshTerrain()
        {
            foreach(Transform child in geography)if(child.name=="Walkable masonry"){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            foreach(var c in FindObjectsOfType<Collider2D>())
            {
                if(c.gameObject.layer!=3||c.isTrigger)continue;var b=c.bounds;if(b.size.x>230||b.size.y>15)continue;
                if(!BatavaProgress.Current.rooms.Contains(BatavaMapDiagram.Zone(b.center)))continue;
                AternaUIStyle.Box(geography,"Walkable masonry",Point(b.center),new Vector2(Mathf.Max(3,b.size.x*9),Mathf.Max(3,b.size.y*9)),new Color(.18f,.42f,.39f));
            }
        }
        void Update()
        {
            if(!player||!geography)return;marker.anchoredPosition=Point(player.transform.position);marker.localScale=Vector3.one*(1+.12f*Mathf.Sin(Time.unscaledTime*4));
            if(mini){int zone=BatavaMapDiagram.Zone(player.transform.position);if(zone!=previousZone){previousZone=zone;RefreshTerrain();}geography.anchoredPosition=-Point(player.transform.position);GetComponent<Image>().enabled=!InventoryUI.IsOpen&&!BatavaWorld.MapOpen;foreach(var image in geography.GetComponentsInChildren<Image>())image.enabled=!InventoryUI.IsOpen&&!BatavaWorld.MapOpen;}
        }
    }
}

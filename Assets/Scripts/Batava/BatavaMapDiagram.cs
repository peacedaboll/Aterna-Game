using UnityEngine;
using UnityEngine.UI;
namespace Aterna.Batava
{
    public static class BatavaMapDiagram
    {
        public static int Zone(Vector3 p)=>p.y< -20&&p.x>20&&p.x<54?12:p.y< -8&&p.y> -20&&p.x>101&&p.x<128?11:p.x<18?0:p.x<30?1:p.x<60?2:p.x<82?3:p.x<106?(p.y>3?6:4):p.x<132?(p.y>3?7:5):p.x<144?8:p.x<176?9:10;
        public static void Draw(GameObject panel,GameObject player)
        {
            var previous=panel.transform.Find("Geographic routes");if(previous){previous.gameObject.SetActive(false);Object.Destroy(previous.gameObject);}
            var root=new GameObject("Geographic routes",typeof(RectTransform));root.transform.SetParent(panel.transform,false);
            root.AddComponent<BatavaLiveMap>().Build(player,false);
        }
    }
}

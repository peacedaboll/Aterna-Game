using UnityEngine;
using Aterna.Arama;

public static class ClockMaps
{
    public static string CityRoom(Vector2 p)=>p.y>8&&p.x>105?"workshop":p.y>4?"roofs":p.y< -2?"crypt":p.x<12?"entry":p.x<58?"market":p.x<90?"marshal":p.x<175?"square":p.x<215?"cathedral":"exit";
    static Vector2 Point(Vector2 p)=>new Vector2((p.x-115)*5.5f,p.y*17-20);
    public static void City(Transform panel,GameObject player,ClockInteraction[] interactions)
    {
        foreach(var c in Object.FindObjectsOfType<Collider2D>())
        {
            if(!c.enabled||c.gameObject.layer!=3||c.isTrigger)continue;var b=c.bounds;if(b.size.y>15)continue;
            int n=Mathf.Max(1,Mathf.CeilToInt(b.size.x/5));for(int i=0;i<n;i++){float w=b.size.x/n;var at=new Vector2(b.min.x+w*(i+.5f),b.center.y);if(!ClockProgress.City.rooms.Contains(CityRoom(at)))continue;AternaUIStyle.Box(panel,"Surveyed masonry",Point(at),new Vector2(Mathf.Max(3,w*5.5f),Mathf.Max(3,b.size.y*17)),new Color(.22f,.38f,.45f));}
        }
        foreach(var i in interactions)if(i&&(i.kind==ClockInteraction.Kind.Rest||i.kind==ClockInteraction.Kind.Dial||i.kind==ClockInteraction.Kind.Transit)&&ClockProgress.City.rooms.Contains(CityRoom(i.transform.position)))AternaUIStyle.Box(panel,"Surveyed landmark",Point(i.transform.position)+Vector2.up*12,new Vector2(9,13),AternaUIStyle.Gold);
        AternaUIStyle.Box(panel,"You",Point(player.transform.position),new Vector2(14,14),Color.white);
        string[] ids={"entry","market","marshal","roofs","workshop","crypt","square","cathedral","exit"};string[] ru={"Ворота","Рынок","Обсерватория","Крыши","Мастерская","Крипта","Площадь","Собор","Выход"},en={"Gate","Market","Observatory","Rooftops","Workshop","Crypt","Square","Cathedral","Exit"};Vector2[] points={new Vector2(0,-2),new Vector2(35,-2),new Vector2(75,-2),new Vector2(65,9),new Vector2(131,16),new Vector2(140,-11),new Vector2(98,-2),new Vector2(196,-2),new Vector2(229,-2)};
        for(int i=0;i<ids.Length;i++)if(ClockProgress.City.rooms.Contains(ids[i]))AternaUIStyle.Label(panel,"District",Point(points[i]),new Vector2(190,30),18,null).text=RootwaysText.Pick(ru[i],en[i]);
    }
    public static void Final(Transform panel,GameObject player)
    {
        Vector2[] nodes={new Vector2(-485,0),new Vector2(-150,190),new Vector2(-150,-190),new Vector2(190,190),new Vector2(190,-190),new Vector2(510,-190)};
        foreach(int i in new[]{1,2,3,4})Link(panel,nodes[0],nodes[i],i<4||ClockProgress.Finale.trials.Count==3);Link(panel,nodes[4],nodes[5],ClockProgress.Finale.convergence);
        string[] ru={"УЗЕЛ ПЕЧАТЕЙ","КОРЕНЬ","МЕДЬ","СТРЕЛКА","СХОЖДЕНИЕ","БЕЗЫМЯННЫЙ ЧАС"},en={"SEAL NEXUS","ROOT","COPPER","DIAL","CONVERGENCE","THE NAMELESS HOUR"};float[] min={-10,39,119,188,254,301},max={31,110,182,249,300,345},floor={0,0,-16,14,0,0},height={5,10,6,12,5,7};int room=player.transform.position.x<34?0:player.transform.position.x<115?1:player.transform.position.x<185?2:player.transform.position.x<252?3:player.transform.position.x<301?4:5;
        for(int i=0;i<nodes.Length;i++)
        {
            var frame=AternaUIStyle.Box(panel,"Final room",nodes[i],new Vector2(255,145),AternaUIStyle.Ink);AternaUIStyle.Frame(frame,null,4);bool done=i>0&&i<4?ClockProgress.Finale.trials.Contains(i-1):i==4?ClockProgress.Finale.convergence:i==5&&ClockProgress.Finale.completed;
            AternaUIStyle.Label(frame.transform,"Room name",new Vector2(0,42),new Vector2(235,55),20,null).text=RootwaysText.Pick(ru[i],en[i]);AternaUIStyle.Label(frame.transform,"Room state",new Vector2(0,10),new Vector2(230,28),17,null).text=done?RootwaysText.Pick("ПРОЙДЕНО","CLEARED"):i==4&&ClockProgress.Finale.trials.Count<3?RootwaysText.Pick("Требуются три печати","Requires three seals"):"";
            AternaUIStyle.Box(frame.transform,"Room floor",new Vector2(0,-48),new Vector2(205,5),new Color(.22f,.38f,.45f));if(i==room){float x=Mathf.Clamp01((player.transform.position.x-min[i])/(max[i]-min[i]))*200-100;float y=-45+Mathf.Clamp01((player.transform.position.y-floor[i])/height[i])*45;AternaUIStyle.Box(frame.transform,"You",new Vector2(x,y),new Vector2(12,14),Color.white);}
        }
    }
    static void Link(Transform panel,Vector2 a,Vector2 b,bool open){Vector2 delta=b-a;var line=AternaUIStyle.Box(panel,"Seal passage",(a+b)*.5f,new Vector2(delta.magnitude,3),open?AternaUIStyle.Gold:new Color(.18f,.2f,.25f));line.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);}
}

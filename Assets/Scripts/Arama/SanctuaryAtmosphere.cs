using UnityEngine;
using Aterna.Arama;
using System.Linq;
public sealed class SanctuaryAtmosphere:MonoBehaviour
{
    public Sprite backdrop;
    AramaDepths depths;AramaParallax parallax;
    Renderer[] world;
    AramaRenderRegion.Area[] areas;
    bool? previous;
    public void RefreshRegions(){if(world==null)return;areas=world.Select(r=>{var region=r?r.GetComponentInParent<AramaRenderRegion>(true):null;return region?region.area:AramaRenderRegion.Area.Surface;}).ToArray();previous=null;}
    void Start(){depths=GetComponent<AramaDepths>();parallax=Camera.main?Camera.main.GetComponent<AramaParallax>():null;world=FindObjectsOfType<Renderer>(true).Where(r=>!r.GetComponentInParent<Camera>()&&!r.GetComponentInParent<PlayerController>()&&!r.GetComponentInParent<Canvas>()).ToArray();RefreshRegions();}
    void LateUpdate(){bool inside=depths&&depths.IsInside;if(parallax)parallax.AreaSkyOverride=inside?backdrop:null;if(world==null||previous==inside)return;previous=inside;for(int i=0;i<world.Length;i++){var r=world[i];if(!r)continue;var area=areas[i];r.forceRenderingOff=area==AramaRenderRegion.Area.Hidden||(area==AramaRenderRegion.Area.Shared?false:area==AramaRenderRegion.Area.DepthsRoof?!inside:area==AramaRenderRegion.Area.Depths?!inside:inside);}}
    void OnDisable(){previous=null;if(parallax)parallax.AreaSkyOverride=null;if(world!=null)foreach(var r in world)if(r)r.forceRenderingOff=false;}
}


using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

[RequireComponent(typeof(Button))]
public sealed class AternaButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ICanvasRaycastFilter
{
    Button button;
    Image image;
    Color normal;
    bool hover, pressed;
    public void SetNormalTint(Color tint){normal=tint;if(image)image.color=tint;}
    public Image additionalGraphic;
    static readonly Dictionary<Sprite, Vector4> padding = new Dictionary<Sprite, Vector4>();

    void Awake()
    {
        button = GetComponent<Button>();
        image = button.targetGraphic as Image;
        if (image) normal = image.color;
        button.transition = Selectable.Transition.None;
    }

    public bool IsRaycastLocationValid(Vector2 point, Camera camera)
    {
        if (!RectTransformUtility.RectangleContainsScreenPoint(transform as RectTransform, point, camera))
            return additionalGraphic && PaintedBoundsContains(additionalGraphic,point,camera);
        var target = GetComponent<Button>().targetGraphic as Image;
        return !target || PaintedBoundsContains(target,point,camera);
    }

    public static bool PaintedBoundsContains(Image image, Vector2 point, Camera camera)
    {
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform,point,camera,out var local))return false;
        Rect rect=image.rectTransform.rect;
        var sprite=image.sprite;
        if(!sprite || !sprite.texture.isReadable)return rect.Contains(local);
        if(!padding.TryGetValue(sprite,out var inset))
        {
            var pixels=sprite.texture.GetPixels32();var area=sprite.rect;
            int minX=(int)area.xMax,minY=(int)area.yMax,maxX=(int)area.xMin,maxY=(int)area.yMin;
            for(int y=(int)area.yMin;y<(int)area.yMax;y++)for(int x=(int)area.xMin;x<(int)area.xMax;x++)
                if(pixels[y*sprite.texture.width+x].a>12){minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
            inset=maxX<minX?Vector4.zero:new Vector4(minX-area.xMin,minY-area.yMin,area.xMax-maxX-1,area.yMax-maxY-1);
            padding[sprite]=inset;
        }
        var size=sprite.rect.size;
        if(image.type==Image.Type.Sliced && sprite.border.sqrMagnitude>0)
        {
            float ppu=image.pixelsPerUnit*image.pixelsPerUnitMultiplier;
            var border=sprite.border;
            float sx=Mathf.Min(1,rect.width/Mathf.Max(.001f,(border.x+border.z)/ppu));
            float sy=Mathf.Min(1,rect.height/Mathf.Max(.001f,(border.y+border.w)/ppu));
            inset=new Vector4(inset.x/ppu*sx,inset.y/ppu*sy,inset.z/ppu*sx,inset.w/ppu*sy);
        }
        else inset=new Vector4(inset.x/size.x*rect.width,inset.y/size.y*rect.height,inset.z/size.x*rect.width,inset.w/size.y*rect.height);
        rect.xMin+=inset.x;rect.yMin+=inset.y;rect.xMax-=inset.z;rect.yMax-=inset.w;
        return rect.Contains(local);
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
    void LateUpdate()
    {
        if (!image) return;
        Color target = !button.IsInteractable() ? normal * .5f : pressed ? normal * .65f :
            hover ? Color.Lerp(normal, new Color(.2f, 1f, 1f, normal.a), .45f) : normal;
        image.color = Color.Lerp(image.color, target, Mathf.Clamp01(Time.unscaledDeltaTime * 22));
    }
    void OnDisable() { hover = pressed = false; if (image) image.color = normal; }
}

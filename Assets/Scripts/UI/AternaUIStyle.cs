using UnityEngine;
using UnityEngine.UI;
using TMPro;

// One runtime skin for campaign HUDs and inventory. Authored art stays in InventoryUI.
public static class AternaUIStyle
{
    public static readonly Color Ink = new Color(.025f,.035f,.065f,.97f);
    public static readonly Color Gold = new Color(.69f,.54f,.31f);
    public static readonly Color TextColor = new Color(.94f,.90f,.79f);
    public static readonly Color Blood = new Color(.73f,.16f,.20f);
    public static readonly Color Focus = new Color(.27f,.68f,.59f);
    public static Image Box(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
        var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
        var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return image;
    }
    public static void Frame(Image image,Sprite sprite,float density=3)
    {
        if(!image)return;
        if(!sprite&&AternaUISkin.Current)sprite=AternaUISkin.Current.panel;
        if(sprite){image.sprite=sprite;image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=density;image.color=Color.white;}
        else image.color=Ink;
    }
    public static TMP_Text Label(Transform parent,string name,Vector2 pos,Vector2 size,int points,TMP_FontAsset font)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);
        var text=go.GetComponent<TextMeshProUGUI>();var r=text.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;
        if(!font&&AternaUISkin.Current)font=AternaUISkin.Current.font;
        if(font)text.font=font;text.fontSize=points;text.enableAutoSizing=true;text.fontSizeMin=points-5;text.fontSizeMax=points;
        text.color=TextColor;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;
    }
    public static Canvas Canvas(string name,int order)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
        var s=go.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);s.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;return canvas;
    }
    public static Image Meter(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {
        var border=Box(parent,name+" border",pos,size+Vector2.one*4,Gold);
        Box(border.transform,"Track",Vector2.zero,size,Ink);
        var fill=Box(border.transform,name,Vector2.zero,size,color);fill.rectTransform.pivot=new Vector2(0,.5f);fill.rectTransform.anchoredPosition=new Vector2(-size.x*.5f,0);return fill;
    }
    public static void Fill(Image image,float fraction,float width){image.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width*Mathf.Clamp01(fraction));}
}

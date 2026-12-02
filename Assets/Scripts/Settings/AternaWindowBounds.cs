using UnityEngine;

// Unity can retain an off-screen origin after resizing a standalone window.
// Correct its position after a resolution/mode change, preserving user placement otherwise.
public sealed class AternaWindowBounds : MonoBehaviour
{
#if UNITY_STANDALONE && !UNITY_EDITOR
    int width=-1,height=-1;
    FullScreenMode mode;
    int settleFrames;
    AsyncOperation move;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Launch()
    {
        var root=new GameObject("Window Bounds");DontDestroyOnLoad(root);root.AddComponent<AternaWindowBounds>();
    }
    void LateUpdate()
    {
        if(width!=Screen.width||height!=Screen.height||mode!=Screen.fullScreenMode)
        {
            width=Screen.width;height=Screen.height;mode=Screen.fullScreenMode;settleFrames=3;
        }
        if(settleFrames<=0 || --settleFrames>0 || Screen.fullScreenMode!=FullScreenMode.Windowed)return;
        if(move!=null&&!move.isDone){settleFrames=1;return;}
        var display=Screen.mainWindowDisplayInfo;var area=display.workArea;
        if(area.width<=0||area.height<=0)return;
        var position=Screen.mainWindowPosition;
        // Reserve ordinary window borders and caption. If the requested render size
        // fills the monitor, keep its top-left visible without altering that resolution.
        int maxX=Mathf.Max(area.xMin,area.xMax-width-16),maxY=Mathf.Max(area.yMin,area.yMax-height-40);
        var visible=new Vector2Int(Mathf.Clamp(position.x,area.xMin,maxX),Mathf.Clamp(position.y,area.yMin,maxY));
        if(position!=visible)move=Screen.MoveMainWindowTo(display,visible);
    }
#endif
}

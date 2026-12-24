using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hidden until the first touch. Controller.Update calls Read, which adds touch to the keys / mouse.
public class TouchControls : MonoBehaviour
{
    public static TouchControls Instance;
    [Tooltip("Stick: how far (reference pixels) the thumb drags for full speed")]
    public float stickRadius = 120;
    public float buttonSize = 190;
    public Color color = new(1,1,1,.35f);
    [Tooltip("Skill buttons, shown while Experimental.skillKeys is on: a tap votes like the number keys (no chat needed)")]
    public ChatType[] skillButtons = {ChatType.floating, ChatType.earthquake};

    RectTransform stickBase, knob, L, R, throwBtn, mapBtn, godBtn, restartBtn;
    RectTransform[] skillBtns;
    GameObject canvasObj;
    Canvas canvas;
    bool used;
    int stickId = -1;
    Vector2 stickStart, move;
    bool l, r, th, m, re;

    void Awake(){Instance = this;}
    void OnDestroy(){if(Instance==this)Instance = null; if(canvasObj)Destroy(canvasObj);}

    void Start(){
        canvas = new GameObject("TouchControls", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;
        var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;
        canvasObj = canvas.gameObject;
        var s = buttonSize;
        R = Circle("R", new Vector2(-160,160), s);
        L = Circle("L", new Vector2(-400,110), s);
        throwBtn = Circle("Throw", new Vector2(130,520), s*.8f, Vector2.zero); // above the stick thumb
        mapBtn = Circle("Map", new Vector2(-90,-280), s*.5f, Vector2.one); // under the mini map
        godBtn = Circle("God", new Vector2(-90,-390), s*.5f, Vector2.one);
        restartBtn = Circle("Restart", new Vector2(-90,-500), s*.5f, Vector2.one);
        skillBtns = new RectTransform[skillButtons.Length];
        for(int i=0;i<skillBtns.Length;i++)skillBtns[i] = Circle(skillButtons[i].ToString(), new Vector2(-380-220*i, 380-110*i), s*.7f);
        stickBase = Circle("", Vector2.zero, stickRadius*2, Vector2.zero);
        knob = Circle("", Vector2.zero, stickRadius, Vector2.zero);
        stickBase.gameObject.SetActive(false);
        knob.gameObject.SetActive(false);
        canvasObj.SetActive(false);
    }

    void Update(){
        var ts = UnityEngine.InputSystem.Touchscreen.current;
        if(ts==null || canvas==null)return;
        if(!Experimental.I.touchControls){used = false; canvasObj.SetActive(false); return;} // shows again on the next touch
        l = r = th = m = re = false;
        foreach(var b in skillBtns)b.gameObject.SetActive(Experimental.I.chatSkills && Experimental.I.skillKeys);
        godBtn.gameObject.SetActive(Experimental.I.godMode);
        restartBtn.gameObject.SetActive(Experimental.I.restart);
        bool stickHeld = false;
        foreach(var t in ts.touches){
            if(!t.press.isPressed)continue;
            if(!used){
                used = true; canvasObj.SetActive(true);
                if(Application.platform==RuntimePlatform.WebGLPlayer)Screen.fullScreen = true; // Android hides the address bar
            }
            var p = t.position.ReadValue();
            int id = t.touchId.ReadValue();
            if(id==stickId){stickHeld = true; Drag(p); continue;}
            int skill = SkillAt(p);
            if(On(R,p))r = true;
            else if(On(L,p))l = true;
            else if(On(throwBtn,p))th = true;
            else if(On(mapBtn,p))m = true;
            else if(On(godBtn,p)){if(t.press.wasPressedThisFrame)GameManager.Instance.player.ToggleGod();}
            else if(On(restartBtn,p))re = true;
            else if(skill>=0){if(t.press.wasPressedThisFrame)Vote(skillButtons[skill]);}
            else if(stickId<0 && p.x<Screen.width/2){stickId = id; stickStart = p; stickHeld = true; Drag(p);}
        }
        if(!stickHeld){stickId = -1; move = Vector2.zero;}
        stickBase.gameObject.SetActive(stickHeld);
        knob.gameObject.SetActive(stickHeld);
    }
    void Drag(Vector2 p){
        float radius = stickRadius*canvas.scaleFactor;
        move = Vector2.ClampMagnitude((p-stickStart)/radius, 1);
        stickBase.position = stickStart;
        knob.position = stickStart + move*radius;
    }
    int SkillAt(Vector2 p){
        for(int i=0;i<skillBtns.Length;i++)if(skillBtns[i].gameObject.activeSelf && On(skillBtns[i],p))return i;
        return -1;
    }
    // the mock chatter the number keys use (ChatSkill.Keys)
    static void Vote(ChatType type)=>System.Array.Find(GameManager.Instance.summondb.skills, x=>x.chatType==type)?.Vote("keys");
    static bool On(RectTransform b, Vector2 p)=>RectTransformUtility.RectangleContainsScreenPoint(b, p, null);

    public static bool restart => Instance!=null && Instance.used && Instance.re; // held
    public static void Read(Controller c){
        var t = Instance;
        if(t==null || !t.used)return;
        c.movement += t.move;
        if(t.move!=Vector2.zero)c.looking = t.move;
        c.attackLeft.isPressed = t.l;
        c.attackRight.isPressed = t.r;
        c.throwHold.isPressed = t.th;
        c.map.isPressed = t.m;
    }

    static Sprite circle;
    RectTransform Circle(string label, Vector2 at, float size, Vector2? anchor=null){
        if(circle==null){
            int n = 128;
            var tex = new Texture2D(n, n);
            for(int x=0;x<n;x++)for(int y=0;y<n;y++){
                float d = (new Vector2(x,y)-Vector2.one*(n-1)/2f).magnitude/(n/2f);
                tex.SetPixel(x, y, new Color(1,1,1, d>1?0 : d>.85f?1 : .4f)); // ring + soft fill
            }
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0,0,n,n), Vector2.one*.5f);
        }
        var img = new GameObject(label=="" ? "stick" : label, typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        var rt = img.rectTransform;
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(1,0); // bottom right
        rt.sizeDelta = Vector2.one*size;
        rt.anchoredPosition = at;
        img.sprite = circle;
        img.color = color;
        img.raycastTarget = false;
        if(label=="")return rt;
        var t = new GameObject("text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
        t.rectTransform.SetParent(rt, false);
        t.rectTransform.sizeDelta = rt.sizeDelta;
        t.text = label;
        t.enableAutoSizing = true;
        t.fontSizeMin = 8;
        t.fontSizeMax = size*.3f;
        t.alignment = TMPro.TextAlignmentOptions.Center;
        t.color = new Color(1,1,1,.8f);
        t.raycastTarget = false;
        return rt;
    }
}

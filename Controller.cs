using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class ControllerButton{
    [SerializeField] bool _isPressed;
    [SerializeField] HashSet<string> _isSeen=new();
    public bool isPressed{get=>_isPressed;set{_isPressed = value;if(!value)_isSeen.Clear();}}
    public bool isPressedOnce(string uniqueIdentifierString=""){ // true once per press
        if(!isPressed )return false;
        return _isSeen.Add(uniqueIdentifierString);
    }
}

public enum Control{Auto, All, WASD, Arrows, Gamepad} // saved as numbers: new ones at the end

public class Controller : MonoBehaviour
{
    [Tooltip("WASD: O / P attack, Q throw, M map. Arrows: Numpad 1 / 2 attack, Numpad 0 throw, Numpad . map. Moving aims")]
    public Control control;
    [ShowIf("control", Control.Gamepad)]
    [Tooltip("Which gamepad, by plug order: 0 = the first")]
    public int pad;
    [PlayModeOnly] public Vector2 movement;
    [PlayModeOnly] public Vector2 looking;
    [PlayModeOnly] public bool attack;
    [PlayModeOnly] public ControllerButton switchWeapon;
    bool disableMouse => Experimental.I.disableMouse;
    bool mouseActive=true;
    public float mouseDistanceActivation = 10f;
    Vector2 mouseLastPos;
    float mouseLastTime;
    public float mouseTimeDeactivation=1f;
    [PlayModeOnly] public ControllerButton attackLeft;
    [PlayModeOnly] public ControllerButton attackRight;
    [PlayModeOnly] public ControllerButton throwHold = new();
    [PlayModeOnly] public ControllerButton map = new();

    void Update(){
        movement = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        looking = Vector2.zero;
        UpdateInput();
        if(control==Control.WASD||control==Control.All||control==Control.Auto)Cursor.visible = mouseActive;
    }
    void UpdateInput(){
        var gamepad = Gamepad.current;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        var control = this.control==Control.Auto ? (GameManager.Instance.players.Length>1 ? Control.WASD : Control.All) : this.control; // auto: all when alone
        if (control==Control.Gamepad) gamepad = pad>=0 && pad<Gamepad.all.Count ? Gamepad.all[pad] : null; // null: pad not plugged in
        bool all = control==Control.All;
        var g = control==Control.Gamepad||all ? gamepad : null; // all: every input counts
        var k = control!=Control.Gamepad ? keyboard : null;
        bool wasd = k!=null && (control==Control.WASD||all), arrows = k!=null && (control==Control.Arrows||all);
        var arrowsDir = arrows ? new Vector2(Axis(k.leftArrowKey.isPressed,k.rightArrowKey.isPressed), Axis(k.downArrowKey.isPressed,k.upArrowKey.isPressed)) : Vector2.zero;
        var wasdDir = wasd ? new Vector2(Axis(k.aKey.isPressed,k.dKey.isPressed), Axis(k.sKey.isPressed,k.wKey.isPressed)) : Vector2.zero; // WASD moves
        movement = Vector2.ClampMagnitude((g!=null ? g.leftStick.ReadValue() : Vector2.zero) + wasdDir + (all ? Vector2.zero : arrowsDir), 1);
        looking = g!=null||all ? (g!=null ? g.rightStick.ReadValue() : Vector2.zero) + (all ? arrowsDir : Vector2.zero) : movement; // all: arrows face
        if(mouse==null||disableMouse||GameManager.Instance.players.Length>1||control==Control.Gamepad)mouseActive = false;
        else CheckMouseEnable(mouse.position.ReadValue());
        var m = mouseActive ? mouse : null;
        // attack = gamepad.buttonWest.isPressed;
        // switchWeapon.isPressed = gamepad.buttonNorth.isPressed;
        attack = wasd && k.kKey.isPressed;
        switchWeapon.isPressed = wasd && k.qKey.isPressed;
        // each set once: set false then true, isPressedOnce fires again
        attackLeft.isPressed = g!=null && (g.leftShoulder.isPressed||g.buttonSouth.isPressed) || wasd && k.oKey.isPressed || arrows && k.numpad1Key.isPressed || m!=null && m.leftButton.isPressed;
        attackRight.isPressed = g!=null && (g.rightShoulder.isPressed||g.buttonEast.isPressed) || wasd && k.pKey.isPressed || arrows && k.numpad2Key.isPressed || m!=null && m.rightButton.isPressed;
        throwHold.isPressed = g!=null && g.xButton.isPressed || wasd && k.qKey.isPressed || arrows && k.numpad0Key.isPressed;
        map.isPressed = g!=null && g.selectButton.isPressed || wasd && k.mKey.isPressed || arrows && k.numpadPeriodKey.isPressed;
        if(m!=null)looking = (Vector2)(Camera.main.ScreenToWorldPoint(m.position.ReadValue()) - GameManager.Instance.player.transform.position);
    }
    void SwitchControl(Control newControl){}
    static float Axis(bool negative,bool positive)=>(positive?1:0)-(negative?1:0);
    void ResetInput(){ // stands still
        movement = Vector2.zero;
        attackLeft.isPressed = attackRight.isPressed = throwHold.isPressed = map.isPressed = false;
    }
    void CheckMouseEnable(Vector2 mousePos){
        if((mousePos-mouseLastPos).magnitude > mouseDistanceActivation)mouseActive=true;
        if(mouseActive){
            if((mouseLastPos-mousePos).magnitude>0){mouseLastTime=Time.time;mouseLastPos=mousePos;}
            if(Time.time - mouseLastTime > mouseTimeDeactivation)mouseActive = false;
        }else if(Time.time - mouseLastTime > mouseTimeDeactivation){mouseLastTime = Time.time;mouseLastPos = mousePos;}
    }
}

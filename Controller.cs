using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class ControllerButton{
    [SerializeField] bool _isPressed;
    [SerializeField] HashSet<string> _isSeen=new();
    bool _wasPressed; // last frame
    int frame;
    public bool isPressed{get=>_isPressed;set{ // per frame: the first set starts it, the next ones add (every input counts)
        if(frame!=Time.frameCount){frame = Time.frameCount;_wasPressed = _isPressed;_isPressed = false;}
        if(value && !_isPressed && !_wasPressed)_isSeen.Clear(); // a new press
        _isPressed |= value;
    }}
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
        ResetInput();
        if(gamepad!=null){
            if (control==Control.Gamepad && pad>=0 && pad<Gamepad.all.Count) gamepad = Gamepad.all[pad];
            if (Uses(Control.Gamepad)){
                movement += gamepad.leftStick.ReadValue();
                looking = gamepad.rightStick.ReadValue();
                // attack = gamepad.buttonWest.isPressed;
                // switchWeapon.isPressed = gamepad.buttonNorth.isPressed;
                attackLeft.isPressed = gamepad.leftShoulder.isPressed||gamepad.buttonSouth.isPressed;
                attackRight.isPressed = gamepad.rightShoulder.isPressed||gamepad.buttonEast.isPressed;
                throwHold.isPressed = gamepad.xButton.isPressed;
                map.isPressed = gamepad.selectButton.isPressed;
            }
        }
        if(control==Control.Gamepad)return; // pad not plugged in
        if(keyboard!=null){
            var k = keyboard;
            if(Uses(Control.Arrows)){ 
                movement += new Vector2(Axis(k.leftArrowKey.isPressed,k.rightArrowKey.isPressed), Axis(k.downArrowKey.isPressed,k.upArrowKey.isPressed));
                looking = movement;
                attackLeft.isPressed = k.numpad1Key.isPressed;
                attackRight.isPressed = k.numpad2Key.isPressed;
                throwHold.isPressed = k.numpad0Key.isPressed;
                map.isPressed = k.numpadPeriodKey.isPressed;
            }
            if(Uses(Control.WASD)){ 

                movement += new Vector2(Axis(k.aKey.isPressed,k.dKey.isPressed), Axis(k.sKey.isPressed,k.wKey.isPressed)); // WASD moves
                looking = movement;
                attack = keyboard.kKey.isPressed;
                switchWeapon.isPressed = keyboard.qKey.isPressed;
                attackLeft.isPressed = keyboard.oKey.isPressed;
                attackRight.isPressed = keyboard.pKey.isPressed;
                throwHold.isPressed = k.qKey.isPressed;
                map.isPressed = k.mKey.isPressed;
            }
        }
        if(mouse==null||disableMouse||GameManager.Instance.players.Length>1){mouseActive = false;return;} // try not to return here
        Vector2 mousePos = mouse.position.ReadValue();
        CheckMouseEnable(mousePos);
        if(mouseActive){
            looking = (Vector2)(Camera.main.ScreenToWorldPoint(mousePos) - GameManager.Instance.player.transform.position);
            attackLeft.isPressed = mouse.leftButton.isPressed;
            attackRight.isPressed = mouse.rightButton.isPressed;
        }
    }
    // all: every input. auto: the inputs no other player has, WASD if none are left
    bool Uses(Control c){
        var control = Mode(this);
        if(control==c || control==Control.All)return true;
        if(control!=Control.Auto)return false;
        bool noneLeft = Taken(Control.WASD) && Taken(Control.Arrows) && Taken(Control.Gamepad);
        return noneLeft ? c==Control.WASD : !Taken(c);
    }
    bool Taken(Control c){ // by another player
        foreach(var p in GameManager.Instance.players){
            if(p.controller==null || p.controller==this)continue; // null: before its Start
            var other = Mode(p.controller);
            if(other==c || other==Control.All)return true;
        }
        return false;
    }
    static Control Mode(Controller c){ // more autos: the first player's stays auto, the rest WASD
        if(c.control!=Control.Auto)return c.control;
        foreach(var p in GameManager.Instance.players)
            if(p.controller!=null && p.controller.control==Control.Auto)return p.controller==c ? Control.Auto : Control.WASD;
        return Control.Auto;
    }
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

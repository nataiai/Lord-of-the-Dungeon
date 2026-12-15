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
        if(control==Control.All)All(gamepad, keyboard, mouse);
        if(gamepad!=null){
            if (control==Control.Gamepad && pad>=0 && pad<Gamepad.all.Count) gamepad = Gamepad.all[pad];
            if (control==Control.Gamepad){
                movement = gamepad.leftStick.ReadValue();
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
            if(control==Control.Arrows){ // do the same like game pad edit
                movement = new Vector2(Axis(k.leftArrowKey.isPressed,k.rightArrowKey.isPressed), Axis(k.downArrowKey.isPressed,k.upArrowKey.isPressed));
                looking = movement;
                attackLeft.isPressed = k.numpad1Key.isPressed;
                attackRight.isPressed = k.numpad2Key.isPressed;
                throwHold.isPressed = k.numpad0Key.isPressed;
                map.isPressed = k.numpadPeriodKey.isPressed;
            }
            if(control==Control.WASD){ // do the same like game pad edit

                movement = new Vector2(Axis(k.aKey.isPressed,k.dKey.isPressed), Axis(k.sKey.isPressed,k.wKey.isPressed)); // WASD moves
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
            if(control!=Control.All)attackLeft.isPressed = mouse.leftButton.isPressed; // all: in All()
            if(control!=Control.All)attackRight.isPressed = mouse.rightButton.isPressed;
        }
    }
    void SwitchControl(Control newControl){}
    // every input counts: each button set once (set false then true, isPressedOnce fires again)
    void All(Gamepad g, Keyboard k, Mouse m){
        bool pad(System.Func<Gamepad,bool> f)=>g!=null && f(g);
        bool key(System.Func<Keyboard,bool> f)=>k!=null && f(k);
        bool click(System.Func<Mouse,bool> f)=>m!=null && mouseActive && !disableMouse && f(m);
        var wasd = k!=null ? new Vector2(Axis(k.aKey.isPressed,k.dKey.isPressed), Axis(k.sKey.isPressed,k.wKey.isPressed)) : Vector2.zero;
        var arrows = k!=null ? new Vector2(Axis(k.leftArrowKey.isPressed,k.rightArrowKey.isPressed), Axis(k.downArrowKey.isPressed,k.upArrowKey.isPressed)) : Vector2.zero;
        movement = Vector2.ClampMagnitude((g!=null ? g.leftStick.ReadValue() : Vector2.zero) + wasd, 1);
        looking = (g!=null ? g.rightStick.ReadValue() : Vector2.zero) + arrows; // arrows face, as at the fall commit
        attack = key(x=>x.kKey.isPressed);
        switchWeapon.isPressed = key(x=>x.qKey.isPressed);
        attackLeft.isPressed = pad(x=>x.leftShoulder.isPressed||x.buttonSouth.isPressed) || key(x=>x.oKey.isPressed||x.numpad1Key.isPressed) || click(x=>x.leftButton.isPressed);
        attackRight.isPressed = pad(x=>x.rightShoulder.isPressed||x.buttonEast.isPressed) || key(x=>x.pKey.isPressed||x.numpad2Key.isPressed) || click(x=>x.rightButton.isPressed);
        throwHold.isPressed = pad(x=>x.xButton.isPressed) || key(x=>x.qKey.isPressed||x.numpad0Key.isPressed);
        map.isPressed = pad(x=>x.selectButton.isPressed) || key(x=>x.mKey.isPressed||x.numpadPeriodKey.isPressed);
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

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
        var k = Keyboard.current;
        var mouse = Mouse.current;
        var control = this.control;
        if(control==Control.Auto)control = GameManager.Instance.players.Length>1 ? Control.WASD : Control.All; // all when alone
        if(control==Control.Gamepad)gamepad = pad>=0 && pad<Gamepad.all.Count ? Gamepad.all[pad] : null; // null: not plugged in
        bool all = control==Control.All; // every input counts

        // add up every input, then set each button once (set false then true: isPressedOnce fires again)
        Vector2 move = Vector2.zero, look = Vector2.zero;
        bool left = false, right = false, throws = false, maps = false;
        if(gamepad!=null && (control==Control.Gamepad || all)){
            move += gamepad.leftStick.ReadValue();
            look += gamepad.rightStick.ReadValue();
            // attack = gamepad.buttonWest.isPressed;
            // switchWeapon.isPressed = gamepad.buttonNorth.isPressed;
            left |= gamepad.leftShoulder.isPressed || gamepad.buttonSouth.isPressed;
            right |= gamepad.rightShoulder.isPressed || gamepad.buttonEast.isPressed;
            throws |= gamepad.xButton.isPressed;
            maps |= gamepad.selectButton.isPressed;
        }
        if(k!=null && (control==Control.Arrows || all)){
            var arrows = new Vector2(Axis(k.leftArrowKey.isPressed, k.rightArrowKey.isPressed),
                                     Axis(k.downArrowKey.isPressed, k.upArrowKey.isPressed));
            if(all)look += arrows; // all: arrows face
            else move += arrows;
            left |= k.numpad1Key.isPressed;
            right |= k.numpad2Key.isPressed;
            throws |= k.numpad0Key.isPressed;
            maps |= k.numpadPeriodKey.isPressed;
        }
        if(k!=null && (control==Control.WASD || all)){
            move += new Vector2(Axis(k.aKey.isPressed, k.dKey.isPressed),
                                Axis(k.sKey.isPressed, k.wKey.isPressed)); // WASD moves
            left |= k.oKey.isPressed;
            right |= k.pKey.isPressed;
            throws |= k.qKey.isPressed;
            maps |= k.mKey.isPressed;
        }
        if(control==Control.WASD || control==Control.Arrows)look = move; // moving aims

        bool noMouse = mouse==null || disableMouse || GameManager.Instance.players.Length>1 || control==Control.Gamepad;
        if(noMouse)mouseActive = false;
        else CheckMouseEnable(mouse.position.ReadValue());
        if(mouseActive){
            var mouseWorld = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
            look = (Vector2)(mouseWorld - GameManager.Instance.player.transform.position);
            left |= mouse.leftButton.isPressed;
            right |= mouse.rightButton.isPressed;
        }

        movement = move; // Player clamps it to 1
        looking = look;
        attack = k!=null && k.kKey.isPressed && (control==Control.WASD || all);
        switchWeapon.isPressed = k!=null && k.qKey.isPressed && (control==Control.WASD || all);
        attackLeft.isPressed = left;
        attackRight.isPressed = right;
        throwHold.isPressed = throws;
        map.isPressed = maps;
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

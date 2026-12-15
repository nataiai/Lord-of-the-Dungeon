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

public enum Control{WASD, Arrows, Gamepad, All} // saved as numbers: new ones at the end

public class Controller : MonoBehaviour
{
    [Tooltip("WASD: O / P attack, Q throw, M map. Arrows: Numpad 1 / 2 attack, Numpad 0 throw, Numpad . map. All: any of them, a key wins over the gamepad. Moving aims")]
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
        if(control==Control.WASD||control==Control.All)Cursor.visible = mouseActive;
    }
    void UpdateInput(){
        var gamepad = Gamepad.current;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool all = control==Control.All;
        if(gamepad!=null){
            if (control==Control.Gamepad && pad>=0 && pad<Gamepad.all.Count) gamepad = Gamepad.all[pad];
            if (control==Control.Gamepad||all){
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
        if(control==Control.Gamepad){if(gamepad==null)ResetInput();return;} // null: pad not plugged in
        if(keyboard!=null && (!all || gamepad==null || keyboard.anyKey.isPressed)){
            var k = keyboard;
            var arrows = new Vector2(Axis(k.leftArrowKey.isPressed,k.rightArrowKey.isPressed), Axis(k.downArrowKey.isPressed,k.upArrowKey.isPressed));
            bool held(ControllerButton b)=>all && gamepad!=null && b.isPressed; // all: the gamepad's, set just above (a set false would re-fire isPressedOnce)
            if(control==Control.Arrows){
                movement = arrows;
                looking = movement;
                attackLeft.isPressed = k.numpad1Key.isPressed;
                attackRight.isPressed = k.numpad2Key.isPressed;
                throwHold.isPressed = k.numpad0Key.isPressed;
                map.isPressed = k.numpadPeriodKey.isPressed;
            }
            if(control==Control.WASD||all){ // all: WASD + arrows + the gamepad

                var wasd = new Vector2(Axis(k.aKey.isPressed,k.dKey.isPressed), Axis(k.sKey.isPressed,k.wKey.isPressed)); // WASD moves
                movement = all ? Vector2.ClampMagnitude(wasd + arrows + (gamepad!=null ? movement : Vector2.zero), 1) : wasd;
                looking = movement;
                attack = keyboard.kKey.isPressed;
                switchWeapon.isPressed = keyboard.qKey.isPressed;
                attackLeft.isPressed = keyboard.oKey.isPressed || all && k.numpad1Key.isPressed || held(attackLeft);
                attackRight.isPressed = keyboard.pKey.isPressed || all && k.numpad2Key.isPressed || held(attackRight);
                throwHold.isPressed = k.qKey.isPressed || all && k.numpad0Key.isPressed || held(throwHold);
                map.isPressed = k.mKey.isPressed || all && k.numpadPeriodKey.isPressed || held(map);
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

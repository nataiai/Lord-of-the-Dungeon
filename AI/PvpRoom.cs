using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// PvP: while 2+ players are in this room, player 2 fights player 1 (AI/CHANGELOG.md > PvP)
public class PvpRoom : RoomEvent{
    public static bool on; // Player.team, Player.HP, UI
    public static Player other => System.Array.Find(GameManager.Instance.players, p=>p!=GameManager.Instance.player);

    protected override void Enter(){
        if(other==null)return;
        other._HP = GameManager.Instance.player._HP; // the shared HP, each its own now
        on = true;
    }
    protected override void Leave(){
        if(!on)return;
        on = false;
        var p = GameManager.Instance.player;
        p._HP = Mathf.Min(p._HP, other._HP);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum RoomTriggerDirection{Auto,Up=1,Right=2,Down=3,Left=4}

[RequireComponent(typeof(Collider2D))]
public class RoomTrigger : MonoBehaviour
{
    [Tooltip("Empty: the nearest RoomTrigger of another room, if that one is nearest to this too. No pair: does nothing")]
    public RoomTrigger pairRoomTriger;
    public RoomTriggerDirection direction;
    [HideInInspector] public Door door; // its room's door on it (DungeonMap.Start)
    public DungeonRoom room => transform.parent.GetComponent<DungeonRoom>();

    public static void Connect(RoomTrigger a, RoomTrigger b){a.pairRoomTriger = b; b.pairRoomTriger = a;}

    void OnTriggerExit2D(Collider2D other){
        if (other.TryGetComponent(out Player player)){
            GameManager.Instance.map.roomTriggerExit(this, player);
        }
    }
    void OnTriggerStay2D(Collider2D other){ // a knockback can't push the player through: like a wall
        if(!other.TryGetComponent(out Player player) || !player.isStunned || !pairRoomTriger)return;
        Vector2 way = (pairRoomTriger.transform.position - transform.position).normalized;
        float v = Vector2.Dot(player.push, way);
        if(v>0)player.push -= way*v;
    }
}

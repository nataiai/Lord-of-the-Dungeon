using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class RoomTrigger : MonoBehaviour
{
    [Tooltip("Empty: the nearest RoomTrigger of another room (DungeonMap.fillTriggerMap)")]
    public RoomTrigger pairRoomTriger;

    public static void Connect(RoomTrigger a, RoomTrigger b){a.pairRoomTriger = b; b.pairRoomTriger = a;}

    void OnTriggerExit2D(Collider2D other){
        if (other.TryGetComponent(out Player player)){
            GameManager.Instance.map.roomTriggerExit(this);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// DungeonMap.Start: a room with an exit condition (an EventAllEnemiesDefeated child) gets a door at each exit with none
public static class DoorPlace
{
    public static void Fill(DungeonMap map){
        var prefabs = GameManager.Instance.doors;
        var offset = new Vector2?[4]; // where the scene's doors stand from their RoomTrigger, per direction
        foreach(var t in map.roomTrigger){
            if(!t.pairRoomTriger || Door.Near(t, map.doorRange) is not Door d)continue;
            offset[Dir(t)] ??= (Vector2)(d.transform.position - t.transform.position);
        }
        foreach(var t in map.roomTrigger){
            if(!t.pairRoomTriger || Door.Near(t, map.doorRange))continue;
            if(!t.room.GetComponentInChildren<EventAllEnemiesDefeated>(true))continue;
            int f = Dir(t);
            if(prefabs[f]==null)continue;
            var at = (Vector2)t.transform.position + (offset[f] ?? Vector2.zero);
            Object.Instantiate(prefabs[f], at, Quaternion.identity, t.room.transform).OpenNow(); // open till the room traps the player
        }
    }
    static int Dir(RoomTrigger t)=>Direction.facing(t.pairRoomTriger.transform.position - t.transform.position);
}

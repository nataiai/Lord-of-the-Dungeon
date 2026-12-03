using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DungeonMap : MonoBehaviour // only currentRoom is active
{
    public DungeonRoom currentRoom;
    [HideInInspector] public DungeonRoom[] allRooms;
    public int width,height; // pixel of each cell
    [HideInInspector] public RoomTrigger[] roomTrigger;

    void OnValidate()=>allRooms = FindObjectsByType<DungeonRoom>(FindObjectsInactive.Include,FindObjectsSortMode.None);

    void Start(){
        roomTrigger = FindObjectsByType<RoomTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        fillTriggerMap();
        foreach(var r in allRooms)if(r.bounds.Contains(GameManager.Instance.playerPos)&&r.gameObject.activeInHierarchy)currentRoom = r;
        var copies = new GameObject("Room copies (resetOnDeath)");
        copies.SetActive(false);
        foreach(var r in allRooms)r.Copy(copies.transform);
    }
    void fillTriggerMap(){
        foreach(var a in roomTrigger)if(a.pairRoomTriger)RoomTrigger.Connect(a, a.pairRoomTriger); // set by hand
        foreach(var a in roomTrigger){
            if(a.pairRoomTriger)continue; // set by hand
            var b = nearest(a);
            if(b && !b.pairRoomTriger && nearest(b)==a)RoomTrigger.Connect(a, b); // else a has no pair
        }
    }
    RoomTrigger nearest(RoomTrigger a){ // in another room
        float m = float.MaxValue;
        RoomTrigger mr = null;
        foreach(var b in roomTrigger){
            float d = (a.transform.position - b.transform.position).magnitude;
            if(a.transform.parent != b.transform.parent && d<m){m=d; mr = b;}
        }
        return mr;
    }
    public void roomTriggerExit(RoomTrigger trigger){
        if(!trigger.pairRoomTriger)return;
        Vector2 toPartner = trigger.pairRoomTriger.transform.position - trigger.transform.position;
        if(Vector2.Dot(toPartner,GameManager.Instance.player.rb.velocity)>0)switchRoom(trigger);
        else trigger.transform.parent.GetComponent<DungeonRoom>().Trap(); // doors close behind
    }
    public void switchRoom(RoomTrigger trigger){
        currentRoom = trigger.pairRoomTriger.transform.parent.GetComponent<DungeonRoom>();
        currentRoom.gameObject.SetActive(true);
        trigger.transform.parent.gameObject.SetActive(false);
        foreach(var p in FindObjectsByType<Player>(FindObjectsSortMode.None))p.roomEntryPos = p.transform.position;
        SoundPlayer.instance.UpdateMusic();
        PathFinding.Invalidate();
        GameManager.Instance.summondb.NewRoom();
    }
    public void ResetRooms(){foreach(var r in allRooms)r.ResetRoom(); PathFinding.Invalidate();} // the player died
    public DungeonRoom _findRoom(Vector2 pos){ // buggy, use with care
        foreach(var r in allRooms)if(r.bounds.Contains(pos))return r;
        return null;
    }
}

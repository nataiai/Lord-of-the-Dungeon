using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DungeonMap : MonoBehaviour // only currentRoom is active
{
    public DungeonRoom currentRoom;
    [HideInInspector] public DungeonRoom[] allRooms;
    public int width,height; // pixel of each cell
    [Tooltip("procGen: where each Room Type goes, its chance, if copies fill the map (AI/DungeonGen.cs)")]
    public List<RoomPlace> roomPlaces = RoomPlace.Defaults();
    [Tooltip("procGenTiers: how many rooms each tier has. No row: every room of it, Gen > Amount each (AI/RoomGen.cs)")]
    public List<TierQuota> tierQuotas = new();
    [Tooltip("A Door this near a RoomTrigger is that door's: locked on one side, locked on both. 0 = off")]
    public float doorRange = 2;
    [HideInInspector] public RoomTrigger[] roomTrigger;

    void OnValidate()=>allRooms = FindObjectsByType<DungeonRoom>(FindObjectsInactive.Include,FindObjectsSortMode.None);

    void Start(){
        roomTrigger = FindObjectsByType<RoomTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        if(Experimental.I.procGen || DungeonGen.Testing(this))DungeonGen.Make(this); else fillTriggerMap();
        foreach(var r in allRooms)PrefabDatabase.Instance.floorTiles.Fill(r); // painted walls, holes, spikes
        DungeonGen.SpawnEnemies(this); // random enemies (AI/RoomGen.cs)
        foreach(var t in roomTrigger)t.door = Door.Near(t, doorRange);
        foreach(var t in roomTrigger)if(t.pairRoomTriger)Door.Link(t, t.pairRoomTriger, doorRange);
        foreach(var r in allRooms)if(r.bounds.Contains(GameManager.Instance.playerPos)&&r.gameObject.activeInHierarchy)currentRoom = r;
        if(currentRoom==null)currentRoom=GameManager.Instance.initRoom;
        var copies = new GameObject("Room copies (resetOnDeath)");
        copies.SetActive(false);
        foreach(var r in allRooms)r.Copy(copies.transform);
        foreach(var r in allRooms)r.gameObject.SetActive(r==currentRoom);
        currentRoom.ShowName();
    }
    public void fillTriggerMap(){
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
    public void roomTriggerExit(RoomTrigger trigger, Player player){
        if(!trigger.pairRoomTriger || !trigger.gameObject.activeInHierarchy)return; // inactive: its room was just turned off
        if(!player.isActiveAndEnabled)return; // it falls (Hole) or is turned off
        Vector2 toPartner = trigger.pairRoomTriger.transform.position - trigger.transform.position;
        var players = GameManager.Instance.players;
        var door = trigger.GetComponent<Collider2D>();
        int on = othersOn(door, player);
        Vector2 back = door.ClosestPoint(player.center)-player.center;
        bool farSide = Vector2.Dot(toPartner,back)<-.01f; // it left by the side facing the other room
        bool lifted = player.Has(BuffType.floating) && Vector2.Dot(player.rb.velocity.normalized,back.normalized)>-.5f; // a float took it off, not a walk
        if((player.isStunned || lifted) && farSide){ // a knockback stops on the door, like at a wall
            player.rb.position += back;
            player.push = Vector2.zero;
            return;
        }
        if(Vector2.Dot(toPartner,player.rb.velocity)>0 && farSide){
            if(on<players.Length-1){ // waits on the door for the others
                player.rb.position += back;
                return;
            }
            if(players.Length>1)foreach(var p in players)p.transform.position = p.rb.position + toPartner; // rb: where a hold put it
            switchRoom(trigger);
        }
        else{
            player.roomEntryPos = player.transform.position; // its own: another may be over a hole
            if(on==0)trigger.transform.parent.GetComponent<DungeonRoom>().Trap(); // doors close behind
        }
    }
    int othersOn(Collider2D door, Player player){ // now, not at the last physics step
        int n = 0;
        foreach(var p in GameManager.Instance.players)if(p!=player && (!p.isActiveAndEnabled || door.Distance(p.bodyCollider).isOverlapped))n++; // one turned off doesn't hold the door
        return n;
    }
    public void switchRoom(RoomTrigger trigger){
        currentRoom = trigger.pairRoomTriger.transform.parent.GetComponent<DungeonRoom>();
        currentRoom.gameObject.SetActive(true);
        currentRoom.ShowName();
        var entered = trigger.pairRoomTriger.GetComponent<Collider2D>().bounds;
        foreach(var d in currentRoom.GetComponentsInChildren<Door>())
            if(d.GetComponentInChildren<Collider2D>() is Collider2D c && c.bounds.Intersects(entered))d.OpenNow(); // a door on the way in: not stuck in it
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

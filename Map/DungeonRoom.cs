using System.Collections.Generic;
using UnityEngine;

public enum RoomType{rest,enemies,traps,boss,treasure,weaponVote} // new ones at the end (saved as numbers)

public class DungeonRoom : MonoBehaviour
{
    public string roomName;
    public Spawner spawner;
    public RoomType roomType=RoomType.enemies; // picks the music
    [Tooltip("To test it: the start leads to the junction, the junction to this (Experimental > testRooms)")]
    public bool test;
    [PlayModeOnly] public int potionsSpawned;
    public Bounds bounds => spawner ? spawner.bounds : default; // no spawner: empty
    [Tooltip("Player died: this room comes back as it was at the start (enemies, doors, loot)")]
    public bool resetOnDeath;
    [Tooltip("Tier, amount, random enemies (AI/RoomGen.cs)")]
    public RoomGen gen = new();
    DungeonRoom original; // a hidden copy from the start
    readonly List<Door> trapped = new();
    bool d_; // shown since the copy
    [PlayModeOnly] public bool waits; // a player on the door, before Trap: its enemies do nothing

    void OnValidate(){gen.Validate(); WeaponRoom.FollowType(this); if(!spawner || spawner.GetComponentInParent<DungeonRoom>(true) is DungeonRoom o && o!=this && o.transform.IsChildOf(transform))spawner = System.Array.Find(GetComponentsInChildren<Spawner>(true), s=>s.GetComponentInParent<DungeonRoom>(true)==this);} // empty: its child's, not a room inside it
    
    void OnEnable()=>d_ = true;
    void Update()=>waits = Experimental.I.doorTruce && traps && System.Array.Exists(GetComponentsInChildren<Door>(true), d=>d.isOpen) && AtDoor();
    bool AtDoor(){
        foreach(var t in GetComponentsInChildren<RoomTrigger>())
            foreach(var p in GameManager.Instance.players)
                if(p.isActiveAndEnabled && t.GetComponent<Collider2D>().Distance(p.bodyCollider).isOverlapped)return true;
        return false;
    }
    public void ShowName(){if(!string.IsNullOrEmpty(roomName))GameManager.Instance.ui.ShowText(roomName);} // the player is in

    public void Spawn(Enemy enemy, Vector2 oriPos,float range){
        var enemies = transform.Find("Enemies");
        if(!enemies){enemies = new GameObject("Enemies").transform; enemies.SetParent(transform);}
        var e = spawner.Spawn(enemy,oriPos,range);
        e.transform.parent = enemies;
        e.gameObject.SetActive(true);
    }
    public void SpawnPotion(Loot potion, Vector2 oriPos,float range){
        var p = spawner.Spawn(potion,oriPos,range);
        p.transform.parent = transform;
        LootYoink.OnDrop(p, transform); // slides like dropped loot
        potionsSpawned++;
    }
    public void Copy(Transform hidden){if(resetOnDeath)original = Instantiate(this, transform.position, transform.rotation, hidden);} // DungeonMap.Start
    bool traps{get{
        var e = GetComponentInChildren<EventAllEnemiesDefeated>();
        bool ghost = TryGetComponent(out GhostRoom g) && g.traps;
        return ghost || e!=null && !e.IsConditionTrue();
    }}
    public void Trap(){ // walked in: its open doors close till its enemies are gone
        if(!isActiveAndEnabled || !traps)return;
        foreach(var d in GetComponentsInChildren<Door>(true))if(d.isOpen){d.CloseDoor(); trapped.Add(d);}
    }
    public void OpenDoors(bool all=true){ // not locked ones. !all: only those Trap closed
        foreach(var d in GetComponentsInChildren<Door>())if(!d.isOpen && (all || trapped.Contains(d)) && !Lock.IsLocked(d.keyId))d.OpenDoor();
        PathFinding.Invalidate();
    }
    public void ResetRoom(){ // the player died, the room is hidden
        foreach(var d in trapped)if(d)d.OpenNow();
        trapped.Clear();
        if(original==null || !d_)return;
        var nu = Instantiate(original, original.transform.parent); // stays hidden: no Awake
        Swap(transform, true);
        Swap(nu.transform, false);
        spawner = nu.spawner;
        potionsSpawned = 0;
        Destroy(nu.gameObject);
        d_ = false;
    }
    void Swap(Transform from, bool old){ // old: its things go. copy: its things come in. RoomTriggers stay
        for(int i=from.childCount-1;i>=0;i--){
            var c = from.GetChild(i);
            bool trigger = c.GetComponent<RoomTrigger>();
            if(old && trigger)continue;
            if(old || trigger){c.gameObject.SetActive(false); Destroy(c.gameObject);}
            else{c.SetParent(transform, true); c.SetAsFirstSibling();}
        }
    }
}

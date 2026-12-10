using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Player vs chat: faster summons and the room's specials while the player is in it
public class VersusRoom : RoomEvent{
    [Tooltip("Chat's summons come this many times faster in this room (2 = twice as fast)")]
    [Min(.1f)] public float summonSpeed = 2;
    [Tooltip("Enemies chat can summon in this room only (prefabs; the word is their Enemy data > Enemy Name)")]
    public List<Enemy> specials = new();
    [Tooltip("The doors open after this many seconds, enemies or not (0 = no timer)")]
    [Min(0)] public float seconds = 0;
    readonly List<Enemy> lent = new(); // the specials chat didn't have when the player came in
    SimpleSummonDB db => GameManager.Instance.summondb;

    protected override void Enter(){
        GameManager.Instance.roomSpawnSpeed = summonSpeed;
        foreach(var e in specials)if(!db.summonableEnemy.Contains(e) && !db.unlocked.Contains(e.enemyData)){
            db.summonableEnemy.Add(e); db.unlocked.Add(e.enemyData); lent.Add(e);
        }
        if(seconds>0)StartCoroutine(Open());
    }
    IEnumerator Open(){
        yield return new WaitForSeconds(seconds);
        GetComponent<DungeonRoom>().Untrap();
    }
    protected override void Leave(){
        GameManager.Instance.roomSpawnSpeed = 1;
        foreach(var e in lent){db.summonableEnemy.Remove(e); db.unlocked.Remove(e.enemyData);}
        lent.Clear();
    }
}

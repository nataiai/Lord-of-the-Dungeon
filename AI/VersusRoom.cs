using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Player vs chat: faster summons and the room's specials while the player is in it
public class VersusRoom : RoomEvent{
    [Tooltip("Chat's summons come this many times faster in this room (2 = twice as fast)")]
    [Min(1)] public float summonSpeed = 2;
    [Tooltip("Enemies chat can summon in this room only (prefabs; the word is their Enemy data > Enemy Name)")]
    public List<Enemy> specials = new();
    [Tooltip("The doors open after this many seconds and when rage is 0, enemies or not (0 = no timer)")]
    [Min(0)] public float seconds = 0;
    [Tooltip("Rage is chat's summon rate over the last this many seconds")]
    [Min(1)] public float rageWindow = 10;
    [Tooltip("Rage is 0 when chat summons this x the normal rate (1 / Spawn Skill cooldown) or slower")]
    [Range(0,.99f)] public float calmRate = .8f;
    [PlayModeOnly] public float rage = 1; // 1 = full: summons at Summon Speed. 0: normal speed
    readonly List<Enemy> lent = new(); // the specials chat didn't have when the player came in
    SimpleSummonDB db => GameManager.Instance.summondb;

    protected override void Enter(){
        rage = 1;
        GameManager.Instance.roomSpawnSpeed = summonSpeed;
        foreach(var e in specials)if(!db.summonableEnemy.Contains(e) && !db.unlocked.Contains(e.enemyData)){
            db.summonableEnemy.Add(e); db.unlocked.Add(e.enemyData); lent.Add(e);
        }
        StartCoroutine(Rage());
    }
    IEnumerator Rage(){
        var room = GetComponent<DungeonRoom>();
        float start = Time.time;
        int from = room.enemiesSpawned;
        yield return new WaitForSeconds(rageWindow);
        while(true){
            float rate = (room.enemiesSpawned-from)/rageWindow;
            float normal = GameManager.Instance.spawnSpeed/GameManager.Instance.roomSpawnSpeed/db.spawnSkill.cooldown; // co-op too
            rage = Mathf.Clamp01((rate-normal*calmRate)/(normal*summonSpeed-normal*calmRate));
            GameManager.Instance.roomSpawnSpeed = 1+(summonSpeed-1)*rage;
            if(seconds>0 && Time.time-start>=seconds && rage<=0){room.Untrap(); yield break;}
            from = room.enemiesSpawned;
            yield return new WaitForSeconds(rageWindow);
        }
    }
    protected override void Leave(){
        GameManager.Instance.roomSpawnSpeed = 1;
        foreach(var e in lent){db.summonableEnemy.Remove(e); db.unlocked.Remove(e.enemyData);}
        lent.Clear();
    }
}

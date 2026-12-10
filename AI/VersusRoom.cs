using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Player vs chat: while the player is in this room chat's summons come faster and chat can summon its specials
// ("summon <name>", like any enemy). Leaving puts both back.
public class VersusRoom : RoomEvent{
    [Tooltip("Chat's summons come this many times faster in this room (2 = half the cooldown)")]
    [Min(.1f)] public float summonSpeed = 2;
    [Tooltip("Enemies chat can summon in this room only (prefabs; the word is their Enemy data's name)")]
    public List<Enemy> specials = new();
    protected override RoomType kind => RoomType.versus;
    float cooldown; // Spawn Skill's, outside this room
    readonly List<Enemy> lent = new(); // the specials chat didn't have when the player came in
    SimpleSummonDB db => GameManager.Instance.summondb;

    protected override void Enter(){
        cooldown = db.spawnSkill.cooldown;
        db.spawnSkill.cooldown = cooldown/summonSpeed;
        foreach(var e in specials)if(db.getEnemy(e.enemyData.enemyName)==null){
            db.summonableEnemy.Add(e); db.Unlock(e.enemyData); lent.Add(e);
        }
    }
    protected override void Leave(){
        db.spawnSkill.cooldown = cooldown;
        foreach(var e in lent){db.summonableEnemy.Remove(e); db.unlocked.Remove(e.enemyData);}
        lent.Clear();
    }
}

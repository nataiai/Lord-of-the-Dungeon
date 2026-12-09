using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Skill
{
    public ChatType chatType;
    public float cooldown;
    [Tooltip("On: not ready while there are no enemies, chests aside (a peaceful room, a cleared one): no votes, no chat spawns")]
    public bool needsEnemies;
    protected float lastUse;
    float speed=>chatType==ChatType.summon?GameManager.Instance.spawnSpeed:1; // co-op: summons come faster
    public bool isReady=>lastUse+cooldown/speed<Time.time && (!needsEnemies || anyEnemy);
    static bool anyEnemy=>System.Array.Exists(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None), e=>e is not Chest); // chests don't count
    public float precReady=>Mathf.Min((Time.time-lastUse)*speed/cooldown,1);
    public float getReloadPercent()=>precReady;
    void Start(){lastUse = Time.time;}
    public virtual bool Call(){
        if(!isReady)return false;
        lastUse = Time.time;
        return true;
    }
}

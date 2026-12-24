using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : Character
{
    public EnemySO enemyData;
    public float initSpeed=>enemyData.initSpeed;
    public override Team team=>Team.Enemy;
    public override CombatStat combatStat{get=>enemyData.combatStat;set{}}
    public override int maxHP{get=>enemyData.maxHP;set{}}
    public override bool ignoresFloor => enemyData.ignoreFloor || enemyData.ignoreCollide || base.ignoresFloor;
    [SerializeField] protected Animator anim;
    [SerializeField] AnimationClip[] enemyIdle, enemyWalk, enemyAttack;
    public Loot loot;
    [Tooltip("Optional. Weapon to drop, no Loot prefab needed")]
    public Weapon weaponLoot;
    public Weapon[] weaponLoots;
    protected SpriteRenderer sr;
    Collider2D col;
    Color originalSRcolor;
    float deathBreathTime;
    float hurtTime;
    float lifeSpan = 86400; // seconds, then it dies by itself
    float born;
    float cooldownTimer;
    bool justSpawn;
    [PlayModeOnly] public bool notice;
    [Tooltip("Tick if the sprite art faces left. It is flipped to face the player")]
    [SerializeField] bool spriteFacesLeft;
    protected virtual bool facesPlayer => true; // false: never flipped (Chest)
    public virtual bool fights => true; // false: a chest, a sleeping mimic
    bool waits => GameManager.Instance.currentRoom.waits; // you're still on the door
    public override bool canBeHit => !waits;
    public static Enemy FindFighting()=>System.Array.Find(FindObjectsByType<Enemy>(FindObjectsSortMode.None), e=>e.fights); // in the room, or null
    Vector2 way;
    protected Vector2 home; // where it started (Experimental: Enemy reset)
    Player chased; float switchAt; // co-op: the player it follows; when it picks again
    float leftAt = -1;

    void OnDisable(){leftAt = Time.time;} // the player left its room
    void OnEnable(){ // the player is back (Experimental: Enemy reset)
        if(leftAt<0 || isDead)return;
        var x = Experimental.I;
        float away = Time.time-leftAt;
        if(x.resetPosition && x.walkBack)StartCoroutine(WalkHome(initSpeed*away));
        else if(x.resetPosition){transform.position = home; Physics2D.SyncTransforms();}
        if(x.resetHealth)Heal(x.enemyRegen>0 ? (int)(x.enemyRegen*away) : maxHP);
        if(x.forgetPlayer)notice = false;
        if(x.clearBuffs)ClearBuffs();
        if(x.pauseLifeSpan)born += away;
    }
    IEnumerator WalkHome(float distance){ // where it got to, walking home by the path, while you were away
        yield return null; // PathFinding knows this room's walls from the next frame
        Vector2 off = (Vector2)transform.position - center, at = center, goal = home - off;
        var bounds = GameManager.Instance.currentRoom.bounds;
        for(int i=0;i<400 && distance>0 && (goal-at).magnitude>.05f;i++){
            float step = Mathf.Min(.25f, Mathf.Min(distance, (goal-at).magnitude));
            at += (enemyData.ignoreCollide ? (goal-at).normalized : PathFinding.Direction(at, goal, bounds, bodyCollider))*step; // ghosts go straight
            distance -= step;
        }
        transform.position = at + off;
        Physics2D.SyncTransforms(); // its collider (center) moves now, not at the next physics step
        if(Experimental.I.forgetPlayer)notice = false; // it saw you at the door the frame before it got here
    }
    Vector2 ToHome(){ // its velocity back to where it started; 0 there
        Vector2 to = home-(Vector2)transform.position;
        if(to.magnitude<.1f)return Vector2.zero;
        return (enemyData.ignoreCollide ? to.normalized : PathFinding.Direction(center,center+to,GameManager.Instance.currentRoom.bounds,col))*enemyData.initSpeed; // ghosts go straight
    }

    protected virtual void Start(){
        HP = enemyData.maxHP;
        born = Time.time;
        home = transform.position;
        sr = GetComponentInChildren<SpriteRenderer>();
        foreach(Transform child in sr.transform){
            var s = child.GetComponent<SpriteRenderer>();
            if(s!=null)sr=s;
        }
        originalSRcolor = sr.color;
        GetComponent<Rigidbody2D>().freezeRotation = true;
        gameObject.layer = LayerMask.NameToLayer("Enemy");
        col = GetComponent<Collider2D>();
        col.isTrigger=true;
        justSpawn = true;
    }
    void Update(){
        if(justSpawn&&!col.IsTouchingLayers()){col.isTrigger=enemyData.ignoreCollide;justSpawn=false;notice=false;}
        if(hurtTime<Time.time)sr.color = originalSRcolor;
        if(Time.time>lifeSpan+born)Died();
        if(isDead)Died();
        if(StuntMech(enemyData.knocbackRecovery))return;
        if(chased==null || !chased.isActiveAndEnabled || Time.time>switchAt){ // co-op: keeps its player, now and then the nearest again
            chased = Nearest();
            switchAt = Time.time+Random.Range(0, 2*Experimental.I.switchTime);
        }
        Vector2 target = chased.center;
        movement = target - center;
        if(facesPlayer && canFace && Mathf.Abs(movement.x)>0.01f)sr.flipX = (movement.x<0) != spriteFacesLeft;
        if(waits){notice = false; rb.velocity = Vector2.zero;}
        else if(movement.magnitude<enemyData.noticeRange)notice=true;
        if(notice && fights){
            way = enemyData.ignoreCollide ? movement.normalized : PathFinding.Direction(center,target,GameManager.Instance.currentRoom.bounds,col); // ghosts go straight
            rb.velocity = Vector2.ClampMagnitude(way + PathFinding.Separation(col, LayerMask.GetMask("Enemy")), 1) * enemyData.initSpeed;
        }
        else if(Experimental.I.resetPosition)rb.velocity = ToHome(); // not seen you: walks home (after an earthquake)
        setAnimFacing(movement.normalized);
    }

    Player Nearest(){ // not one that falls
        var near = GameManager.Instance.player;
        foreach(var p in GameManager.Instance.players)
            if(p.isActiveAndEnabled && Vector2.Distance(p.center,center)<Vector2.Distance(near.center,center))near = p;
        return near;
    }

    void OnDrawGizmosSelected(){
        PathFinding.DrawGizmos(col);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center, center+way);
    }
    protected void Drop(){
        if(weaponLoots!=null&&weaponLoots.Length>0)Loot.Drop(weaponLoots,transform);
        else Loot.Drop(loot, weaponLoot, transform);
    }
    protected override void Died(){
        sr.color = Color.white;
        if(deathBreathTime==0){
            base.Died();
            Drop();
            if(isDead){
                GameManager.Instance.summondb.Unlock(enemyData);
                AddSummonTemplate(); // fills summonableEnemy from kills; comment out to fill it by hand
            }
            deathBreathTime = Time.time + .5f;
        }
        if(Time.time >= deathBreathTime)Destroy(gameObject);
    }
    void AddSummonTemplate(){
        var db = GameManager.Instance.summondb;
        if(db.getEnemy(enemyData.enemyName)!=null)return;
        sr.color = originalSRcolor;
        var t = Instantiate(this); t.gameObject.SetActive(false); t.name = enemyData.enemyName+" (summon template)";
        t.loot = null; t.weaponLoot = null; t.weaponLoots=null;
        db.summonableEnemy.Add(t);
    }
    public override void recieveDamage(int dmg,bool isMagical){
        base.recieveDamage(dmg,isMagical);
        GameManager.Instance.ui.ShowText(enemyData.enemyName.ToLowerInvariant());
        if(isDead)return;
        HurtColor();
        dmg -= isMagical?enemyData.combatStat.defenseMagic:enemyData.combatStat.defensePhysic;
        HP -= Mathf.Max(dmg,1);
    }
    protected virtual void HurtColor(){hurtTime = Time.time+0.1f; sr.color = Color.red;}

    public override void receiveKnockback(Vector2 pos,float force)=>receiveKnockback(pos,force,enemyData.knockbackResistance);

    public virtual void OnTriggerStay2D(Collider2D other){
        if(waits || cooldownTimer>Time.time || deathBreathTime!=0 || !other.TryGetComponent(out Character victim) || !IsEnemyOf(victim))return;
        int dmg = enemyData.isMagical ? enemyData.combatStat.attackMagic : enemyData.combatStat.attackPhysic;
        victim.TakeHit(null, null, dmg, transform.position, enemyData.attackKnockback, enemyData.isMagical);
        cooldownTimer = Time.time+enemyData.cooldown;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A room where a ghost gets into the players and walks them, they struggle against it (WeaponRoom).
// Another such room: a child class, its coroutine calls Possess(dialogue), then Walk(spot) or Steer(spot) each frame, then Release()
public abstract class GhostRoom : MonoBehaviour
{
    [Header("Ghost")]
    [Tooltip("Enemy Name of who flies into the players (GameManager's Summonable Enemy). Empty: nobody")]
    public string ghostName = "ghost";
    [Tooltip("The side the ghost comes from. Empty: the room's middle. It starts as far as its speed (its Enemy data) needs, outside the room too")]
    public Transform ghostSpot;
    [Tooltip("Its dialogue ends when it's this many seconds from the player: it fades out on the way, gone when it gets there. Then the next dialogue")]
    [UnityEngine.Serialization.FormerlySerializedAs("ghostEarly")]
    public float ghostFade = 1;
    [Header("Struggle: the ghost's pull")]
    [Tooltip("The struggle, from the ghost in the body to the end: how much of the walk is the ghost's. 1 = all, .5 = even, under it the player gets away")]
    [Range(0,1)] public float ghostPull = .6f;
    [Tooltip("The pull goes up and down by about this much, never evenly. 0 = always the same")]
    [Range(0,1)] public float pullVary = .4f;
    [Tooltip("How fast it goes up and down")]
    [Min(0)] public float pullSpeed = 1.5f;
    [Tooltip("The last walk (after a vote): the pull gets stronger, all the ghost's after this many seconds. 0 = it stays as it is")]
    [Min(0)] public float pullGrow = 4;
    [Tooltip("Seconds to turn to a new way. 0 = at once")]
    [Min(0)] public float smooth = .2f;
    [Header("Walk")]
    [Tooltip("Co-op: they stand this far apart")]
    public float spacing = 1;
    [Tooltip("This near the spot is there")]
    public float reach = .3f;
    [Tooltip("Seconds to walk there. Still not there: it goes on from where they are")]
    public float walkTime = 8;
    bool holding; // the players do nothing by themselves
    readonly List<GameObject> ghosts = new(); // one per player
    float ghostAlpha;
    protected Player[] players => GameManager.Instance.players;
    public abstract bool traps{get;} // DungeonRoom.Trap: its doors close behind them

    protected virtual void OnDisable(){
        foreach(var g in ghosts)if(g)Destroy(g);
        ghosts.Clear();
        if(holding)Release();
    }
    protected virtual void Update(){if(holding)foreach(var p in players)Hold(p);}
    void LateUpdate(){ // after the Animator: it may set the color
        foreach(var g in ghosts)foreach(var s in g.GetComponentsInChildren<SpriteRenderer>()){
            var c = s.color;
            c.a = Mathf.Min(c.a, ghostAlpha);
            s.color = c;
        }
    }
    protected IEnumerator Possess(string[] text){ // they can't move, the ghost talks and gets into them
        holding = true;
        var ui = GameManager.Instance.ui;
        ui.Dialogue(text, false);
        yield return Ghosts(ghostSpot ? ghostSpot.position : GameManager.Instance.currentRoom.bounds.center, ui.DialogueTime(text)+ghostFade);
        while(ui.inDialogue)yield return null;
    }
    IEnumerator Ghosts(Vector2 from, float time){ // one flies into each player, there after time
        var ghost = GameManager.Instance.summonableEnemy.Find(e=>e && e.enemyData.enemyName.Trim().ToLowerInvariant()==ghostName.ToLowerInvariant());
        if(!ghost)yield break;
        float speed = ghost.enemyData.initSpeed;
        var ways = System.Array.ConvertAll(players, p=>(from-p.center).normalized*speed);
        foreach(var p in players)ghosts.Add(Ghost(ghost, SpriteCopy.Body(p)));
        for(float left=time; left>0; left-=Time.deltaTime){
            for(int i=0;i<ghosts.Count;i++)ghosts[i].transform.position = players[i].center + ways[i]*left;
            ghostAlpha = left/ghostFade;
            yield return null;
        }
        foreach(var g in ghosts)Destroy(g);
        ghosts.Clear();
    }
    GameObject Ghost(Enemy prefab, SpriteRenderer body){ // only its looks: it doesn't fight, nothing hits it
        var e = Instantiate(prefab, transform);
        e.gameObject.SetActive(true);
        if(e.TryGetComponent(out Rigidbody2D rb))rb.simulated = false;
        foreach(var s in e.GetComponentsInChildren<SpriteRenderer>()){ // in front of the player
            s.sortingLayerID = body.sortingLayerID;
            s.sortingOrder += body.sortingOrder+1;
        }
        Destroy(e);
        return e.gameObject;
    }
    protected IEnumerator Walk(Vector2 to){ // stronger and stronger
        for(float t=0; !Steer(to, pullGrow>0 ? t/pullGrow : 0) && t<walkTime; t+=Time.deltaTime)yield return null;
    }
    protected bool Steer(Vector2 to, float grown=0){ // all together, side by side. grown: 1 = no struggling. true: they are there
        var bounds = GameManager.Instance.currentRoom.bounds;
        bool all = true;
        for(int i=0;i<players.Length;i++){
            var p = players[i];
            Vector2 goal = GameManager.Instance.SideBySide(to, spacing, i);
            float far = Vector2.Distance(p.center, goal);
            bool there = far<reach, struggles = p.controller.movement!=Vector2.zero;
            var way = PathFinding.Direction(p.center, goal, bounds, p.bodyCollider)*Mathf.Min(far/reach, 1);
            if(struggles)way = Vector2.Lerp(Vector2.ClampMagnitude(p.controller.movement,1), way, Mathf.Lerp(Pull(i), 1, grown));
            p.forceWalk = Vector2.Lerp(p.forceWalk, way, smooth>0 ? 1-Mathf.Exp(-Time.deltaTime/smooth) : 1);
            if(there && !struggles)p.forceWalk = Vector2.zero; // stops, no sliding past it and back
            if(!there)all = false;
        }
        return all;
    }
    float Pull(int player)=>ghostPull + pullVary*(2*Mathf.PerlinNoise(Time.time*pullSpeed, player+.5f)-1); // each player its own
    void Hold(Player p){ // like a dialogue: no walking, no attacks, no damage
        if(p.forceWalk==Vector2.zero)p.froze();
        p.invincibleTime = Time.time+1;
        p.lWeapon.lastUse = p.rWeapon.lastUse = Time.time;
    }
    protected virtual void Release(){ // free again
        holding = false;
        foreach(var p in players)if(p)p.forceWalk = Vector2.zero;
        GameManager.Instance.ui.Dialogue(null);
    }
}

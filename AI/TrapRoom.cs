using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat fires the traps and moves the player a step, till the player leaves by another door (AI/CHANGELOG.md)
public class TrapRoom : RoomEvent{
    [System.Serializable]
    public class Trap{
        [Tooltip("What it does when chat fires it, e.g. a spike's Animator.Play")]
        public UnityEngine.Events.UnityEvent fire;
        [Tooltip("Seconds before chat can fire it again")]
        [Min(0)] public float cooldown = 3;
        [System.NonSerialized] public float ready;
    }
    [Tooltip("Chat fires them by number: \"trap 1\" is the first")]
    public List<Trap> traps = new();
    [Tooltip("Seconds a \"go up\" walks the player")]
    [Min(0)] public float stepTime = .3f;
    [Tooltip("Seconds between chat's steps")]
    [Min(0)] public float stepCooldown = 1;
    [Tooltip("Leaving: the player is this near a door when it goes through")]
    public float doorRange = 2;
    [Tooltip("Chat's words: fire a trap, move the player")]
    public string trapWord = "trap", goWord = "go";
    [PlayModeOnly] public bool cleared;
    static TrapRoom inside; // the one the player is in
    RoomTrigger cameIn;
    float nextStep;
    static readonly Dictionary<string,Vector2> ways = new(){{"up",Vector2.up},{"down",Vector2.down},{"left",Vector2.left},{"right",Vector2.right}};

    protected override void Enter(){
        cameIn = Door();
        if(!cleared)inside = this;
    }
    protected override void Leave(){
        if(inside==this)inside = null;
        GameManager.Instance.player.forceWalk = Vector2.zero;
        var d = Door();
        if(d!=null && cameIn!=null && d!=cameIn)cleared = true;
    }
    RoomTrigger Door(){ // the door the player stands at, or null
        var p = GameManager.Instance.player.center;
        foreach(var t in GetComponentsInChildren<RoomTrigger>(true))if(Vector2.Distance(t.transform.position, p)<doorRange)return t;
        return null;
    }
    // Chat.addToDB
    public static void Read(string[] words){
        if(inside==null || words.Length!=2)return;
        var w = words[1].ToLowerInvariant();
        if(words[0].ToLowerInvariant()==inside.trapWord && int.TryParse(w, out int n))inside.Fire(n-1);
        if(words[0].ToLowerInvariant()==inside.goWord && ways.TryGetValue(w, out var way))inside.Step(way);
    }
    void Fire(int i){
        if(i<0 || i>=traps.Count || traps[i].ready>Time.time)return;
        traps[i].ready = Time.time+traps[i].cooldown;
        traps[i].fire.Invoke();
    }
    void Step(Vector2 way){
        if(nextStep>Time.time)return;
        nextStep = Time.time+stepCooldown;
        StartCoroutine(Walk(way));
    }
    IEnumerator Walk(Vector2 way){
        var p = GameManager.Instance.player;
        p.forceWalk = way;
        yield return new WaitForSeconds(stepTime);
        p.forceWalk = Vector2.zero;
    }
}

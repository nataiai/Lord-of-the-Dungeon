using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat skills: a skill word in chat (berserk, inv, quake...) is a vote. Enough different chatters within 20 s: it casts.
// Need = crowdNeed x sqrt(chatters with a command in the last 2 min), at least 1. Settings: Summondb > Berserk ... Earthquake,
// Experimental > Chat. Made by GameManager.Start; Chat.addToDB sends it every command; UI > Chat Text shows Text()
public class ChatSkills : MonoBehaviour
{
    public static ChatSkills Instance;
    class Vote{public float end; public int need; public List<string> voters = new();}
    readonly Dictionary<ChatType,Vote> votes = new();
    readonly Dictionary<string,float> lastCommand = new(); // per chatter
    string castLine;
    float castEnd;
    static BuffSkill[] skills => GameManager.Instance.summondb.skills;

    void Awake(){
        Instance = this;
        Debug.Assert(Need(2,1)==1 && Need(3,1)==2 && Need(13,1)==4 && Need(100,1)==10 && Need(50,0)==1);
    }
    void Update(){ // test keys 1-6: one voter, "keys"
        var k = UnityEngine.InputSystem.Keyboard.current;
        if(!Experimental.I.skillKeys || k==null)return;
        for(int i=0;i<6;i++)if(k[UnityEngine.InputSystem.Key.Digit1+i].wasPressedThisFrame)AddVote("keys", skills[i].chatType);
    }

    // Chat.addToDB: any command makes the chatter active; skill words vote
    public void Command(string user, ChatType type){
        lastCommand[user] = Time.time;
        if(type>ChatType.potion)AddVote(user, type);
    }
    static int Need(int active, float crowd) => Mathf.Max(1, Mathf.RoundToInt(crowd*Mathf.Sqrt(active)));
    int Active(){int n = 0; foreach(var t in lastCommand.Values)if(t>Time.time-120)n++; return n;}

    // a vote; casts when enough chatters voted. Ignored (not kept) while on cooldown or it can't be cast
    void AddVote(string user, ChatType type){
        var s = System.Array.Find(skills, x=>x.chatType==type);
        if(!Experimental.I.chatSkills || s==null || !s.isReady)return;
        if(type==ChatType.earthquake && Enemies().Count==0)return; // it would only stun the player
        if(!votes.TryGetValue(type, out var v) || v.end<Time.time)votes[type] = v = new Vote{end = Time.time+20, need = Need(Active(), Experimental.I.crowdNeed)};
        if(v.voters.Contains(user))return;
        v.voters.Add(user);
        if(v.voters.Count<v.need)return;
        votes.Remove(type);
        s.Call();
        castLine = v.voters[0]+(v.voters.Count>1 ? " +"+(v.voters.Count-1) : "")+": "+type+"!";
        castEnd = Time.time+4;
        var p = GameManager.Instance.player;
        if(type==ChatType.earthquake){Earthquake(s, p); return;}
        s.buff.CopyTo(p.gameObject);
        if(s.buff.type.HasFlag(BuffType.floating) && !p.GetComponent<Floating>())p.gameObject.AddComponent<Floating>();
        var body = s.buff.type.HasFlag(BuffType.berserk) ? SpriteCopy.Body(p) : null;
        if(body && !body.transform.Find("berserk")) // red look while berserk, for now
            SpriteCopy.Make("berserk", body, new Color(1,0,0,.5f), body.sortingOrder+1, ()=>p.Has(BuffType.berserk));
    }

    // the cast line, then a tally line per open vote
    public string Text(){
        var lines = new List<string>();
        if(castEnd>Time.time)lines.Add(castLine);
        foreach(var s in skills)if(votes.TryGetValue(s.chatType, out var v) && v.end>=Time.time)
            lines.Add(s.chatType+" "+v.voters.Count+"/"+v.need+" +"+v.voters[v.voters.Count-1]+" "+Mathf.RoundToInt(v.end-Time.time)+"s");
        return string.Join("\n", lines);
    }

    static List<Enemy> Enemies(){ // in the current room, no chests
        var list = new List<Enemy>(GameManager.Instance.currentRoom.GetComponentsInChildren<Enemy>());
        list.RemoveAll(e=>e is Chest || e.isDead);
        return list;
    }
    // stuns the room's enemies and the player (not if invincible or floating), then shakes them
    void Earthquake(BuffSkill s, Player p){
        var shaken = new List<Character>(Enemies());
        foreach(var e in shaken)s.buff.CopyTo(e.gameObject);
        bool immune = p.Has(BuffType.invincible) || p.Has(BuffType.floating) || Experimental.I.enableInvincible && p.isInvincible;
        if(!immune){s.buff.CopyTo(p.gameObject); shaken.Add(p);}
        StartCoroutine(Shake(shaken, s));
    }
    IEnumerator Shake(List<Character> shaken, BuffSkill s){
        for(int i=0;i<s.shakes;i++){
            if(i>0)yield return new WaitForSeconds(s.shakeTime/s.shakes);
            foreach(var c in shaken)if(c!=null && !c.isDead)c.receiveKnockback((Vector2)c.transform.position-Random.insideUnitCircle, s.knockback);
        }
    }
}

// a floating player: lifted up over its shadow, back down right when the floating buff ends
public class Floating : MonoBehaviour
{
    Character c;
    Transform shadow;
    float up, lift; // up: 0 = on the ground, 1 = at full height

    // Player.Update: knockback slows down less in the air
    public static float Friction(Character c) => c.Has(BuffType.floating) ? GameManager.Instance.summondb.floating.friction : 1;

    void Start(){c = GetComponent<Character>(); shadow = SpriteCopy.Shadow(SpriteCopy.Body(c)).transform;}
    void LateUpdate(){
        var s = GameManager.Instance.summondb.floating;
        float rise = Mathf.Max(s.riseTime,.01f), left = c.BuffLeft(BuffType.floating);
        up = Mathf.Min(up+Time.deltaTime/rise, left/rise, 1);
        float h = s.height*Mathf.SmoothStep(0,1,up);
        transform.position += Vector3.up*(h-lift);
        lift = h;
        Debug.Assert(left>0 || lift==0); // on the ground when it ends
        shadow.position = shadow.parent.position + Vector3.down*lift;
        if(left<=0){Destroy(shadow.gameObject); Destroy(this);}
    }
}

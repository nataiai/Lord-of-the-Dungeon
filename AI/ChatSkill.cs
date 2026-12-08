using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat skills: chat types a skill's word ("ber" works: Experimental.skillMinLetters). One class per skill below, a Summondb field each.
// A crowd vote: it casts when need chatters typed it within Experimental.voteTime (crowdNeed), on every player.
// On/off: Experimental.chatSkills
[System.Serializable]
public class ChatSkill : Skill{
    public BuffEffect.Buff buff = new();
    public List<string> votes {get;} = new(); // the open vote: one per chatter, [0] opened it
    public float until {get; private set;}
    public int need {get; private set;}
    public List<string> castBy {get; private set;} = new(); // the votes of its last cast (UI.chatText)
    public float castAt {get; private set;}
    static Dictionary<string,float> seen = new(); // chatter: their last command
    public ChatSkill(){cooldown = 60; lastUse = Mathf.NegativeInfinity;} // ready at start (Skill.Start never runs)
    // what it does: Cast(p) on every player. A skill can change either
    public virtual void Cast(){foreach(var p in GameManager.Instance.players)Cast(p);}
    public virtual void Cast(Player p){buff.CopyTo(p.gameObject);} // its buff on one player
    public virtual bool CanCast()=>true; // false: no votes
    public bool isVoting => votes.Count>0 && Time.time<until;

    // Chat.addToDB: a command makes the chatter active; a skill word is a vote
    public static void Read(ChatSkill[] skills, string username, ChatType type, string msg){
        var s = System.Array.Find(skills, x=>x.chatType==type);
        if(s!=null && msg.Trim().Length<Experimental.I.skillMinLetters)return; // "b" or "i" alone: no vote, no command
        if(type!=ChatType.invalid)seen[username] = Time.time;
        if(s!=null)s.Vote(username);
    }
    // one chatter's vote (Read, Keys). On cooldown: no votes
    public void Vote(string username){
        if(!Experimental.I.chatSkills || !isReady || !CanCast())return;
        if(Time.time>until)votes.Clear(); // time up: no cast, no cooldown used
        if(votes.Contains(username))return;
        if(votes.Count==0){until = Time.time+Experimental.I.voteTime; need = Need();}
        votes.Add(username);
        if(votes.Count<need)return;
        Call();
        Cast();
        castBy = new(votes); castAt = Time.time;
        votes.Clear();
    }
    // Experimental.voteNeed, or crowdNeed x sqrt(chatters with a command in the last activeTime), at least 1
    static int Need(){
        if(Experimental.I.voteNeed>0)return Experimental.I.voteNeed; // set by hand
        int active = 0;
        foreach(var t in seen.Values)if(t>Time.time-Experimental.I.activeTime)active++;
        return Mathf.Max(1, Mathf.RoundToInt(Experimental.I.crowdNeed*Mathf.Sqrt(active)));
    }
    // GameManager.Update: number keys vote, like one chatter named keys (Experimental.skillKeys)
    public static void Keys(ChatSkill[] skills){
        var keys = UnityEngine.InputSystem.Keyboard.current;
        if(!Experimental.I.skillKeys || keys==null)return;
        for(int i=0;i<skills.Length && i<9;i++)
            if(keys[UnityEngine.InputSystem.Key.Digit1+i].wasPressedThisFrame)skills[i].Vote("keys");
    }
}

// attack x fullHPDamage at full HP up to x noHPDamage at 0 HP (Weapon.Damage), no healing (Character.Heal)
[System.Serializable]
public class Berserk : ChatSkill{
    [Tooltip("Attack x this at full HP")]
    public float fullHPDamage = 2;
    [Tooltip("Attack x this at 0 HP; in between, by HP")]
    public float noHPDamage = 4;
    [Tooltip("The copy on top of the player, for now (AI/SpriteCopy.cs: the Animator keeps the sprite's own color)")]
    public Color color = new(1,0,0,.5f);
    public Berserk(){chatType = ChatType.berserk; buff = new(){type = BuffType.berserk, duration = 15};}
    public static float Damage(Character by){
        var b = GameManager.Instance.summondb.berserk;
        return by.Has(BuffType.berserk) ? Mathf.Lerp(b.noHPDamage, b.fullHPDamage, (float)by.HP/by.maxHP) : 1;
    }
    public override void Cast(Player p){
        var body = p.Has(BuffType.berserk) ? null : SpriteCopy.Body(p); // cast again: still one copy
        base.Cast(p);
        if(body)p.StartCoroutine(Red(SpriteCopy.Make("berserk", body, body.transform.parent, color, body.sortingOrder+1), p));
    }
    IEnumerator Red(SpriteCopy red, Player p){ // on top while it lasts
        yield return new WaitWhile(()=>p.Has(BuffType.berserk));
        Object.Destroy(red.gameObject);
    }
}
// no damage, no knockback (Player.TakeHit)
[System.Serializable]
public class Invincible : ChatSkill{
    public Invincible(){chatType = ChatType.invincible; buff = new(){type = BuffType.invincible, duration = 10};}
}
// blocks magic damage (Player.recieveDamage). Enemy data > isMagical: its touch is magic
[System.Serializable]
public class MagicShield : ChatSkill{
    public MagicShield(){chatType = ChatType.magicShield; buff = new(){type = BuffType.magicShield, duration = 15};}
}
// blocks physical damage (Player.recieveDamage)
[System.Serializable]
public class PhysicalShield : ChatSkill{
    public PhysicalShield(){chatType = ChatType.physicalShield; buff = new(){type = BuffType.physicalShield, duration = 15};}
}
// holes don't take the player (Map/Hole.cs); if it ends over a hole, the player falls. Earthquakes don't shake it
// The player floats up, a shadow stays below (like a thrown weapon's). Knockback slides further (friction)
[System.Serializable]
public class Floating : ChatSkill{
    [Tooltip("How high the player floats above its shadow")]
    public float height = 1;
    [Tooltip("Seconds to float up, and to come down before it ends")]
    public float riseTime = 1;
    [Tooltip("How fast knockback slows down while floating, x the ground's: 1 = like the ground, 0 = no friction (slides until the stun ends)")]
    public float friction = .2f;
    HashSet<Player> up = new(); float ends; // the players lifted now; when it ends (one cast lifts them all)
    public Floating(){chatType = ChatType.floating; cooldown = 30; buff = new(){type = BuffType.floating, duration = 10};}
    // Player.Update: knockback slows down less in the air
    public static float Friction(Character c)=>c.Has(BuffType.floating) ? GameManager.Instance.summondb.floating.friction : 1;
    public override void Cast(Player p){
        if(!p.bodyCollider.enabled)return; // it falls (Hole): its Respawn would undo the lift
        base.Cast(p);
        ends = Time.time+buff.duration;
        p.rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // so it falls when the float ends over a hole
        if(!up.Contains(p))p.StartCoroutine(Lift(p));
    }
    IEnumerator Lift(Player p){
        var body = SpriteCopy.Body(p);
        if(body==null)yield break;
        up.Add(p);
        var shadow = SpriteCopy.Shadow(body, body.transform.parent, true);
        float rise = Mathf.Max(riseTime,.01f), t = 0, h = 0, left = 1; // t: 0 = on the ground, 1 = up
        while(left>0){
            left = p.Has(BuffType.floating) ? ends-Time.time : 0;
            if(left==0 && ends>Time.time)break; // taken off early (Player.Died moved it): no landing
            t = Mathf.Min(Mathf.MoveTowards(t, 1, Time.deltaTime/rise), left/rise); // up at the start, lands as it ends
            float was = h;
            h = height*Mathf.SmoothStep(0, 1, t);
            p.rb.position += Vector2.up*(h-was); // the player, not its sprite: the Animator moves that
            shadow.offset = Vector3.down*h;
            yield return null;
        }
        Object.Destroy(shadow.gameObject);
        up.Remove(p);
    }
}
// earthquake / quake: shakes push every enemy (chat's and chests too) and every player at once, each a random way;
// its first shake stuns it. Not a player while invincible (buff or the frames after a hit) or floating.
[System.Serializable]
public class Earthquake : ChatSkill{
    [Tooltip("How hard each shake pushes the enemies and the players, each a random way")]
    public float knockback = 6;
    [Tooltip("How many shakes: all pushed at once, the first right away")]
    public int shakes = 30;
    [Tooltip("Seconds the shakes are spread over")]
    public float shakeTime = 1.5f;
    public Earthquake(){chatType = ChatType.earthquake; cooldown = 45; buff = new(){type = BuffType.stun, duration = 3};}
    public override bool CanCast()=>!Experimental.I.quakeNeedsEnemies || Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length>0;
    public override void Cast()=>GameManager.Instance.StartCoroutine(Shake()); // once for all, not per player
    IEnumerator Shake(){
        for(int i=0;i<shakes;i++){
            var shaken = new List<Character>(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)); // only the room you're in is on
            foreach(var p in GameManager.Instance.players)if(!p.immune && !p.Has(BuffType.floating))shaken.Add(p);
            foreach(var c in shaken){
                if(!c.Has(buff.type))buff.CopyTo(c.gameObject); // stunned from its first shake (one that spawns now too)
                c.receiveKnockback((Vector2)c.transform.position-Random.insideUnitCircle.normalized, knockback);
            }
            yield return new WaitForSeconds(shakeTime/shakes);
        }
    }
}

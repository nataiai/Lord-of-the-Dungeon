using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat votes the player's right hand (AI/CHANGELOG.md > Weapon room)
public class WeaponRoom : RoomEvent{
    [Tooltip("What chat picks from, in vote order (vote 1, vote 2...)")]
    public List<Weapon> weapons = new();
    [Tooltip("One spot per weapon (a SpriteRenderer, e.g. a pedestal): shows it; the streamer votes by standing on it")]
    public List<SpriteRenderer> spots = new();
    [Tooltip("Where the old weapon drops when the winner has no spot")]
    public Transform dropAt;
    [Tooltip("Seconds chat votes")]
    [Min(1)] public float voteTime = 30;
    [Tooltip("Seconds the player can't walk after coming in (0 = free)")]
    [Min(0)] public float stunTime = 3;
    [Tooltip("How near a spot the streamer stands to vote for it")]
    public float spotRange = 1;
    [Tooltip("Walking to the winner: closer than this is there")]
    public float reach = .3f;
    [Tooltip("Walking to the winner: stuck this long, it's given anyway")]
    public float walkTime = 5;
    [Tooltip("When chat has picked, e.g. the exit Door's OpenDoor")]
    public UnityEngine.Events.UnityEvent onVoted;
    ChatVote vote;
    bool done;

    protected override void Enter(){
        if(done || weapons.Count==0)return;
        vote = new ChatVote(weapons.ConvertAll(w=>w.name.ToLowerInvariant()), voteTime);
        new BuffEffect.Buff{type = BuffType.stun, duration = stunTime}.CopyTo(GameManager.Instance.player.gameObject);
        for(int i=0;i<spots.Count && i<weapons.Count;i++)if(spots[i])spots[i].sprite = weapons[i].uiWep;
        StartCoroutine(Pick());
    }
    protected override void Leave(){ // before the pick: it starts again next time
        vote?.Close();
        GameManager.Instance.player.forceWalk = Vector2.zero;
    }
    IEnumerator Pick(){
        yield return new WaitForSeconds(voteTime);
        var p = GameManager.Instance.player;
        int at = spots.FindIndex(s=>s && Vector2.Distance(s.transform.position, p.center)<spotRange);
        if(at>=0 && at<weapons.Count)vote.Add("(streamer)", at); // "(" isn't in Twitch names
        int win = vote.Winner();
        vote.Close();
        var spot = win<spots.Count && spots[win] ? spots[win].transform : null;
        for(float t=0; spot && t<walkTime && Vector2.Distance(p.center, spot.position)>reach; t+=Time.deltaTime){
            p.forceWalk = PathFinding.Direction(p.center, spot.position, GameManager.Instance.currentRoom.bounds, p.bodyCollider);
            yield return null;
        }
        p.forceWalk = Vector2.zero;
        Take(p, win, spot ? spot : dropAt ? dropAt : p.transform);
    }
    void Take(Player p, int win, Transform at){
        var hand = p.rWeapon;
        if(hand.weapon!=null && hand.weapon!=PrefabDatabase.Instance.fist)Loot.Drop(null, hand.weapon, at);
        hand.weapon = weapons[win]; hand.chatFixed = true;
        done = true;
        for(int i=0;i<spots.Count;i++)if(spots[i]){
            if(i!=win && i<weapons.Count && !Experimental.I.destroyUnpicked)Loot.Drop(null, weapons[i], spots[i].transform);
            spots[i].sprite = null;
        }
        GameManager.Instance.ui.UpdateWeap();
        onVoted.Invoke();
    }
}

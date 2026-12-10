using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat votes which door opens: the others stay shut while the player is in the room (AI/CHANGELOG.md)
public class DoorVote : RoomEvent{
    [Tooltip("The doors chat picks from, in vote order (vote 1, vote 2...); the word is the Door's name")]
    public List<Door> doors = new();
    [Tooltip("Seconds chat votes")]
    [Min(1)] public float voteTime = 15;
    ChatVote vote;
    bool done;
    List<Door> open = new(); // the doors voted on
    readonly List<Door> shut = new(); // closed by the vote

    protected override void Enter(){
        if(done)return;
        open = doors.FindAll(d=>!Lock.IsLocked(d.keyId)); // a locked door needs its key, not votes
        if(open.Count<2)return;
        foreach(var d in open)if(d.isOpen){d.CloseDoor(); shut.Add(d);}
        vote = new ChatVote(open.ConvertAll(d=>d.name.ToLowerInvariant()), voteTime);
        StartCoroutine(Pick());
    }
    protected override void Leave(){
        vote?.Close();
        foreach(var d in shut)if(d)d.OpenNow();
        shut.Clear();
    }
    IEnumerator Pick(){
        yield return new WaitForSeconds(voteTime);
        var e = GetComponentInChildren<EventAllEnemiesDefeated>();
        yield return new WaitUntil(()=>e==null || e.IsConditionTrue()); // enemies first (DungeonRoom.Trap)
        int win = vote.Winner();
        vote.Close();
        done = true;
        open[win].OpenDoor();
        shut.Remove(open[win]);
    }
}

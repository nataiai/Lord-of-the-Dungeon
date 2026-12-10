using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What a kind of room does while the player is in it: a component on the room, next to its DungeonRoom.
// Only the room the player is in is on, so Enter runs when the player comes in and Leave when it leaves.
// A new kind of room: a child of this with its RoomType, Enter and Leave (AI/VersusRoom.cs)
[RequireComponent(typeof(DungeonRoom))]
public abstract class RoomEvent : MonoBehaviour{
    protected abstract RoomType kind {get;} // its room's Room Type: the music, where DungeonGen puts it
    bool inside; // Enter ran, Leave not yet

    void Reset()=>GetComponent<DungeonRoom>().roomType = kind; // added in the editor
    void OnEnable()=>StartCoroutine(In());
    IEnumerator In(){ // a frame later: the room before has left, and at the start the game is ready
        yield return null;
        inside = true;
        Enter();
    }
    void OnDisable(){if(inside){inside = false; Leave();}}
    protected abstract void Enter();
    protected abstract void Leave();
}

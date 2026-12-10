using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What a room does while the player is in it (AI/VersusRoom.cs)
public abstract class RoomEvent : MonoBehaviour{
    bool inside; // Enter ran, Leave not yet

    protected virtual void OnEnable()=>StartCoroutine(In());
    IEnumerator In(){ // a frame later: the room before has left, and at the start the game is ready
        yield return null;
        inside = true;
        Enter();
    }
    protected virtual void OnDisable(){if(inside){inside = false; Leave();}}
    protected abstract void Enter();
    protected abstract void Leave();
}

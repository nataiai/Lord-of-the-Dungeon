using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Step on it and press a weapon button: every player comes back here after a death, until another one is chosen
[RequireComponent(typeof(Collider2D))]
public class RespawnPoint : MonoBehaviour
{
    [Tooltip("Shown only while this is the chosen one (a flame, a glow). Empty: nothing")]
    public GameObject chosenLook;
    [Tooltip("Co-op: they come back this far apart, side by side")]
    public float spacing = 1;
    readonly List<Player> inside = new();
    GameManager gm => GameManager.Instance;
    bool chosen => gm.respawnPos==(Vector2)transform.position; // by place: resetOnDeath makes a new object here

    void Reset()=>GetComponent<Collider2D>().isTrigger = true; // added in the editor
    void OnDisable()=>inside.Clear();
    void OnTriggerEnter2D(Collider2D other){
        if(!other.TryGetComponent(out Player p))return;
        inside.Add(p);
        Pressed(p); // a button held on the way in doesn't count
        if(!chosen)gm.ui.ShowText(gm.ui.respawnAsk);
    }
    void OnTriggerExit2D(Collider2D other){if(other.TryGetComponent(out Player p))inside.Remove(p);}
    void Update(){
        if(chosenLook)chosenLook.SetActive(chosen);
        foreach(var p in inside)if(Pressed(p) && !chosen)Choose();
    }
    static bool Pressed(Player p){
        bool left = p.controller.attackLeft.isPressedOnce("respawn");
        return p.controller.attackRight.isPressedOnce("respawn") || left;
    }
    void Choose(){
        gm.SetRespawn(GetComponentInParent<DungeonRoom>(), transform.position, spacing);
        gm.ui.ShowText(gm.ui.respawnSet);
    }
}

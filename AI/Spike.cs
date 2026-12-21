using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Painted spikes (AI/FloorTiles.cs): hurt whoever stands on them while they're up
public class Spike : MonoBehaviour
{
    [PlayModeOnly] public SpikeTiles set;
    [PlayModeOnly] public UnityEngine.Tilemaps.Tilemap map; // where they're painted
    Collider2D col;
    int shown; // which of set.tiles
    float nextFrame;
    readonly Dictionary<Character,float> nextHit = new();
    int up => set.tiles.Length-1;

    void Start(){
        col = GetComponent<Collider2D>();
        foreach(var t in set.tiles)if(t)map.SwapTile(t, set.tiles[0]);
        col.enabled = shown==up;
    }
    void Update(){
        int to = Time.time%(set.downTime+set.upTime)<set.downTime ? 0 : up;
        if(shown==to || Time.time<nextFrame)return;
        int next = shown + (to>shown ? 1 : -1);
        map.SwapTile(set.tiles[shown], set.tiles[next]);
        shown = next;
        nextFrame = Time.time+set.frameTime;
        col.enabled = shown==up;
    }
    void OnTriggerStay2D(Collider2D other){
        if(!other.TryGetComponent(out Character c) || c.ignoresFloor)return;
        if(c is Enemy e && (!e.fights || !set.hurtsEnemies))return;
        if(nextHit.TryGetValue(c, out float t) && t>Time.time)return;
        nextHit[c] = Time.time+set.cooldown;
        c.TakeHit(null, null, set.damage, map.GetCellCenterWorld(map.WorldToCell(c.center)), set.knockback);
    }
}

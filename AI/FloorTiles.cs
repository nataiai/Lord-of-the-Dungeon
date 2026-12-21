using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Tiles that act as walls, holes or spikes wherever they're painted, e.g. on Ground (PrefabDatabase > Floor Tiles)
[System.Serializable]
public class FloorTiles{
    [Tooltip("Tiles that block like a wall")]
    public UnityEngine.Tilemaps.TileBase[] walls = {};
    [Tooltip("The room's tilemap with the wall collider: painted walls are added there, unseen. No such tilemap: a hidden one is made")]
    public string wallMap = "InvisibleWall";
    [Tooltip("Tiles to fall in. The area is the sprite's Custom Physics Shape: a whole tile, a half, a corner")]
    public UnityEngine.Tilemaps.TileBase[] holes = {};
    public SpikeTiles[] spikes = {};

    public void Fill(DungeonRoom r){ // DungeonMap.Start
        var maps = System.Array.FindAll(r.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true),
            m=>m.GetComponentInParent<DungeonRoom>(true)==r); // not of a room inside it
        var wall = System.Array.Find(maps, m=>m.name==wallMap);
        foreach(var map in maps){
            if(map==wall || map.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>())continue; // has its own
            Copy(map, walls, "Walls", wall);
            var hole = Copy(map, holes, "Holes");
            if(hole){hole.isTrigger = true; hole.gameObject.AddComponent<Hole>();}
            foreach(var s in spikes){
                var col = Copy(map, s.tiles, "Spikes");
                if(!col)continue;
                col.isTrigger = true;
                var spike = col.gameObject.AddComponent<Spike>();
                spike.set = s;
                spike.map = map;
            }
        }
    }
    // these tiles of `from` on `to` (none: a new one), unseen, with a collider. null: none painted
    static UnityEngine.Tilemaps.TilemapCollider2D Copy(UnityEngine.Tilemaps.Tilemap from, UnityEngine.Tilemaps.TileBase[] tiles, string name, UnityEngine.Tilemaps.Tilemap to=null){
        foreach(var cell in from.cellBounds.allPositionsWithin){
            var tile = from.GetTile(cell);
            if(!tile || System.Array.IndexOf(tiles, tile)<0)continue;
            if(!to){
                to = new GameObject(name){layer = from.gameObject.layer}.AddComponent<UnityEngine.Tilemaps.Tilemap>();
                to.transform.SetParent(from.transform.parent, false);
                to.transform.SetLocalPositionAndRotation(from.transform.localPosition, from.transform.localRotation);
                to.transform.localScale = from.transform.localScale;
                to.tileAnchor = from.tileAnchor;
            }
            if(to.HasTile(cell))continue; // painted by hand
            to.SetTile(new UnityEngine.Tilemaps.TileChangeData(cell, tile, Color.clear, from.GetTransformMatrix(cell)), true); // flipped, turned too
        }
        if(!to)return null;
        return to.TryGetComponent(out UnityEngine.Tilemaps.TilemapCollider2D col) ? col : to.gameObject.AddComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
    }
}

[System.Serializable]
public class SpikeTiles{
    [Tooltip("Down first, up last, the frames between them in the middle. Only one: always up. Paint any of them")]
    public UnityEngine.Tilemaps.TileBase[] tiles = {};
    [Tooltip("Seconds down, then up")]
    public float downTime = 2, upTime = 1;
    [Tooltip("Seconds each frame shows while it moves")]
    public float frameTime = .05f;
    public int damage = 1;
    public float knockback = 3;
    [Tooltip("Seconds before it hurts the same one again")]
    public float cooldown = 1;
    public bool hurtsEnemies = true;
}

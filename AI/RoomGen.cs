using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A room's settings for the map (AI/DungeonGen.cs) and its random enemies: DungeonRoom > Gen
[System.Serializable]
public class RoomGen{
    [Tooltip("procGenTiers: lower tiers are placed first, each joins the tier before it (1.5: a junction between 1 and 2)")]
    public float tier = 1;
    [Tooltip("procGenTiers: this many of this room, at least (placed first, past the tier's quota too) and at most, copies included. Rooms paired by hand: the first room's, at most 1")]
    public IntRange amount = new(){min = 0, max = 1};
    [Tooltip("procGen: the chance it (and each copy) is in the map (1 = always). Rooms paired by hand: each rolls, all must win")]
    [Range(0,1)] public float chance = 1;
    [Tooltip("Random enemies: picked from these (prefabs). Empty: none")]
    public List<Enemy> enemies = new();
    [Tooltip("Random enemies: the spots they may stand on (objects in the room), each used once")]
    public List<Transform> spawnPoints = new();
    [Tooltip("Random enemies: how many, at least and at most (no more than the spots)")]
    public IntRange count = new(){min = 1, max = 3};

    public void Validate(){amount.Fix(); count.Fix();} // DungeonRoom.OnValidate
    // DungeonMap.Start: before the resetOnDeath copies, so a reset brings the same enemies back
    public void Spawn(DungeonRoom room, System.Random rnd){
        if(enemies.Count==0)return;
        var spots = spawnPoints.FindAll(s=>s);
        int n = Mathf.Min(rnd.Next(count.min, count.max+1), spots.Count);
        for(int i=0;i<n;i++){
            int j = rnd.Next(spots.Count);
            room.Spawn(enemies[rnd.Next(enemies.Count)], spots[j].position, 0);
            spots.RemoveAt(j);
        }
    }
}

[System.Serializable]
public class TierQuota{ // DungeonMap.tierQuotas
    public float tier = 1;
    [Tooltip("Rooms of this tier in the map, copies included (an Amount at least may go past it)")]
    [Min(0)] public int quota = 3;
}

[System.Serializable]
public struct IntRange{
    public int min, max;
    public void Fix(){min = Mathf.Max(min,0); max = Mathf.Max(max,min);} // 0 <= min <= max
}

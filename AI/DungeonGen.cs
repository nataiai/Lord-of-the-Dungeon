using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Experimental.procGen: a new map each run from the scene's rooms (AI/CHANGELOG.md > Map)
public static class DungeonGen
{
    static readonly Dictionary<RoomTrigger,Vector2> way = new(); // to where its partner stands in the scene
    static readonly Dictionary<DungeonRoom,int> depth = new(); // doors from the start
    static System.Random rnd = new(); // the seed's, for the enemies too
    static System.Func<RoomTrigger,bool> open;
    static List<List<DungeonRoom>> waiting = new(); // groups not placed yet
    static readonly Dictionary<DungeonRoom,DungeonRoom> made = new(); // a copy: the scene room it's of // tiers: the free doors a room may join
    static List<RoomPlace> kinds; // DungeonMap.roomPlaces. Not there: anywhere, never copied
    static RoomPlace Row(RoomType t)=>kinds.Find(k=>k.type==t);
    static bool Is(List<DungeonRoom> g, Place at)=>g.Exists(r=>Row(r.roomType)?.at==at);
    static bool Lucky(List<DungeonRoom> g, System.Random rnd)=>g.TrueForAll(r=>rnd.NextDouble()<r.gen.chance);

    // DungeonMap.Start, instead of fillTriggerMap
    public static void Make(DungeonMap map){
        int seed = Experimental.I.procGenSeed!=0 ? Experimental.I.procGenSeed : System.Environment.TickCount;
        Debug.Log("DungeonGen seed: "+seed);
        var rnd = new System.Random(seed);
        DungeonGen.rnd = rnd;
        kinds = map.roomPlaces;
        var hand = new HashSet<RoomTrigger>();
        foreach(var t in map.roomTrigger)if(t.pairRoomTriger){hand.Add(t); hand.Add(t.pairRoomTriger);}
        map.fillTriggerMap(); // the scene's pairs give each door its way out
        way.Clear();
        foreach(var t in map.roomTrigger){
            if(hand.Contains(t))continue;
            way[t] = Side(t)*Experimental.I.procGenGap;
            t.pairRoomTriger = null;
        }
        var groups = Groups(map.allRooms);
        var left = new List<List<DungeonRoom>>(); // not lucky: hidden, out of the map
        foreach(var g in groups)if(!g.Contains(GameManager.Instance.initRoom) && !Lucky(g, rnd))left.Add(g);
        groups.RemoveAll(left.Contains);
        var free = new List<RoomTrigger>(); // doors of placed rooms that lead nowhere yet
        var start = groups.Find(g=>g.Contains(GameManager.Instance.initRoom));
        groups.Remove(start);
        depth.Clear();
        made.Clear();
        Add(start, free, 0);
        int count = start.Count;
        var last = groups.FindAll(g=>Is(g, Place.last));
        var rest = groups.Find(g=>!last.Contains(g) && g.Exists(r=>r.roomType==RoomType.rest));
        if(rest!=null)last.Insert(0, rest); // just before the boss
        groups.RemoveAll(last.Contains);
        foreach(var g in last)count += g.Count;
        var ends = groups.FindAll(g=>g.TrueForAll(r=>Row(r.roomType)?.at==Place.deadEnd)); // a dead end inside a junction: not one
        groups.RemoveAll(ends.Contains);
        foreach(var g in ends)count += g.Count;
        waiting = new(groups); waiting.AddRange(last); waiting.AddRange(ends);
        var all = new List<DungeonRoom>(map.allRooms);
        if(Experimental.I.procGenTiers){left.AddRange(Tiers(groups, free, rnd, all, map.tierQuotas)); groups.Clear();}
        var copyable = groups.FindAll(g=>g.Count==1 && Row(g[0].roomType) is RoomPlace k && k.copy && g[0].gen.chance>0);
        for(int i=groups.Count-1;i>0;i--){int j = rnd.Next(i+1); (groups[i],groups[j]) = (groups[j],groups[i]);}
        groups.Sort((a,b)=>Exits(b)-Exits(a)); // more exits first: more room for the rest
        for(bool more=true;more;){ // a room that fits nowhere yet may fit one placed after it
            more = false;
            for(int i=0;i<groups.Count;i++)if(Join(groups[i], free, rnd)){count += groups[i].Count; groups.RemoveAt(i--); more = true;}
        }
        while(count<Experimental.I.procGenRooms && copyable.Count>0){
            int i = rnd.Next(copyable.Count);
            if(!Lucky(copyable[i], rnd))continue; // a copy too
            var c = Copy(copyable[i][0]);
            if(Join(new List<DungeonRoom>{c}, free, rnd)){all.Add(c); count++; continue;}
            Object.DestroyImmediate(c.gameObject);
            copyable.RemoveAt(i); // fits nowhere
        }
        foreach(var g in last)if(!Join(g, free, rnd, far:true))left.Add(g);
        foreach(var g in ends)if(!Join(g, free, rnd, end:true))left.Add(g); // after the boss
        left.AddRange(groups);
        foreach(var g in left)all.RemoveAll(g.Contains);
        foreach(var r in map.allRooms){ // each room's Amount at least, copies included
            int n = all.FindAll(x=>x==r || made.TryGetValue(x, out var o) && o==r).Count;
            if(n<r.gen.amount.min)Debug.LogWarning("DungeonGen: "+r.name+" "+n+"/"+r.gen.amount.min+" (Amount at least)");
        }
        map.allRooms = all.ToArray();
        map.roomTrigger = Object.FindObjectsByType<RoomTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var t in map.roomTrigger){
            var wall = t.transform.Find("Wall");
            if(wall && !t.pairRoomTriger)wall.gameObject.SetActive(true);
        }
    }
    // moves g so one of its doors meets a free one and pairs them. false: none of its doors faces a free one
    // end: a dead end, its other doors stay shut
    static bool Join(List<DungeonRoom> g, List<RoomTrigger> free, System.Random rnd, bool far = false, bool end = false){
        var fits = new List<RoomTrigger[]>();
        foreach(var a in free)if(open==null || open(a))foreach(var r in g)foreach(var b in Doors(r))
            if(!b.pairRoomTriger && way.TryGetValue(b, out var back) && Vector2.Dot(way[a].normalized, back.normalized)<-.9f)fits.Add(new[]{a,b}); // b faces a
        foreach(var r in g)if(Row(r.roomType) is RoomPlace k && k.at==Place.after)fits.RemoveAll(p=>p[0].room.roomType!=k.after);
        if(fits.Count==0)return false;
        int most = 0;
        foreach(var p in fits)most = Mathf.Max(most, depth[p[0].room]);
        if(far)fits.RemoveAll(p=>depth[p[0].room]<most);
        int Need(RoomTrigger a){ // rooms still to place that could only use an exit facing like a
            int n = 0;
            foreach(var w in waiting)if(w!=g)foreach(var r in w)foreach(var b in Doors(r))
                if(!b.pairRoomTriger && way.TryGetValue(b, out var v) && Vector2.Dot(way[a].normalized, v.normalized)<-.9f)n++;
            return n;
        }
        int least = int.MaxValue;
        foreach(var p in fits)least = Mathf.Min(least, Need(p[0]));
        fits.RemoveAll(p=>Need(p[0])>least); // takes the exit the others need least
        var f = fits[rnd.Next(fits.Count)];
        Vector3 move = f[0].transform.position + (Vector3)way[f[0]] - f[1].transform.position;
        foreach(var r in g)if(!g.Contains(r.transform.parent ? r.transform.parent.GetComponentInParent<DungeonRoom>() : null))r.transform.position += move; // a room inside one moves with it
        foreach(var r in g)if(r.spawner)r.spawner.bounds.center += move; // set at Awake, before the move
        RoomTrigger.Connect(f[0], f[1]);
        free.Remove(f[0]);
        waiting.Remove(g);
        Add(g, end ? new List<RoomTrigger>() : free, depth[f[0].room]+1);
        return true;
    }
    // procGenTiers: tier by tier, lowest first; each joins its own tier or the one placed before. Returns the rooms left out
    static List<List<DungeonRoom>> Tiers(List<List<DungeonRoom>> groups, List<RoomTrigger> free, System.Random rnd, List<DungeonRoom> all, List<TierQuota> quotas){
        var unused = new List<List<DungeonRoom>>(groups);
        var tiers = new SortedSet<float>();
        foreach(var g in groups)tiers.Add(g[0].gen.tier);
        float before = float.MinValue;
        foreach(var t in tiers){
            open = a=>a.room.gen.tier<=t && a.room.gen.tier>=before;
            var pool = groups.FindAll(g=>g[0].gen.tier==t);
            var left = new Dictionary<List<DungeonRoom>,int>();
            int sum = 0;
            foreach(var g in pool){left[g] = g.Count==1 ? g[0].gen.amount.max : 1; sum += left[g];}
            var q = quotas.Find(x=>x.tier==t);
            int quota = q!=null ? q.quota : sum, n = 0;
            foreach(var g in pool){ // each room's at least, past the quota too
                int least = g[0].gen.amount.min;
                for(int i=0;i<least && left[g]>0;i++){
                    if(Put(g, free, rnd, all, unused))n++;
                    left[g]--;
                }
            }
            var pick = pool.FindAll(g=>left[g]>0);
            while(n<quota && pick.Count>0){
                var g = pick[rnd.Next(pick.Count)];
                bool lucky = Lucky(g, rnd);
                if(lucky && Put(g, free, rnd, all, unused))n++;
                else if(lucky){pick.Remove(g); continue;} // fits nowhere
                if(--left[g]<=0)pick.Remove(g);
            }
            if(n>0)before = t;
        }
        open = null;
        return unused;
    }
    // the room itself the first time, then a copy of it
    static bool Put(List<DungeonRoom> g, List<RoomTrigger> free, System.Random rnd, List<DungeonRoom> all, List<List<DungeonRoom>> unused){
        if(unused.Contains(g)){if(!Join(g, free, rnd))return false; unused.Remove(g); return true;}
        var c = Copy(g[0]);
        if(Join(new List<DungeonRoom>{c}, free, rnd)){all.Add(c); return true;}
        Object.DestroyImmediate(c.gameObject);
        return false;
    }
    public static void SpawnEnemies(DungeonMap map){foreach(var r in map.allRooms)r.gen.Spawn(r, rnd);} // DungeonMap.Start
    static DungeonRoom Copy(DungeonRoom r){ // hidden like r; its doors keep their way out, not their pair
        var c = Object.Instantiate(r, r.transform.parent);
        made[c] = made.TryGetValue(r, out var o) ? o : r;
        var from = new List<RoomTrigger>(Doors(r));
        int i = 0;
        foreach(var t in Doors(c)){
            if(way.TryGetValue(from[i++], out var w))way[t] = w;
            t.pairRoomTriger = null;
        }
        return c;
    }
    static Vector2 Side(RoomTrigger t){ // the room's edge it's on: left, right, up or down
        var b = new Bounds(t.room.transform.position, Vector3.zero);
        bool any = false;
        foreach(var m in t.room.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true)){ // its tiles: right even while it's off (renderers aren't)
            m.CompressBounds();
            var w = new Bounds(m.transform.TransformPoint(m.localBounds.center), Vector3.Scale(m.localBounds.size, m.transform.lossyScale));
            if(!any){b = w; any = true;} else b.Encapsulate(w);
        }
        Vector2 v = t.transform.position - b.center;
        float x = v.x/Mathf.Max(b.extents.x,.01f), y = v.y/Mathf.Max(b.extents.y,.01f);
        return Mathf.Abs(x)>Mathf.Abs(y) ? new Vector2(Mathf.Sign(x),0) : new Vector2(0,Mathf.Sign(y));
    }
    static int Exits(List<DungeonRoom> g){int n = 0; foreach(var r in g)foreach(var t in Doors(r))if(!t.pairRoomTriger)n++; return n;}
    static void Add(List<DungeonRoom> g, List<RoomTrigger> free, int d){
        foreach(var r in g)depth[r] = d;
        foreach(var r in g)foreach(var t in Doors(r))if(!t.pairRoomTriger && way.ContainsKey(t))free.Add(t);
    }
    static List<List<DungeonRoom>> Groups(DungeonRoom[] rooms){ // rooms paired by hand go together
        var all = new List<List<DungeonRoom>>();
        var seen = new HashSet<DungeonRoom>();
        foreach(var r in rooms){
            if(!seen.Add(r))continue;
            var g = new List<DungeonRoom>{r};
            for(int i=0;i<g.Count;i++)foreach(var t in Doors(g[i]))if(t.pairRoomTriger && seen.Add(t.pairRoomTriger.room))g.Add(t.pairRoomTriger.room);
            all.Add(g);
        }
        return all;
    }
    static IEnumerable<RoomTrigger> Doors(DungeonRoom r){ // its own, not those of a room inside it
        foreach(Transform c in r.transform)if(c.TryGetComponent(out RoomTrigger t))yield return t;
    }
}

public enum Place{any, deadEnd, last, after}
[System.Serializable]
public class RoomPlace{
    public RoomType type;
    [Tooltip("any; deadEnd: joined last, nothing behind it; last: most doors from the start; after: behind a room of After")]
    public Place at;
    [Tooltip("Place = after: only at a door of a room of this type")]
    public RoomType after;
    [Tooltip("Copies of it fill the map up to Experimental > procGenRooms")]
    public bool copy;
    public static List<RoomPlace> Defaults()=>new(){
        new(){type = RoomType.enemies, copy = true},
        new(){type = RoomType.traps, copy = true},
        new(){type = RoomType.rest, copy = true}, // the first one: just before the boss
        new(){type = RoomType.treasure, at = Place.deadEnd},
        new(){type = RoomType.boss, at = Place.last},
    };
}

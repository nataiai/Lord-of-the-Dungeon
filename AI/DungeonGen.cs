using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Experimental.procGen: a new map each run from the scene's rooms (AI/CHANGELOG.md > Map)
public static class DungeonGen
{
    static readonly Dictionary<RoomTrigger,Vector2> way = new(); // to where its partner stands in the scene
    static System.Random rnd = new(); // the seed's, for the enemies too
    static readonly Dictionary<DungeonRoom,DungeonRoom> made = new(); // a copy: the scene room it's of
    static List<RoomPlace> kinds; // DungeonMap.roomPlaces. Not there: anywhere, never copied
    static RoomPlace Row(RoomType t)=>kinds.Find(k=>k.type==t);
    static bool Is(List<DungeonRoom> g, Place at)=>g.Exists(r=>Row(r.roomType)?.at==at);
    static bool Lucky(List<DungeonRoom> g, System.Random rnd)=>g.TrueForAll(r=>rnd.NextDouble()<r.gen.chance);
    static List<Part> parts; // the search (Find): each group of the scene, copies of it too
    static List<TierQuota> quotas;
    static readonly List<Put> put = new(); // placed now
    static readonly List<(Exit a, Exit b)> pairs = new(); // joined now
    static List<Put> bestPut; // no full map: the one with the most Amount at least, then the fewest open doors
    static List<(Exit a, Exit b)> bestPairs;
    static int bestShort, bestOpen, steps, limit, budget; // budget: doors that may lead nowhere
    static bool cut, stop, any, more; // cut: the budget stopped a try. stop: procGenSteps. any: Amount at least can't all be met
    // more: procGenMoreExits, the first try

    // rooms to test (DungeonRoom.test): placed first, the search goes on from there
    static List<Put> firstPut;
    static List<(Exit a, Exit b)> firstPairs;
    static List<Exit> firstFree;
    static int firstScore; // 0: not even the junction fits. 1: it does, +1 for each room to test
    public static bool Testing(DungeonMap map)=>Experimental.I.testRooms && System.Array.Exists(map.allRooms, r=>r.test);

    // DungeonMap.Start, instead of fillTriggerMap
    public static void Make(DungeonMap map){
        bool testing = Testing(map);
        var init = GameManager.Instance.initRoom;
        var junction = testing ? Junction(map) : null;
        int seed = Experimental.I.procGenSeed!=0 ? Experimental.I.procGenSeed : System.Environment.TickCount;
        Debug.Log("DungeonGen seed: "+seed);
        var rnd = new System.Random(seed);
        DungeonGen.rnd = rnd;
        kinds = map.roomPlaces;
        quotas = map.tierQuotas;
        var hand = new HashSet<RoomTrigger>();
        foreach(var t in map.roomTrigger)if(t.pairRoomTriger){hand.Add(t); hand.Add(t.pairRoomTriger);}
        if(testing)FreeDoors(init, junction, map, hand);
        map.fillTriggerMap(); // the scene's pairs give each door its way out
        way.Clear();
        foreach(var t in map.roomTrigger){
            if(hand.Contains(t))continue;
            way[t] = Side(t)*Experimental.I.procGenGap;
            t.pairRoomTriger = null;
        }
        var groups = Groups(map.allRooms);
        var start = groups.Find(g=>g.Contains(init));
        made.Clear();
        parts = new();
        foreach(var g in groups)parts.Add(New(g, g==start, rnd));
        var tests = testing ? parts.FindAll(p=>p.g!=start && !p.g.Contains(junction) && p.g.Exists(r=>r.test)) : new();
        foreach(var p in tests)p.max = Mathf.Max(p.max, 1); // whatever its chance
        foreach(var p in parts)foreach(var o in parts)if(!o.late && o.g!=start && o.max>0 && o.tier<p.tier)p.low = Mathf.Max(p.low, o.tier);
        foreach(var p in parts)p.twin = parts.Find(o=>o.key==p.key);
        var s = parts.Find(p=>p.g==start);
        bestPut = null; bestShort = int.MaxValue; steps = 0; stop = false;
        bool found = false, less = Experimental.I.procGenLess;
        PlaceTests(s, parts.Find(p=>p.g.Contains(junction)) ?? s, tests, init, junction ? junction : init);
        steps = 0;
        int first = 1000; // the first try's steps
        bool Try(){ // again in a new order with twice the steps, till one try ends by itself: a bad first pick can't hold it up
            for(int n=first;;n*=2){
                for(int i=parts.Count-1;i>0;i--){int j = rnd.Next(i+1); (parts[i],parts[j]) = (parts[j],parts[i]);}
                more = Experimental.I.procGenMoreExits && n==first;
                foreach(var p in parts)p.n = 0;
                put.Clear(); pairs.Clear(); cut = false; limit = steps+n;
                foreach(var q in firstPut){put.Add(q); q.p.n++;}
                pairs.AddRange(firstPairs);
                if(Find(new(firstFree), new(), 0))return true;
                if(stop || steps<=limit)return false; // tried all
            }
        }
        for(budget = less ? 0 : int.MaxValue;;budget++){ // gen less: rather fewer rooms than doors to nowhere
            if(found = Try())break;
            if(stop || !cut || !less)break; // !cut: more open doors won't help
        }
        bool hit = stop;
        if(!found){ // no map has every Amount at least (or procGenSteps): as many as it gets
            any = true; stop = false; budget = int.MaxValue;
            Try();
            any = false;
        }
        if(hit)Debug.LogWarning("DungeonGen: stopped after "+Experimental.I.procGenSteps+" steps (procGenSteps), the best map so far");
        if(!found){put.Clear(); put.AddRange(bestPut); pairs.Clear(); pairs.AddRange(bestPairs);}
        var all = new List<DungeonRoom>(map.allRooms);
        var rooms = new Dictionary<Put,List<DungeonRoom>>();
        var used = new HashSet<Part>();
        foreach(var q in put){ // copies before the moves
            if(used.Add(q.p)){rooms[q] = q.p.g; continue;}
            var c = Copy(q.p.g[0]);
            all.Add(c);
            rooms[q] = new(){c};
        }
        foreach(var q in put){
            var g = rooms[q];
            foreach(var r in g)if(!g.Contains(r.transform.parent ? r.transform.parent.GetComponentInParent<DungeonRoom>(true) : null))r.transform.position += (Vector3)q.move; // a room inside one moves with it
            foreach(var r in g)if(r.spawner)r.spawner.bounds.center += (Vector3)q.move; // set at Awake, before the move
        }
        RoomTrigger At(Put q, int i)=>Nth(rooms[q][q.p.exits[i].room], q.p.exits[i].door);
        foreach(var (a,b) in pairs)RoomTrigger.Connect(At(a.q, a.i), At(b.q, b.i));
        foreach(var p in parts)if(!used.Contains(p))foreach(var r in p.g){ // left out: hidden, out of the map
            all.Remove(r); r.gameObject.SetActive(false);
        }
        foreach(var r in map.allRooms){ // each room's Amount at least, copies included
            int n = all.FindAll(x=>x==r || made.TryGetValue(x, out var o) && o==r).Count;
            if(n<r.gen.amount.min)Debug.LogWarning("DungeonGen: "+r.name+" "+n+"/"+r.gen.amount.min+" (Amount at least)");
        }
        var nowhere = new List<string>();
        foreach(var q in put)if(!q.p.end)for(int i=0;i<q.p.exits.Count;i++)
            if(At(q, i) is RoomTrigger t && !t.pairRoomTriger)nowhere.Add(t.room.name+" "+t.name);
        if(nowhere.Count>0)Debug.LogWarning("DungeonGen: "+nowhere.Count+" doors lead nowhere, no room fits: "+string.Join(", ", nowhere));
        map.allRooms = all.ToArray();
        map.roomTrigger = Object.FindObjectsByType<RoomTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var t in map.roomTrigger){
            var wall = t.transform.Find("Wall");
            if(wall && !t.pairRoomTriger)wall.gameObject.SetActive(true);
        }
    }
    static DungeonRoom Junction(DungeonMap map){
        var j = GameManager.Instance.junctionRoom;
        if(!j || j.gameObject.scene.IsValid())return j;
        j = Object.Instantiate(j); // a prefab
        map.allRooms = new List<DungeonRoom>(map.allRooms){j}.ToArray();
        var doors = new List<RoomTrigger>(map.roomTrigger);
        doors.AddRange(Doors(j));
        map.roomTrigger = doors.ToArray();
        return j;
    }
    // every door of the start paired by hand, none to the junction: let go of them, for this test
    static void FreeDoors(DungeonRoom init, DungeonRoom junction, DungeonMap map, HashSet<RoomTrigger> hand){
        var doors = new List<RoomTrigger>(Doors(init));
        if(doors.Exists(t=>!hand.Contains(t)))return;
        var held = System.Array.FindAll(map.roomTrigger, t=>t.pairRoomTriger && (t.room==init || t.pairRoomTriger.room==init));
        if(System.Array.Exists(held, t=>t.room==junction || t.pairRoomTriger.room==junction))return;
        foreach(var t in held){
            if(t.room.transform.IsChildOf(init.transform) && t.pairRoomTriger.room.transform.IsChildOf(init.transform))continue; // a room inside it
            hand.Remove(t); hand.Remove(t.pairRoomTriger);
            t.pairRoomTriger = null;
        }
    }
    // the junction at the start, the rooms to test at the junction. They don't fit: at more junctions, as few as it takes
    static void PlaceTests(Part start, Part hub, List<Part> tests, DungeonRoom init, DungeonRoom junction){
        firstScore = -1;
        int most = hub==start || hub.g.Count>1 ? 1 : 1+2*tests.Count; // only a room alone is copied
        for(int hubs=1;hubs<=most && firstScore<=tests.Count;hubs++){
            foreach(var p in parts)p.n = 0;
            put.Clear(); pairs.Clear(); steps = 0;
            TryTests(Free(Lay(start, Vector2.zero, 0), -1), hub, tests, init, junction, hubs);
        }
        foreach(var p in parts)p.max = Mathf.Max(p.max, firstPut.FindAll(q=>q.p==p).Count);
        if(firstScore==0)Debug.LogWarning("DungeonGen: can't join the junction "+junction.name+" to "+init.name+", no door fits");
        else foreach(var p in tests)if(!firstPut.Exists(q=>q.p==p))
            Debug.LogWarning("DungeonGen: can't join "+p.g.Find(r=>r.test).name+" (Test) to the junction, no door fits");
    }
    static bool TryTests(List<Exit> free, Part hub, List<Part> tests, DungeonRoom init, DungeonRoom junction, int hubs){
        int score = hub.n>0 ? 1+tests.FindAll(p=>p.n>0).Count : 0;
        if(score>firstScore){firstScore = score; firstPut = new(put); firstPairs = new(pairs); firstFree = new(free);}
        if(score>tests.Count)return true;
        if(++steps>testSteps)return false;
        var can = new List<Part>();
        if(hub.n>0)can.Add(tests.Find(p=>p.n==0));
        if(hub.n<hubs)can.Add(hub);
        foreach(var p in can)foreach(var x in free){
            if(x.q.p.g[x.q.p.exits[x.i].room]!=(hub.n>0 ? junction : init))continue;
            var fits = new List<(Part p, int j, Vector2 move)>();
            Joins(x, p, fits);
            var way = p==hub ? junction : p.g.Find(r=>r.test); // in by its own door, if it has a free one
            if(p.exits.Exists(d=>p.g[d.room]==way))fits.RemoveAll(f=>p.g[p.exits[f.j].room]!=way);
            foreach(var (_, j, move) in fits){
                var q = Lay(p, move, x.q.depth+1);
                int m = pairs.Count;
                pairs.Add((x, new Exit{q = q, i = j}));
                var next = new List<Exit>(free);
                next.Remove(x);
                if(!p.end)foreach(var y in Free(q, j))if(!Loop(y, next))next.Add(y);
                if(TryTests(next, hub, tests, init, junction, hubs))return true;
                pairs.RemoveRange(m, pairs.Count-m);
                put.RemoveAt(put.Count-1);
                p.n--;
            }
        }
        return false;
    }
    const int testSteps = 5000; // enough for many rooms to test, never a long wait
    // depth first: a free door gets each room that fits it in turn, undone when the rest can't be finished
    static bool Find(List<Exit> free, List<Exit> later, int open){
        if(stop || steps>limit)return false;
        if(++steps>Experimental.I.procGenSteps && Experimental.I.procGenSteps>0 && !any){stop = true; return false;}
        int need = 0;
        foreach(var p in parts)need += Mathf.Max(0, p.min-p.n);
        int left = open+free.Count+later.Count;
        if(need<bestShort || need==bestShort && left<bestOpen){bestShort = need; bestOpen = left; bestPut = new(put); bestPairs = new(pairs);}
        bool late = parts.TrueForAll(p=>p.late || p.n>=p.min) || any && free.Count==0;
        if(late && later.Count>0){free = new(free); free.AddRange(later); later = new();}
        if(free.Count==0)return need==0 || any;
        int most = 0, least = any ? 0 : Least(free, later, out most);
        if(least>most)return false; // too few doors for the rooms that must come
        if(open+least>budget){cut = true; return false;}
        var can = new List<Part>(); // the rooms that may come now, one of each twin
        bool less = any && Experimental.I.procGenLess; // as many as it gets: of those that must come
        foreach(var p in parts)if(p.n<p.max && (!p.late || late) && (p.n<p.min || !less && More(p)))
            if(!can.Exists(o=>o.twin==p.twin && o.n==p.n && o.min==p.min && o.max==p.max))can.Add(p);
        int deep = 0;
        foreach(var x in free)deep = Mathf.Max(deep, x.q.depth);
        Exit e = null;
        List<(Part p, int j, Vector2 move)> fits = null;
        int ties = 0;
        foreach(var x in free){
            var f = Fits(x, can, deep);
            if(fits==null || f.Count<fits.Count){e = x; fits = f; ties = 1;}
            else if(f.Count==fits.Count && rnd.Next(++ties)==0){e = x; fits = f;} // one of them at random
            if(!Experimental.I.procGenNeedLeast || fits.Count==0)break; // the door the fewest rooms fit first
        }
        for(int i=fits.Count-1;i>0;i--){int k = rnd.Next(i+1); (fits[i],fits[k]) = (fits[k],fits[i]);}
        if(more)for(int i=1;i<fits.Count;i++) // more exits first: more room for the rest
            for(int k=i;k>0 && fits[k].p.exits.Count>fits[k-1].p.exits.Count;k--)(fits[k],fits[k-1]) = (fits[k-1],fits[k]);
        var rest = new List<Exit>(free);
        rest.Remove(e);
        foreach(var (p, j, move) in fits){
            var q = Lay(p, move, e.q.depth+1);
            int n = pairs.Count;
            pairs.Add((e, new Exit{q = q, i = j}));
            var next = new List<Exit>(rest);
            var to = new List<Exit>(later);
            if(!p.end)foreach(var x in Free(q, j))if(!Loop(x, next) && !Loop(x, to))next.Add(x); // a dead end: its other doors stay shut
            if(Find(next, to, open))return true;
            pairs.RemoveRange(n, pairs.Count-n);
            put.RemoveAt(put.Count-1);
            p.n--;
        }
        if(!late && parts.Exists(p=>p.late && p.n<p.max && Faces(p, e)))return Find(rest, new(later){e}, open); // kept for a late one
        if(open<budget)return Find(rest, later, open+1); // leads nowhere
        cut = true;
        return false;
    }
    // the rooms that may join x now, by which door, moved where
    static List<(Part p, int j, Vector2 move)> Fits(Exit x, List<Part> can, int deep){
        var r = x.q.p.g[x.q.p.exits[x.i].room];
        var fits = new List<(Part p, int j, Vector2 move)>();
        foreach(var p in can){
            if(p.after is RoomType a && r.roomType!=a)continue;
            if(Experimental.I.procGenTiers && !p.late && (r.gen.tier>p.tier || r.gen.tier<p.low))continue; // its own tier or the one before
            if(p.far && x.q.depth<deep)continue; // last: most doors from the start
            Joins(x, p, fits);
        }
        return fits;
    }
    static void Joins(Exit x, Part p, List<(Part p, int j, Vector2 move)> fits){
        for(int j=0;j<p.exits.Count;j++){
            var d = p.exits[j];
            if(Vector2.Dot(x.way.normalized, d.way.normalized)>=-.9f)continue; // d faces x
            var move = x.at + x.way - d.at;
            if(!Experimental.I.procGenNoOverlap || !Hits(p, move))fits.Add((p, j, move));
        }
    }
    static bool More(Part p){ // one past its Amount at least
        int n = 0;
        if(Experimental.I.procGenTiers){
            for(int i=1;i<put.Count;i++)if(put[i].p.tier==p.tier)n++; // not the start
            var q = quotas.Find(x=>x.tier==p.tier);
            return q==null || n<q.quota;
        }
        foreach(var q in put)n += q.p.g.Count;
        return p.n==0 || n<Experimental.I.procGenRooms; // a copy
    }
    // doors that will lead nowhere at least: ups and downs (lefts and rights) that don't add up, with the rooms that still must come
    // most: doors left at the end at most (each room joined takes one, brings the rest)
    static int Least(List<Exit> free, List<Exit> later, out int most){
        var c = new int[4];
        int fx = 0, fy = 0; // what the rooms that may come can even out
        most = free.Count+later.Count;
        foreach(var x in free)c[Dir(x.way)]++;
        foreach(var x in later)c[Dir(x.way)]++;
        foreach(var p in parts){
            int must = Mathf.Max(0, p.min-p.n), may = p.max-p.n-must;
            if(p.end){fx += must+may; fy += must+may; most -= must; continue;} // takes one door, any way
            for(int d=0;d<4;d++)c[d] += must*p.dirs[d];
            most += must*(p.exits.Count-2) + may*Mathf.Max(0, p.exits.Count-2);
            fx += may*Mathf.Abs(p.dirs[0]-p.dirs[2]);
            fy += may*Mathf.Abs(p.dirs[1]-p.dirs[3]);
        }
        return Mathf.Max(0, Mathf.Abs(c[0]-c[2])-fx) + Mathf.Max(0, Mathf.Abs(c[1]-c[3])-fy);
    }
    static int Dir(Vector2 w)=>Mathf.Abs(w.x)>Mathf.Abs(w.y) ? (w.x>0 ? 0 : 2) : (w.y>0 ? 1 : 3); // right, up, left, down
    static bool Faces(Part p, Exit x)=>p.exits.Exists(d=>Vector2.Dot(x.way.normalized, d.way.normalized)<-.9f);
    static bool Hits(Part p, Vector2 move){ // over a placed room
        foreach(var q in put)if(Over(q.p.box, q.move, p.box, move))
            foreach(var a in q.p.area)foreach(var b in p.area)if(Over(a, q.move, b, move))return true;
        return false;
    }
    static bool Over(Bounds a, Vector2 ma, Bounds b, Vector2 mb){
        Vector2 lo = Vector2.Max((Vector2)a.min+ma, (Vector2)b.min+mb), hi = Vector2.Min((Vector2)a.max+ma, (Vector2)b.max+mb);
        return hi.x-lo.x>.01f && hi.y-lo.y>.01f;
    }
    static bool Loop(Exit x, List<Exit> free){ // x meets a free door: joined too
        if(!Experimental.I.procGenLoops)return false;
        var y = free.Find(f=>(f.at+f.way-x.at).sqrMagnitude<.0001f && Vector2.Dot(f.way, x.way)<0);
        if(y==null)return false;
        free.Remove(y);
        pairs.Add((y, x));
        return true;
    }
    static Put Lay(Part p, Vector2 move, int depth){var q = new Put{p = p, move = move, depth = depth}; put.Add(q); p.n++; return q;}
    static List<Exit> Free(Put q, int skip){ // its doors but the one it joined by
        var l = new List<Exit>();
        for(int i=0;i<q.p.exits.Count;i++)if(i!=skip)l.Add(new Exit{q = q, i = i, at = q.p.exits[i].at+q.move, way = q.p.exits[i].way});
        return l;
    }
    static Part New(List<DungeonRoom> g, bool start, System.Random rnd){
        var p = new Part{g = g, tier = g[0].gen.tier};
        for(int i=0;i<g.Count;i++){
            int j = 0;
            foreach(var t in Doors(g[i])){
                if(way.TryGetValue(t, out var w)){p.exits.Add((i, j, t.transform.position, w)); p.dirs[Dir(w)]++;}
                j++;
            }
            p.area.Add(Area(g[i]));
            if(i==0)p.box = p.area[0]; else p.box.Encapsulate(p.area[i]);
        }
        var o = (Vector2)p.area[0].min;
        foreach(var r in g)p.key += r.roomType+" "+r.gen.tier+" "+Key((Vector2)Area(r).min-o)+Key(Area(r).size)+";";
        foreach(var e in p.exits)p.key += Key(e.at-o)+Key(e.way);
        if(start){p.min = p.max = 1; return p;}
        bool end(DungeonRoom r)=>Row(r.roomType)?.at==Place.deadEnd;
        p.end = Experimental.I.procGenEndsAll ? g.TrueForAll(end) : g.Exists(end); // a dead end inside a junction: not one
        p.far = !p.end && Is(g, Place.last);
        p.late = p.end || p.far;
        foreach(var r in g)if(Row(r.roomType) is RoomPlace k && k.at==Place.after)p.after = k.after;
        bool tiers = Experimental.I.procGenTiers;
        var a = g[0].gen.amount;
        int most = g.Count>1 ? 1 : tiers || Experimental.I.procGenRooms>0 && Row(g[0].roomType) is RoomPlace c && c.copy ? a.max : 1;
        p.min = Mathf.Min(g.Count>1 ? (g.Exists(r=>r.gen.amount.min>0) ? 1 : 0) : a.min, most);
        p.max = p.min;
        for(int i=p.min;i<most;i++)if(Lucky(g, rnd))p.max++; // each copy too
        if(!tiers && p.max>0)p.min = Mathf.Max(p.min, 1); // the scene's rooms, then copies
        p.key += p.end+" "+p.far+" "+p.after;
        return p;
    }
    static string Key(Vector2 v)=>Mathf.RoundToInt(v.x*100)+","+Mathf.RoundToInt(v.y*100)+" ";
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
        if(t.direction!=RoomTriggerDirection.Auto)return Direction.vec2MoveDict[(int)t.direction-1];
        var b = Area(t.room);
        Vector2 v = t.transform.position - b.center;
        float x = v.x/Mathf.Max(b.extents.x,.01f), y = v.y/Mathf.Max(b.extents.y,.01f);
        return Mathf.Abs(x)>Mathf.Abs(y) ? new Vector2(Mathf.Sign(x),0) : new Vector2(0,Mathf.Sign(y));
    }
    static Bounds Area(DungeonRoom r){
        var b = new Bounds(r.transform.position, Vector3.zero);
        bool any = false;
        foreach(var m in r.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true)){ // its tiles: right even while it's off (renderers aren't)
            m.CompressBounds();
            var w = new Bounds(m.transform.TransformPoint(m.localBounds.center), Vector3.Scale(m.localBounds.size, m.transform.lossyScale));
            if(!any){b = w; any = true;} else b.Encapsulate(w);
        }
        return b;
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
    static RoomTrigger Nth(DungeonRoom r, int i){foreach(var t in Doors(r))if(i--==0)return t; return null;}

    // the scene's group of rooms paired by hand as the search places it, copies too
    class Part{
        public List<DungeonRoom> g;
        public readonly List<(int room, int door, Vector2 at, Vector2 way)> exits = new(); // at: in the scene
        public readonly List<Bounds> area = new(); // its rooms' tiles in the scene
        public Bounds box; // around them
        public readonly int[] dirs = new int[4]; // its exits each way (Dir)
        public int min, max, n; // n: placed now
        public float tier, low = float.MinValue; // low: the tier before (tiers: it joins one of these two)
        public bool end, far, late; // late: once the others' Amount at least is met
        public RoomType? after;
        public string key; // its shape and rules
        public Part twin; // the first with the same key: either one does
    }
    class Put{public Part p; public Vector2 move; public int depth;} // a Part placed, depth: doors from the start
    class Exit{public Put q; public int i; public Vector2 at, way;} // a door of one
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
        new(){type = RoomType.rest, copy = true},
        new(){type = RoomType.treasure, at = Place.deadEnd},
        new(){type = RoomType.boss, at = Place.last},
    };
}

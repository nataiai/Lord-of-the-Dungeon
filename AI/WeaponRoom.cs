using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat votes the players' right hand weapon (AI/CHANGELOG.md > Weapon vote):
// they walk in and can't move, a dialogue shows the weapons, chat votes, a ghost flies into each player and walks it to the winner,
// it throws its old weapon and takes the new one
[RequireComponent(typeof(DungeonRoom))]
public class WeaponRoom : MonoBehaviour
{
    [Tooltip("What the empty WeaponSpots in this room get, picked at random")]
    public List<Weapon> weapons = new();
    [Tooltip("The dialogue, before the weapons")]
    [TextArea] public string[] intro = {"Those souls want to choose my weapon! Chat, type its name."};
    [Tooltip("Then one for each weapon: {0} its name, {1} its Description")]
    public string weaponText = "{0}: {1}";
    [Tooltip("Seconds chat votes, after the dialogue (votes during it count too)")]
    [Min(0)] public float voteTime = 30;
    [Tooltip("Enemy Name of who flies into the players (GameManager's Summonable Enemy). Empty: nobody")]
    public string ghostName = "ghost";
    public float ghostSpeed = 4;
    [Tooltip("This near the weapon is there")]
    public float reach = .3f;
    [Tooltip("Co-op: they stand this far apart at the weapon")]
    public float spacing = 1;
    [Tooltip("Seconds to walk there. Still not there: they take it from where they are")]
    public float walkTime = 8;
    [Tooltip("Seconds they can't swap or throw it, deaths too. 0 = until the next vote. Off: Experimental > lockVoted")]
    [Min(0)] public float lockTime;
    [Tooltip("On: every door in the room opens once they have the weapon (not locked ones)")]
    public bool openAllDoors = true;
    [Tooltip("Once they have the weapon")]
    public UnityEngine.Events.UnityEvent onPicked;
    ChatVote vote;
    bool holding, done; // holding: the players do nothing by themselves
    readonly List<GameObject> ghosts = new(); // one per player
    Player[] players => GameManager.Instance.players;

    // DungeonRoom.OnValidate: type weaponVote shows its WeaponRoom (made the first time), another type hides it, data kept
    public static void FollowType(DungeonRoom room){
#if UNITY_EDITOR
        if(Fits(room))return;
        UnityEditor.EditorApplication.delayCall += ()=>{ // OnValidate can't add things itself
            if(!room || Fits(room))return;
            if(Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(room))return; // a prefab file: when it's opened
            if(room.GetComponent<WeaponRoom>())Show(room, room.roomType==RoomType.weaponVote);
            else UnityEditor.Undo.AddComponent<WeaponRoom>(room.gameObject); // then Reset
        };
#endif
    }
#if UNITY_EDITOR
    static bool Fits(DungeonRoom room){
        var w = room.GetComponent<WeaponRoom>();
        bool shown = w && w.hideFlags==HideFlags.None;
        return shown==(room.roomType==RoomType.weaponVote);
    }
    static void Show(DungeonRoom room, bool show){
        Flag(room.GetComponent<WeaponRoom>(), show ? HideFlags.None : HideFlags.HideInInspector);
        foreach(var s in room.GetComponentsInChildren<WeaponSpot>(true)){
            if(s.GetComponentInParent<DungeonRoom>(true)!=room)continue; // a room inside it
            Flag(s, show ? HideFlags.None : HideFlags.HideInInspector);
            bool plain = s.transform.childCount==0 && s.GetComponents<Component>().Length==2; // Transform, WeaponSpot
            if(plain)Flag(s.gameObject, show ? HideFlags.None : HideFlags.HideInHierarchy); // your own object stays in sight
        }
        UnityEditor.ActiveEditorTracker.sharedTracker.ForceRebuild(); // the Inspector now
        UnityEditor.EditorApplication.DirtyHierarchyWindowSorting();
    }
    static void Flag(Object o, HideFlags flags){o.hideFlags = flags; UnityEditor.EditorUtility.SetDirty(o);}
    const int newSpots = 3;
    void Reset(){ // added: ready to try
        var room = GetComponent<DungeonRoom>();
        room.roomType = RoomType.weaponVote;
        foreach(var id in UnityEditor.AssetDatabase.FindAssets("t:Weapon")){
            var w = UnityEditor.AssetDatabase.LoadAssetAtPath<Weapon>(UnityEditor.AssetDatabase.GUIDToAssetPath(id));
            if(w && w.throwSettings.canThrow && !w.isKey)weapons.Add(w); // no fist, no keys
        }
        if(GetComponentInChildren<WeaponSpot>(true))return;
        Vector3 middle = transform.position;
        if(room.spawner && room.spawner.TryGetComponent(out UnityEngine.Tilemaps.Tilemap floor))middle = floor.transform.TransformPoint(floor.localBounds.center);
        for(int i=0;i<newSpots;i++){
            var spot = new GameObject("WeaponSpot "+(i+1), typeof(WeaponSpot));
            UnityEditor.Undo.RegisterCreatedObjectUndo(spot, "weapon spots");
            spot.transform.SetParent(transform);
            spot.transform.position = middle + Vector3.right*2*spacing*(i-(newSpots-1)/2f);
        }
    }
#endif
    void OnEnable()=>StartCoroutine(Run());
    void OnDisable(){ // not done: starts again next time
        vote?.Close();
        foreach(var g in ghosts)if(g)Destroy(g);
        ghosts.Clear();
        if(holding)Release();
    }
    void Update(){if(holding)foreach(var p in players)Hold(p);}

    IEnumerator Run(){
        yield return null; // at the start: the game is ready, the other rooms are off
        var room = GetComponent<DungeonRoom>();
        if(room.roomType!=RoomType.weaponVote)yield break; // another type: off
        var spots = done ? new List<WeaponSpot>() : Fill();
        if(spots.Count==0){ // nothing to vote: not stuck in here
            if(openAllDoors)room.OpenDoors();
            yield break;
        }
        holding = true;
        var ui = GameManager.Instance.ui;
        vote = new ChatVote(spots.ConvertAll(s=>s.weapon.label), voteTime);
        ui.Dialogue(Texts(spots));
        while(ui.inDialogue){vote.end = Time.time+voteTime; yield return null;}
        while(vote.timeLeft>0)yield return null;
        var spot = spots[vote.Winner()];
        vote.Close();
        ui.ShowText(spot.weapon.label);
        yield return Ghosts(spot.transform.position);
        yield return Walk(spot.transform.position);
        foreach(var p in players)Take(p, spot);
        foreach(var s in spots)s.Show(null);
        SoundPlayer.PlaySound(SoundPlayer.instance.sd_pickup_wep);
        done = true;
        Release();
        if(openAllDoors)room.OpenDoors();
        onPicked?.Invoke();
    }
    List<WeaponSpot> Fill(){ // every spot shows its weapon. Returns those that have one
        var spots = new List<WeaponSpot>(GetComponentsInChildren<WeaponSpot>());
        var left = weapons.FindAll(w=>w && !spots.Exists(s=>s.weapon==w)); // each weapon once
        foreach(var s in spots){
            var w = s.weapon;
            if(!w && left.Count>0){w = left[Random.Range(0, left.Count)]; left.Remove(w);}
            s.Show(w);
        }
        return spots.FindAll(s=>s.weapon);
    }
    string[] Texts(List<WeaponSpot> spots){
        var t = new List<string>(intro);
        foreach(var s in spots){
            var w = s.weapon;
            t.Add(string.IsNullOrEmpty(w.description) ? w.label : string.Format(weaponText, w.label, w.description));
        }
        return t.ToArray();
    }
    IEnumerator Ghosts(Vector3 from){ // one flies into each player
        var ghost = GameManager.Instance.summonableEnemy.Find(e=>e && e.enemyData.enemyName.Trim().ToLowerInvariant()==ghostName.ToLowerInvariant());
        if(!ghost)yield break;
        foreach(var p in players)ghosts.Add(Ghost(ghost, from));
        while(ghosts.Exists(g=>g)){
            for(int i=0;i<ghosts.Count;i++){
                var g = ghosts[i];
                if(!g)continue;
                g.transform.position = Vector2.MoveTowards(g.transform.position, players[i].center, ghostSpeed*Time.deltaTime);
                if((Vector2)g.transform.position==players[i].center)Destroy(g);
            }
            yield return null;
        }
        ghosts.Clear();
    }
    GameObject Ghost(Enemy prefab, Vector3 at){ // only its looks: it doesn't fight, nothing hits it
        var e = Instantiate(prefab, at, Quaternion.identity, transform);
        e.gameObject.SetActive(true);
        if(e.TryGetComponent(out Rigidbody2D rb))rb.simulated = false;
        Destroy(e);
        return e.gameObject;
    }
    IEnumerator Walk(Vector2 to){ // all together, side by side
        var bounds = GameManager.Instance.currentRoom.bounds;
        bool walking = true;
        for(float t=0; walking && t<walkTime; t+=Time.deltaTime){
            walking = false;
            for(int i=0;i<players.Length;i++){
                var p = players[i];
                Vector2 goal = GameManager.Instance.SideBySide(to, spacing, i);
                bool there = Vector2.Distance(p.center, goal)<reach;
                p.forceWalk = there ? Vector2.zero : PathFinding.Direction(p.center, goal, bounds, p.bodyCollider);
                if(!there)walking = true;
            }
            yield return null;
        }
    }
    void Take(Player p, WeaponSpot spot){
        var hand = p.rWeapon;
        if(ThrownWeapon.CanThrow(hand.weapon))ThrownWeapon.ThrowHand(p, hand);
        else if(hand.weapon!=null && hand.weapon.type!=WeaponType.CQC)Loot.Drop(null, hand.weapon, p.transform);
        hand.ForceEquip(spot.weapon, spot.image.transform.lossyScale, lockTime);
    }
    void Hold(Player p){ // like a dialogue: no walking, no attacks, no damage
        if(p.forceWalk==Vector2.zero)p.froze();
        p.invincibleTime = Time.time+1;
        p.lWeapon.lastUse = p.rWeapon.lastUse = Time.time;
    }
    void Release(){
        holding = false;
        foreach(var p in players)if(p)p.forceWalk = Vector2.zero;
    }
}

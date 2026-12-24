using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chat votes the players' right hand weapon (AI/CHANGELOG.md > Weapon vote):
// they walk in and can't move, a ghost comes, flies into each player and asks which weapon, chat votes,
// they walk to the winner, throw the old weapon and take the new one
public enum VoteWalk{Stay,Closer,Around}
[RequireComponent(typeof(DungeonRoom))]
public class WeaponRoom : MonoBehaviour
{
    [Tooltip("What the empty WeaponSpots in this room get, picked at random")]
    public List<Weapon> weapons = new();
    [Tooltip("The dialogue when the ghost is there: {0} how many weapons. Empty: none")]
    [TextArea] public string[] ghostText = {"Wow, {0} weapons. Let's hoard them all."};
    [Tooltip("The dialogue once it's in the body, it stays until the vote is over: {0} the weapons' names")]
    [TextArea] public string chooseText = "I got the body. It'd be a shame if its hand got nailed to one of these. Which should I choose: {0}?";
    [Tooltip("Before it, one for each weapon with a Description: {0} its name, {1} the Description")]
    public string weaponText = "{0}: {1}";
    [Tooltip("Seconds chat votes, after the dialogue (votes during it count too)")]
    [Min(0)] public float voteTime = 30;
    [Tooltip("Enemy Name of who flies into the players (GameManager's Summonable Enemy). Empty: nobody")]
    public string ghostName = "ghost";
    [Tooltip("The side the ghost comes from. Empty: the room's middle. It starts as far as its speed (its Enemy data) needs, outside the room too")]
    public Transform ghostSpot;
    [Tooltip("Its dialogue ends when it's this many seconds from the player: it fades out on the way, gone when it gets there. Then the next dialogue")]
    [UnityEngine.Serialization.FormerlySerializedAs("ghostEarly")]
    public float ghostFade = 1;
    [Tooltip("Once the ghost is in the body, to the end of the vote. Stay: they stand where they came in. Closer: they walk to the weapons' middle. Around: from weapon to weapon")]
    public VoteWalk voteWalk = VoteWalk.Closer;
    [Tooltip("Closer, Around: they stand this far from it, so the dialogue doesn't cover it (y -1: just below)")]
    public Vector2 voteOffset = new(0,-1);
    [Tooltip("Around: seconds for each weapon, the way there too")]
    [Min(.1f)] public float aroundTime = 3;
    [Tooltip("The struggle, from the ghost in the body to the weapon in the hand: how much of the walk is the ghost's. 1 = all, .5 = even, under it the player gets away")]
    [Range(0,1)] public float ghostPull = .6f;
    [Tooltip("The pull goes up and down by about this much, never evenly. 0 = always the same")]
    [Range(0,1)] public float pullVary = .4f;
    [Tooltip("How fast it goes up and down")]
    [Min(0)] public float pullSpeed = 1.5f;
    [Tooltip("Seconds to turn to a new way. 0 = at once")]
    [Min(0)] public float smooth = .2f;
    [Tooltip("Co-op: they stand this far apart at the weapon")]
    public float spacing = 1;
    [Tooltip("This near the weapon is there")]
    public float reach = .3f;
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
    float ghostAlpha;
    List<WeaponSpot> around; // not null: they walk by voteWalk
    float aroundStart;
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
    void Update(){
        if(!holding)return;
        if(around!=null && voteWalk!=VoteWalk.Stay)Steer(VoteSpot()+voteOffset);
        foreach(var p in players)Hold(p);
    }
    void LateUpdate(){ // after the Animator: it may set the color
        foreach(var g in ghosts)foreach(var s in g.GetComponentsInChildren<SpriteRenderer>()){
            var c = s.color;
            c.a = Mathf.Min(c.a, ghostAlpha);
            s.color = c;
        }
    }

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
        var text = System.Array.ConvertAll(ghostText, t=>t.Replace("{0}", spots.Count.ToString()));
        ui.Dialogue(text, false);
        yield return Ghosts(ghostSpot ? ghostSpot.position : room.bounds.center, ui.DialogueTime(text)+ghostFade);
        while(ui.inDialogue)yield return null;
        text = Texts(spots);
        ui.Dialogue(text, false, true);
        around = spots;
        aroundStart = Time.time;
        vote = new ChatVote(spots.ConvertAll(s=>s.weapon.label), ui.DialogueTime(text)+voteTime);
        while(vote.timeLeft>0)yield return null;
        ui.Dialogue(null);
        around = null;
        var spot = spots[vote.Winner()];
        vote.Close();
        ui.ShowText(spot.weapon.label);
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
        var t = new List<string>();
        foreach(var s in spots)if(!string.IsNullOrEmpty(s.weapon.description))t.Add(string.Format(weaponText, s.weapon.label, s.weapon.description));
        t.Add(chooseText.Replace("{0}", string.Join(", ", spots.ConvertAll(s=>s.weapon.label))));
        return t.ToArray();
    }
    IEnumerator Ghosts(Vector2 from, float time){ // one flies into each player, there after time
        var ghost = GameManager.Instance.summonableEnemy.Find(e=>e && e.enemyData.enemyName.Trim().ToLowerInvariant()==ghostName.ToLowerInvariant());
        if(!ghost)yield break;
        float speed = ghost.enemyData.initSpeed;
        var ways = System.Array.ConvertAll(players, p=>(from-p.center).normalized*speed);
        foreach(var p in players)ghosts.Add(Ghost(ghost, SpriteCopy.Body(p)));
        for(float left=time; left>0; left-=Time.deltaTime){
            for(int i=0;i<ghosts.Count;i++)ghosts[i].transform.position = players[i].center + ways[i]*left;
            ghostAlpha = left/ghostFade;
            yield return null;
        }
        foreach(var g in ghosts)Destroy(g);
        ghosts.Clear();
    }
    GameObject Ghost(Enemy prefab, SpriteRenderer body){ // only its looks: it doesn't fight, nothing hits it
        var e = Instantiate(prefab, transform);
        e.gameObject.SetActive(true);
        if(e.TryGetComponent(out Rigidbody2D rb))rb.simulated = false;
        foreach(var s in e.GetComponentsInChildren<SpriteRenderer>()){ // in front of the player
            s.sortingLayerID = body.sortingLayerID;
            s.sortingOrder += body.sortingOrder+1;
        }
        Destroy(e);
        return e.gameObject;
    }
    Vector2 VoteSpot(){
        if(voteWalk==VoteWalk.Around)return around[(int)((Time.time-aroundStart)/aroundTime)%around.Count].transform.position;
        Vector2 sum = Vector2.zero;
        foreach(var s in around)sum += (Vector2)s.transform.position;
        return sum/around.Count;
    }
    IEnumerator Walk(Vector2 to){
        for(float t=0; !Steer(to) && t<walkTime; t+=Time.deltaTime)yield return null;
    }
    bool Steer(Vector2 to){ // all together, side by side. true: they are there
        var bounds = GameManager.Instance.currentRoom.bounds;
        bool all = true;
        for(int i=0;i<players.Length;i++){
            var p = players[i];
            Vector2 goal = GameManager.Instance.SideBySide(to, spacing, i);
            float far = Vector2.Distance(p.center, goal);
            bool there = far<reach, struggles = p.controller.movement!=Vector2.zero;
            var way = PathFinding.Direction(p.center, goal, bounds, p.bodyCollider)*Mathf.Min(far/reach, 1);
            if(struggles)way = Vector2.Lerp(Vector2.ClampMagnitude(p.controller.movement,1), way, Pull(i));
            p.forceWalk = Vector2.Lerp(p.forceWalk, way, smooth>0 ? 1-Mathf.Exp(-Time.deltaTime/smooth) : 1);
            if(there && !struggles)p.forceWalk = Vector2.zero; // stops, no sliding past it and back
            if(!there)all = false;
        }
        return all;
    }
    float Pull(int player)=>ghostPull + pullVary*(2*Mathf.PerlinNoise(Time.time*pullSpeed, player+.5f)-1); // each player its own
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
        around = null;
        foreach(var p in players)if(p)p.forceWalk = Vector2.zero;
        GameManager.Instance.ui.Dialogue(null);
    }
}

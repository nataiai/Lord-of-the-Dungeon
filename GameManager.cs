using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager: MonoBehaviour{
    bool testWithoutChat => Experimental.I.testWithoutChat;
    float testWithoutChatSpawnCooldown => Experimental.I.testWithoutChatSpawnCooldown;
    public float spawnSpeed => 1+Experimental.I.spawnSpeedPerPlayer*(players.Length-1); // co-op: chat spawns come x faster
    public float spawnRangeFromPlayer=3;
    public int FPS = 60;
    public static GameManager Instance { get; private set; }
    public Player player;
    [HideInInspector] public Player[] players;
    [PlayModeOnly] public UI ui;
    public Enemy mockEnemy;
    public Controller controller;
    public Vector2 playerPos => player.transform.position;
    [PlayModeOnly] public Camera uiCam;
    [PlayModeOnly] public Camera mainCam;
    public UI uiPrefab;
    [Tooltip("Heal animation shown for half a second on any Character that heals (healing room, Health Bone)")]
    public GameObject healEffect;
    public TwitchChat chat;
    public SimpleSummonDB summondb => chat.summondb;
    public List<Enemy> summonableEnemy => summondb.summonableEnemy;
    public DungeonMap map;
    public DungeonMap dungeonMap => map;
    public DungeonRoom currentRoom => map.currentRoom;
    public List<ChatType> availableSkill;
    SoundPlayer soundPlayer;
    public void UpdateMusic()=>soundPlayer.UpdateMusic();
    public DungeonRoom initRoom;
    [Tooltip("To test rooms: stands between the Init Room and the rooms with Test ticked. A room of the scene or a prefab. Empty: they join the Init Room")]
    public DungeonRoom junctionRoom;
    public Vector2? respawnPos; // the RespawnPoint the players chose (AI/RespawnPoint.cs)
    float tmp;
    int spawnTurn, potionTurn; // co-op: chat spawns take turns, one by each player
    bool _connectOnce=false;
    float restartHeld = float.NegativeInfinity; // still held from the last restart: let go first

    void Awake(){
        if(Instance != null && Instance != this){Destroy(this);return;}
        Instance = this;
        DontDestroyOnLoad(this);
        mainCam = Camera.main;
        uiCam = mainCam.transform.Find("UI Cam").GetComponent<Camera>();
        ui = FindFirstObjectByType<UI>();
        if(ui==null)ui = Instantiate(uiPrefab, new Vector2(0,0), Quaternion.identity);
        players = FindObjectsByType<Player>(FindObjectsSortMode.None);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Application.platform==RuntimePlatform.WebGLPlayer ? -1 : FPS;
    }
    void Start(){
        soundPlayer = FindFirstObjectByType<SoundPlayer>();
        foreach(var p in players)p.diedFunc = _re; // the player died: back to the first room
        _Connect(); // chat connects once, when the game starts
    }
    void Update(){
        if(testWithoutChat && !Input.GetKey(KeyCode.L) && tmp<Time.time
            && summondb.RandomUnlocked() is Enemy e && summondb.spawnSkill.Call()){
            Spawn(e);
            tmp = Time.time+testWithoutChatSpawnCooldown/spawnSpeed;
        }
        ChatSkill.Keys(summondb.skills); // test keys
        ChatVote.Auto(summondb.skills);
        if(Input.GetKeyDown(KeyCode.G))player.ToggleGod();
        restartHeld = Input.GetKey(KeyCode.R) || TouchControls.restart ? restartHeld+Time.unscaledDeltaTime : 0;
        if(restartHeld>Experimental.I.restartHold)Restart();
        var potion = summondb.GetPotionToSpawn(); // before GetToSpawn
        if(potion!=null)currentRoom.SpawnPotion(potion,TurnPos(potionTurn++),spawnRangeFromPlayer);
        var summon = summondb.GetToSpawn();
        if(!testWithoutChat && summon!=null)Spawn(summon);
    }
    void Spawn(Enemy enemy)=>currentRoom.Spawn(enemy,TurnPos(spawnTurn++),spawnRangeFromPlayer);
    Vector2 TurnPos(int turn)=>players[turn%players.Length].transform.position;

    public Vector2 SideBySide(Vector2 at, float spacing, int player)=>at + Vector2.right*spacing*(player-(players.Length-1)/2f);
    public void SetRespawn(DungeonRoom room, Vector2 at, float spacing){
        initRoom = room;
        respawnPos = at;
        for(int i=0;i<players.Length;i++)players[i].startPos = SideBySide(at, spacing, i);
    }

    public void _Connect(){
        if(_connectOnce)return;
        _connectOnce = true;
        chat.channel = Data.cn;
        if(!testWithoutChat && !UnifiedChat.TryConnect(Data.cn))chat.Connect();
    }
    public void Restart(){ // the scene again, a new map
        if(!Experimental.I.restart)return;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        PathFinding.Invalidate();
        Destroy(gameObject); // it outlives its scene: the new one has its own
    }
    public void _re(){ // back to the first room
        map.currentRoom.gameObject.SetActive(false);
        map.ResetRooms(); // trapped doors open, resetOnDeath rooms as at the start
        initRoom.gameObject.SetActive(true);
        map.currentRoom = initRoom;
        initRoom.ShowName();
        UpdateMusic();
        summondb.NewRoom();
    }
    public void TeleportSkill(int x, int y){
        if(true){ // TODO: check cooldown
            Vector2 pos = new Vector2(x,y);
            if(map._findRoom(pos)==map.currentRoom&&Physics2D.OverlapPoint(pos)==null)player.transform.position = pos;
        }
    }
}

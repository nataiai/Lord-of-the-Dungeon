using UnityEngine;

public partial class Experimental : MonoBehaviour{ // Weapons switches: AI/Fields.cs
    static Experimental _i;
    public static Experimental I => _i ? _i : (_i = FindFirstObjectByType<Experimental>() ?? new GameObject("Experimental").AddComponent<Experimental>());

    [Header("Player")]
    [Tooltip("Attacking stops player movement until the attack animation ends")]
    public bool stopMoveOnAttack = true;
    [Tooltip("On: player always faces where it walks. Off: faces the look input (move keys, mouse, right stick) and keeps it when there is none")]
    public bool lookFollowMovement = true;
    [Tooltip("On: attacks fly up, right, down or left only (the way the sprite faces), never diagonal")]
    public bool fourWayAttack = true;
    [Tooltip("Player is invincible for invincibleCooldownTime after a hit")]
    public bool enableInvincible = true;
    [Tooltip("Friendly fire, who hits their own side: Player = players hit players (co-op), Enemy = enemies hit enemies, Everything = both")]
    public Team friendlyFire;
    [Tooltip("Damage of a player's hit on another player (friendlyFire Player). -1: the weapon's damage")]
    public int teamDamage = 1;
    [Tooltip("On: the player can walk while knocked back (it steers the push, up to its walk speed). Off: it waits until the push slows down")]
    public bool walkInKnockback = true;
    [Tooltip("To test: G (phone: the God button) turns god mode on / off. Untick: neither does anything")]
    public bool godMode = false;
    [ShowIf("godMode", true)]
    [Tooltip("God mode: every player hit does this much")]
    public int godDamage = 100;
    [ShowIf("godMode", true)]
    [Tooltip("God mode: the player's max HP, filled up when it turns on")]
    public int godHP = 20;
    [Tooltip("Hold R (phone: the Restart button): starts the scene again, with a new map (procGenSeed 0). Untick: neither does anything")]
    public bool restart = true;
    [ShowIf("restart", true)]
    [Tooltip("Seconds to hold it")]
    public float restartHold = 1;
    [Tooltip("Turn the mouse off: no mouse aim or clicks")]
    public bool disableMouse = true;
    [Tooltip("On: hold a weapon button to charge its skill, let go to use it (AI/WeaponCharge.cs)")]
    public bool chargeSkills = true;
    [Tooltip("Off: no corner map (the big map on M still works)")]
    public bool miniMap = false;
    [Tooltip("On: the big map (M / gamepad Select) pauses the game (AI/MiniMap.cs)")]
    public bool bigMapPauses = true;
    [Tooltip("Phone / tablet: touch stick and buttons after the first touch (AI/TouchControls.cs). Off: hidden, touch does nothing")]
    public bool touchControls = true;

    [Header("Map")]
    [Tooltip("On: the rooms with Test ticked (DungeonRoom) are right behind GameManager > Junction Room, procGen on or off. Off: the ticks do nothing")]
    public bool testRooms = true;
    [Tooltip("On: a new map each run, the scene's rooms joined door to door at random (AI/DungeonGen.cs). Off: the hand-made map")]
    public bool procGen = false;
    [ShowIf("procGen", true)]
    [Tooltip("Same seed, same map. 0 = a new map each run (its seed is in the Console)")]
    public int procGenSeed = 0;
    [ShowIf("procGen", true)]
    [Tooltip("Rooms in the map: the scene's rooms, then copies of them until this many (each up to its Gen > Amount at most). 0 = no copies")]
    public int procGenRooms = 0;
    [ShowIf("procGen", true)]
    [Tooltip("On: rooms by tier (DungeonRoom > Gen, DungeonMap > Tier Quotas), not by procGenRooms (AI/RoomGen.cs)")]
    public bool procGenTiers = false;
    [ShowIf("procGen", true)]
    [Tooltip("Between the centres of two joined RoomTriggers (the rooms can stand anywhere in the scene)")]
    public float procGenGap = 1;
    [ShowIf("procGen", true)]
    [Tooltip("On: rather fewer rooms (and copies) than doors that lead nowhere. Off: the first map found")]
    public bool procGenLess = true;
    [ShowIf("procGen", true)]
    [Tooltip("On: rooms never overlap")]
    public bool procGenNoOverlap = true;
    [ShowIf("procGen", true)]
    [Tooltip("On: two free doors that meet are joined (a loop)")]
    public bool procGenLoops = true;
    [ShowIf("procGen", true)]
    [Tooltip("On: rooms with more exits are tried first (the first try, 1000 steps). Off: more different maps")]
    public bool procGenMoreExits = false;
    [ShowIf("procGen", true)]
    [Tooltip("On: the door the fewest rooms fit is filled first (a dead end shows early). Off: the oldest")]
    public bool procGenNeedLeast = true;
    [ShowIf("procGen", true)]
    [Tooltip("On: rooms paired by hand are a dead end (Room Places) only if all are. Off: if one is")]
    public bool procGenEndsAll = true;
    [ShowIf("procGen", true)]
    [Tooltip("The search stops after this many tries and takes the best map so far (a warning). 0 = no limit")]
    public int procGenSteps = 0;

    [Header("Enemy AI")]
    [Tooltip("Off: no pathfinding, enemies walk straight at the player")]
    public bool pathFinding = true;
    [Tooltip("Off: no separation, enemies may stack")]
    public bool separation = true;
    [ShowIf("pathFinding", true)]
    [Tooltip("Space enemies keep from walls and rocks when the room allows it (tight spots use the exact body)")]
    public float wallSpacing = 0.25f;
    [ShowIf("separation", true)]
    [Tooltip("Space enemies keep from each other, times their own size (1 = half their diagonal: 0.71 for a 1x1 enemy)")]
    public float enemySpacing = 1f;
    [Tooltip("Co-op: an enemy keeps chasing its player and now and then (about every this many seconds) picks the nearest again. 0: always the nearest")]
    public float switchTime = 3;
    [Tooltip("A room whose doors will close: while a player is still on the open door, its enemies don't notice and can't be hurt")]
    public bool doorTruce = true;

    [Header("Enemy reset: while you're out of its room")]
    [Tooltip("Enemies go back to where they started")]
    public bool resetPosition = true;
    [ShowIf("resetPosition", true)]
    [Tooltip("On: they walk back, as far as their speed gets them while you're away. Off: straight back there")]
    public bool walkBack = true;
    [Tooltip("Enemies heal")]
    public bool resetHealth = false;
    [ShowIf("resetHealth", true)]
    [Tooltip("HP per second while you're away. 0 = back to full at once")]
    public float enemyRegen = 1;
    [Tooltip("Enemies forget you: they wait until you come close again (their noticeRange)")]
    public bool forgetPlayer = true;
    [Tooltip("Buffs on enemies (burn, slow...) end")]
    public bool clearBuffs = true;
    [Tooltip("Their life span (they die after 24 hours) doesn't count while you're away")]
    public bool pauseLifeSpan = true;

    [Header("Chat")]
    [Tooltip("On: AI/UnifiedChat.cs reads chat. Off: Lexone TwitchChat reads chat")]
    public bool unifiedChat = true;
    [Tooltip("No chat: spawn a random unlocked enemy every testWithoutChatSpawnCooldown seconds, when Spawn Skill is ready (hold L to pause)")]
    public bool testWithoutChat = false;
    [ShowIf("testWithoutChat", true)]
    public float testWithoutChatSpawnCooldown = 5f;
    [Tooltip("On: chat potions wait in the summon line with the enemies and use its cooldown. Off: their own line and cooldown (AI/ChatPotion.cs)")]
    public bool potionSamePool = true;
    [Tooltip("Co-op: chat spawns come this much faster per extra player. 1: 2 players 2x, 3 players 3x. 0: as alone")]
    [Min(0)] public float spawnSpeedPerPlayer = 1;
    [Tooltip("Off: chat skill words (berserk...) do nothing (AI/ChatSkill.cs)")]
    public bool chatSkills = true;
    [ShowIf("chatSkills", true)]
    [Tooltip("Test: number keys vote, like one chatter named keys: 1 = Summondb's first skill (berserk), 2 the next...")]
    public bool skillKeys = true;
    [ShowIf("chatSkills", true)]
    [Tooltip("Votes a skill needs. 0: by crowdNeed and how many chatters are active")]
    public int voteNeed = 0;
    [ShowIf("chatSkills", true)]
    [Tooltip("Skill votes need this x sqrt(chatters with a command in the last activeTime), at least 1. 0 = one is enough")]
    public float crowdNeed = 1;
    [ShowIf("chatSkills", true)]
    [Tooltip("Seconds a vote stays open after its first voter")]
    public float voteTime = 20;
    [ShowIf("chatSkills", true)]
    [Tooltip("Seconds a chatter counts as active after a command (for crowdNeed)")]
    public float activeTime = 120;
    [ShowIf("chatSkills", true)]
    [Tooltip("Letters a skill word needs: 3 = \"ber\" votes berserk, \"b\" doesn't")]
    public int skillMinLetters = 3;
    [Tooltip("Made-up chatters vote at random, to test or play alone. Weapons: weapon vote rooms. Skills: chat skills")]
    public AutoVote autoVote;
    [ShowIf("autoVote", AutoVote.Weapons)]
    [Tooltip("Seconds between their votes in a weapon vote room")]
    public float autoVoteEvery = 1;
    [ShowIf("autoVote", AutoVote.Skills)]
    [Tooltip("Seconds between their skill votes")]
    public float autoSkillEvery = 15;
    [Tooltip("The plain box with a room vote's counts, for now. Off: hidden (UI > Vote Box)")]
    public bool voteBox = true;

    [Header("Inspector")]
    [Tooltip("On: [PlayModeOnly] fields show (and can be edited) while playing. Off: always hidden")]
    public bool showPlayModeOnly = true;
    [Tooltip("On: [ShowIf] fields hide when their setting doesn't use them. Off: every field shows")]
    public bool useShowIf = true;
}

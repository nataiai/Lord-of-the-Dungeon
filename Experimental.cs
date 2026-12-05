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
    [Tooltip("Turn the mouse off: no mouse aim or clicks")]
    public bool disableMouse = true;
    [Tooltip("On: hold a weapon button to charge its skill, let go to use it (AI/WeaponCharge.cs)")]
    public bool chargeSkills = true;
    [Tooltip("Off: no corner map (the big map on M still works)")]
    public bool miniMap = false;
    [Tooltip("On: the big map (M / gamepad Select) pauses the game (AI/MiniMap.cs)")]
    public bool bigMapPauses = true;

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

    [Header("Inspector")]
    [Tooltip("On: [PlayModeOnly] fields show (and can be edited) while playing. Off: always hidden")]
    public bool showPlayModeOnly = true;
    [Tooltip("On: [ShowIf] fields hide when their setting doesn't use them. Off: every field shows")]
    public bool useShowIf = true;
}

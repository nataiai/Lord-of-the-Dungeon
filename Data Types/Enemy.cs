using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemySO", menuName = "Enemy")]
public class EnemySO : ScriptableObject
{
    public string enemyName; // what chat types to summon it: one word
    public float initSpeed;
    public int maxHP;
    public float cooldown; // seconds between hits on the player
    public CombatStat combatStat;
    public float knockbackResistance; // 1 = immune to knockback; 0 = get full knockback
    [Tooltip("Buffs that don't work on it (tick several); the rest of a buff still does")]
    public BuffType buffResistance;
    public float knocbackRecovery = 4;
    public float attackKnockback;
    public bool ignoreCollide;
    [Tooltip("Its touch is magic damage (attackMagic): the magic shield blocks it, not the physical one")]
    public bool isMagical;
    public float noticeRange=9999f;
    [Tooltip("Fall down animation when it falls in a hole (a state with this clip's name in its Animator). Empty: it shrinks away")]
    public AnimationClip fallClip;
}

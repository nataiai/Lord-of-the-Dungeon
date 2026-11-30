using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Skill
{
    [Tooltip("The chat word for it")]
    public ChatType chatType;
    [Tooltip("Seconds before it can be used again")]
    public float cooldown;
    float lastUse;
    public bool isReady=>lastUse+cooldown<Time.time;
    public float precReady=>Mathf.Min((Time.time-lastUse)/cooldown,1);
    public float getReloadPercent()=>precReady;
    void Start(){lastUse = Time.time;}
    public virtual bool Call(){
        if(!isReady)return false;
        lastUse = Time.time;
        return true;
    }
}

[System.Serializable]
public class BuffSkill : Skill // chat skills (AI/ChatSkills.cs): chat votes, then the player gets buff
{
    [Tooltip("What it does to the player, for how long, and the effect shown")]
    public BuffEffect.Buff buff;
    [ShowIf("chatType", ChatType.floating)]
    [Tooltip("How high the player floats above its shadow")]
    public float height = 1;
    [ShowIf("chatType", ChatType.floating)]
    [Tooltip("Seconds to float up, and to come down before it ends")]
    public float riseTime = 1;
    [ShowIf("chatType", ChatType.floating)]
    [Tooltip("How fast knockback slows down while floating, x the ground's: 1 = like the ground, 0 = no friction (slides on)")]
    public float friction = .2f;
    [ShowIf("chatType", ChatType.earthquake)]
    [Tooltip("How hard each shake pushes the enemies and the player, each a random way")]
    public float knockback = 6;
    [ShowIf("chatType", ChatType.earthquake)]
    [Tooltip("How many shakes: all pushed at once, the first right away")]
    public int shakes = 30;
    [ShowIf("chatType", ChatType.earthquake)]
    [Tooltip("Seconds the shakes are spread over")]
    public float shakeTime = 1.5f;
    public BuffSkill(){}
    public BuffSkill(ChatType chatType, BuffType type, float duration, float cooldown){
        this.chatType = chatType; this.cooldown = cooldown;
        buff = new(){type = type, duration = duration};
    }
}

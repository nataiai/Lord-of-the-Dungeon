using System.Collections.Generic;
using UnityEngine;

// The only calls the game makes into AI/ (search "AIHooks." to find each one), plus the hit helper the AI weapons share.
public static class AIHooks
{
    // HoldingWeapons.ForceUse, right after the attack's hitbox is made
    // true: a key was used up, the hand drops it
    public static bool OnAttack(HitBox hb, HoldingWeapons hand, Character user, Vector2 dir){
        Boomerang.Launch(hb, hand, user, dir); // a boomerang comes back (AI/Boomerang.cs)
        return Lock.Swing(hb, hand);           // a key opens a Lock it touches (AI/Lock.cs)
    }
}

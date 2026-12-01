using System.Collections.Generic;
using UnityEngine;

// The hit helper the AI weapons share (AI/ThrownWeapon.cs, AI/Boomerang.cs). Was AIHooks.Hit
public static class Hits
{
    // a flying weapon (thrown or boomerang) touches `other`: hurts it if it's an enemy of `by` not hit yet (a chest too: opens it),
    // damages a crate if it's not magic. Returns what it hit, so the caller can stop
    public enum Touched{Nothing, Enemy, Crate}
    public static Touched Hit(Collider2D other, Character by, Weapon w, int damage, float knockback, Vector2 from, HashSet<Character> already){
        if(by!=null && other.TryGetComponent(out Character c) && by.IsEnemyOf(c)){
            if(!already.Add(c))return Touched.Nothing; // each once
            SoundPlayer.PlaySound(w.hitSound);
            if(w.hitEffect!=null)PlayOnce.Spawn(w.hitEffect, c.center, c.transform); // thrown, boomerang
            c.recieveDamage(damage, w.isMagical);
            c.receiveKnockback(from, knockback);
            if(w.buff!=null)w.buff.CopyTo(c.gameObject);
            return Touched.Enemy;
        }
        if(!w.isMagical && other.TryGetComponent(out Destructable d)){d.recieveDamage(damage, w.isMagical); return Touched.Crate;}
        return Touched.Nothing;
    }
}

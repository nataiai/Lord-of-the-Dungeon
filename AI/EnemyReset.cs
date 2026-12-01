using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Experimental > Enemy reset: the player was out of the enemy's room for `away` seconds and is back (Enemy.OnEnable)
public static class EnemyReset
{
    public static void Back(Enemy e, Vector2 home, float away){
        var x = Experimental.I;
        if(x.resetPosition && x.walkBack)e.StartCoroutine(WalkHome(e, home, e.initSpeed*away));
        else if(x.resetPosition)Place(e, home);
        if(x.resetHealth)e.Heal(x.enemyRegen>0 ? (int)(x.enemyRegen*away) : e.maxHP);
        if(x.forgetPlayer)e.notice = false;
        if(x.clearBuffs)foreach(var b in e.GetComponents<BuffEffect>())Object.Destroy(b);
    }
    static IEnumerator WalkHome(Enemy e, Vector2 home, float distance){ // where it got to, walking home by the path, while you were away
        yield return null; // PathFinding knows this room's walls from the next frame
        Place(e, PathFinding.Walk(e.center, home, distance, GameManager.Instance.currentRoom.bounds, e.bodyCollider, e.enemyData.ignoreCollide)); // ghosts go straight
        if(Experimental.I.forgetPlayer)e.notice = false; // it saw you at the door the frame before it got here
    }
    static void Place(Enemy e, Vector2 at){e.transform.position += (Vector3)(at-e.center); e.rb.position = e.transform.position;} // its collider moves now too
}

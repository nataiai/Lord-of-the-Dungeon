using UnityEngine;

// Dropped loot (enemy, chest, crate, swapped-out weapon) slides away, slows down and bounces off solid things (AI/Slide.cs).
// Loot.Drop and Loot's swap start it; loot placed in the level stays put.
public class LootYoink : MonoBehaviour
{
    public static float speed = 4;          // speed when dropped
    public static float deceleration = 8;   // speed lost per second
    public static float bounciness = 0.6f;  // speed kept per bounce
    Vector2 velocity;
    Rigidbody2D rb;
    Collider2D from; // what dropped it (a chest): it slides out of that
    float radius;

    public static void Push(GameObject loot, Vector2 dir=default, Component from=null){ // dir zero = a random way
        if(!Experimental.I.yoink || loot==null)return; // ON/OFF in Experimental
        if(dir.sqrMagnitude<1e-6f)dir = Random.insideUnitCircle;
        if(dir.sqrMagnitude<1e-6f)dir = Vector2.right;
        if(!loot.TryGetComponent(out LootYoink y))y = loot.AddComponent<LootYoink>();
        y.velocity = dir.normalized*speed;
        y.from = from ? from.GetComponent<Collider2D>() : null;
    }
    void Start(){rb = Slide.Body(gameObject); radius = Slide.Radius(gameObject);}
    void FixedUpdate(){
        if(rb==null)return;
        if(velocity==Vector2.zero || TryGetComponent(out Loot l) && !l.enabled){Destroy(this); return;} // stopped, or falling in a Hole
        Slide.Step(rb, ref velocity, radius, deceleration, bounciness, true, null, from);
    }

    // Loot.Drop, for each loot it makes. from: what dropped it (an enemy or chest, a crate, a thrown weapon landing)
    public static void OnDrop(Loot loot, Transform from){
        if(loot==null)return;
        if(from.TryGetComponent(out ThrownWeapon _)){loot.transform.localScale = from.lossyScale; return;} // a thrown weapon landing: keeps its size, no slide
        Push(loot.gameObject, default, from); // slides away, out of a chest too (AI/Yoink.cs)
    }
}

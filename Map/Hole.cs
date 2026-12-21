using System.Collections.Generic;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Hole : MonoBehaviour
{
    const float fallShrinkTime = .5f; // when it has no fall clip
    List<Behaviour> victims=new();
    void OnDisable(){ // the room turned off: their Fall stopped halfway
        foreach(var v in victims)if(v)Destroy(v.gameObject);
        victims.Clear();
    }
    void Awake(){
        if(!TryGetComponent(out Rigidbody2D rb))rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
    }
    void OnTriggerStay2D(Collider2D other){
        Behaviour faller = other.TryGetComponent(out Character c) ? c : (Behaviour)other.GetComponent<Loot>();
        if(faller==null || !faller.enabled || c is Enemy e && (e.enemyData.ignoreCollide || e.enemyData.ignoreFloor))return;
        if(c!=null && c.Has(BuffType.floating))return;
        ((MonoBehaviour)faller).StartCoroutine(Fall(faller, other)); // a player's fall goes on if the room turns off
    }
    IEnumerator Fall(Behaviour faller, Collider2D col){
        if(faller is not Player)victims.Add(faller);
        faller.enabled = col.enabled = false;
        if(faller.TryGetComponent(out Rigidbody2D rb))rb.velocity = Vector2.zero;
        Transform t = faller.transform;
        Vector3 scale = t.localScale;
        var clip = faller switch{Player p => p.fallClip, Enemy e => e.enemyData.fallClip, Loot l => l.fallClip, _ => null};
        var animator = faller.GetComponentInChildren<Animator>();
        if(clip!=null && animator!=null){animator.speed = 1; animator.Play(clip.name, 0, 0f); yield return new WaitForSeconds(clip.length);}
        else for(float time=0; time<fallShrinkTime; time+=Time.deltaTime){t.localScale = scale*(1-time/fallShrinkTime); yield return null;} // no clip: shrink away
        if(faller is not Player player){Destroy(t.gameObject); yield break;}
        t.localScale = scale;
        player.recieveDamage(1);
        player.Respawn();
        faller.enabled = col.enabled = true;
    }
}

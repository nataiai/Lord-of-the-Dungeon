using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Where a weapon stands in a weapon vote room (AI/WeaponRoom.cs)
public class WeaponSpot : MonoBehaviour
{
    [Tooltip("Always this weapon here. Empty: the room puts one of its Weapons")]
    public Weapon weapon;
    [Tooltip("Shows the weapon. Empty: one is made")]
    public SpriteRenderer image;
    [Tooltip("The made one: its size")]
    public float size = .5f;

    public void Show(Weapon w){ // null: taken
        weapon = w;
        if(!image)image = MakeImage();
        image.sprite = w ? w.uiWep : null;
    }
    SpriteRenderer MakeImage(){ // behind the player
        var sr = new GameObject("weapon").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.transform.localScale = Vector3.one*size;
        var body = SpriteCopy.Body(GameManager.Instance.player);
        if(body){sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder-1;}
        return sr;
    }
    void OnDrawGizmos(){if(hideFlags!=HideFlags.None)return; Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, size);}
}

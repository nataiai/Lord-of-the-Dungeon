using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// a copy of a sprite: a shadow under it (thrown weapons, Floating) or a color on top (Berserk: the Animator keeps the sprite's own color)
public class SpriteCopy : MonoBehaviour{
    [Tooltip("The sprite it follows: walks and animates with it. None: stays as made")]
    public SpriteRenderer of;
    public Vector3 offset; // from of
    SpriteRenderer sr;
    public static SpriteCopy Make(string name, SpriteRenderer of, Transform parent, Color color, int order, bool follow=true){
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = of.sprite; sr.color = color;
        sr.sortingLayerID = of.sortingLayerID; sr.sortingOrder = order;
        var copy = sr.gameObject.AddComponent<SpriteCopy>();
        copy.sr = sr;
        if(follow)copy.of = of;
        return copy;
    }
    public static SpriteCopy Shadow(SpriteRenderer of, Transform parent, bool follow=false)=>Make("shadow", of, parent, new Color(0,0,0,.4f), 3, follow); // Order in Layer 3, like the other shadows
    public static SpriteRenderer Body(Component c)=>System.Array.Find(c.GetComponentsInChildren<SpriteRenderer>(), s=>s.sprite); // the sprite you see
    void LateUpdate(){
        if(!of)return;
        transform.position = of.transform.position+offset; transform.localScale = of.transform.localScale;
        sr.sprite = of.sprite; sr.flipX = of.flipX;
    }
}

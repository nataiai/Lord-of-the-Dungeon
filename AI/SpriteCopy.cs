using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A copy of a sprite that follows its animation frame and flip (a child of it, so its position and scale too):
// shadows (thrown weapons, a floating player), the red look while berserk
public class SpriteCopy : MonoBehaviour
{
    SpriteRenderer of, sr;
    System.Func<bool> keep; // false: it goes. null: it stays as long as `of`

    public static SpriteRenderer Shadow(SpriteRenderer of) => Make("shadow", of, new Color(0,0,0,.4f), 3); // Order in Layer 3, like the other shadows
    public static SpriteRenderer Make(string name, SpriteRenderer of, Color color, int order, System.Func<bool> keep=null){
        var c = new GameObject(name).AddComponent<SpriteCopy>();
        c.transform.SetParent(of.transform, false);
        c.sr = c.gameObject.AddComponent<SpriteRenderer>();
        c.sr.color = color;
        c.sr.sortingLayerID = of.sortingLayerID;
        c.sr.sortingOrder = order;
        c.of = of; c.keep = keep;
        c.LateUpdate();
        return c.sr;
    }
    void LateUpdate(){
        if(of==null || keep!=null && !keep()){Destroy(gameObject); return;}
        sr.sprite = of.sprite; sr.flipX = of.flipX; sr.flipY = of.flipY;
    }
}

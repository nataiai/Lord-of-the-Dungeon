using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Door : Lock
{
    [SerializeField] Animator anim;
    [SerializeField] BoxCollider2D coll;

    public override void Unlock(){base.Unlock(); OpenDoor();}

    public void OpenDoor()
    {
        SoundPlayer.PlaySound(SoundPlayer.instance.sd_door_open);
        anim.enabled = true;
        coll.enabled = false;
        PlayOnce.ThenHide(this, anim);
    }
    public bool isOpen => !gameObject.activeSelf || !coll.enabled;
    public void CloseDoor(){ // DungeonRoom.Trap
        StopAllCoroutines(); // no ThenHide
        gameObject.SetActive(true);
        anim.enabled = true; anim.Rebind(); anim.Update(0); anim.enabled = false; // first frame: shut
        coll.enabled = true;
        PathFinding.Invalidate();
    }
    public void OpenNow(){coll.enabled = false; gameObject.SetActive(false);} // no animation: its room is hidden
}

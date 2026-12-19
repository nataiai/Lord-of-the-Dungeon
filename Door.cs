using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Door : Lock
{
    [SerializeField] Animator anim;
    [SerializeField] BoxCollider2D coll;
    [HideInInspector] public Door otherSide; // the door behind it, in the next room

    public override void Unlock(){
        base.Unlock(); OpenDoor();
        if(otherSide && IsLocked(otherSide.keyId)){otherSide.keyId = ""; otherSide.OpenNow();} // its room is hidden
    }
    // DungeonMap.Start: the doors at a RoomTrigger pair share a lock
    public static void Link(RoomTrigger a, RoomTrigger b, float range){
        Door da = Near(a, range), db = Near(b, range);
        if(!da || !db)return;
        da.otherSide = db; db.otherSide = da;
        if(IsLocked(da.keyId) && !IsLocked(db.keyId))db.LockAs(da);
        if(IsLocked(db.keyId) && !IsLocked(da.keyId))da.LockAs(db);
    }
    void LockAs(Door d){keyId = d.keyId; consumeKey = d.consumeKey; if(isOpen)CloseDoor();}
    public static Door Near(RoomTrigger t, float range){
        Door near = null;
        foreach(var d in t.room.GetComponentsInChildren<Door>(true)){
            float dist = Vector2.Distance(d.transform.position, t.transform.position);
            if(dist<=range && (!near || dist<Vector2.Distance(near.transform.position, t.transform.position)))near = d;
        }
        return near;
    }

    public void OpenDoor()
    {
        SoundPlayer.PlaySound(SoundPlayer.instance.sd_door_open);
        anim.enabled = true;
        coll.enabled = false;
        PlayOnce.ThenHide(this, anim);
    }
    public bool Covers(RoomTrigger t)=>!isOpen && coll.bounds.Intersects(t.GetComponent<Collider2D>().bounds);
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

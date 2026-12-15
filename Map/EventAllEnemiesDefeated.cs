using UnityEngine;
using UnityEngine.Events;

public class EventAllEnemiesDefeated : MonoBehaviour
{
    public UnityEvent onAllEnemiesDefeated;
    [Tooltip("On: every door in its room opens too (not locked ones)")]
    public bool openAllDoors;
    Enemy alive;


    void Update()
    {
        if (IsConditionTrue())
        {
            onAllEnemiesDefeated?.Invoke();
            if(openAllDoors)
                foreach(var d in GetComponentInParent<DungeonRoom>().GetComponentsInChildren<Door>())
                    if(!d.isOpen && !Lock.IsLocked(d.keyId))d.OpenDoor();
            PathFinding.Invalidate(); // doors opened
            print("ALL ENEMIES DEFEATED!");
            SoundPlayer.PlaySound(SoundPlayer.instance.sd_door_open);
            Destroy(gameObject);
        }
    }

    public bool IsConditionTrue()
    {
        if(alive!=null && alive.isActiveAndEnabled && alive.fights)return false;
        alive = Enemy.FindFighting(); // also finds newly summoned enemies
        if(alive!=null)return false;
        return true;
    }
}

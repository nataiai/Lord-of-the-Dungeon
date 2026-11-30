using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Summon order: each cooldown, the chatter with the fewest turns goes first, then the oldest request.
// Potions: chat types "potion" or "potion health". They wait in potionQ with potionSkill,
// or (Experimental.potionSamePool) in summonQ with the enemies and spawnSkill. A room gets potionsPerRoom, ever.
public partial class SimpleSummonDB : ISerializationCallbackReceiver{
    public void NewRoom(){Reset();potion.Reset();}

    public void AddPotion(string username, string name){
        var c = new SummonCommand("potion "+name.ToLowerInvariant(),username);
        if(Experimental.I.potionSamePool)Add(username,c);
        else potion.Add(username,c);
    }
    // GameManager.Update, before GetToSpawn: the potion whose turn it is, or null
    public Loot GetPotionToSpawn()=>PopPotion(potion) ?? PopPotion(this);
    Loot PopPotion(SummonLine line){
        var c = line.Pop("potion ");
        if(c==null)return null;
        string name = c.spawnableName.Replace("potion ","");
        var p = potion.potions.Find(x=>x && x.name.ToLowerInvariant().StartsWith(name));
        if(p==null || GameManager.Instance.currentRoom.potionsSpawned>=potion.potionsPerRoom)return null; // no cooldown used
        line.spawnSkill.Call();
        return p;
    }
    // Potions moved to Summondb > Potion > Potions: the ones set at the old place go there
    public void OnAfterDeserialize(){if(potion.potions.Count==0){potion.potions.AddRange(potions); potions.Clear();}}
    public void OnBeforeSerialize(){}
}

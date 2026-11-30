using System.Collections.Generic;

[System.Serializable]
public class SummonCommand{
    public string username;
    public string spawnableName;
    public string spawnableLocation;
    public SummonCommand(string spawnableName, string username="", string spawnableLocation=""){
        this.username = username; this.spawnableName = spawnableName; this.spawnableLocation = spawnableLocation;
    }
}

[System.Serializable]
public class SummonLine{ // a line of chat requests: summons, potions (AI/ChatPotion.cs)
    public Skill spawnSkill;
    public List<SummonCommand> summonQ=new();
    protected int indexQ=0;
    Dictionary<string,int> turns=new(); // per chatter

    public void Reset(){summonQ.Clear();indexQ=0;}
    public void Add(string name,SummonCommand command){
        if(summonQ.Count>300)Reset();
        summonQ.Add(command);
    }

    // moves the next request to q[from]
    protected SummonCommand Next(List<SummonCommand> q, int from){
        int best = from;
        for(int i=from+1;i<q.Count;i++)if(Turns(q[i])<Turns(q[best]))best = i;
        var c = q[best];
        q.RemoveAt(best);
        q.Insert(from,c);
        return c;
    }
    int Turns(SummonCommand c)=>turns.TryGetValue(c.username,out int n)?n:0;
    protected SummonCommand Count(SummonCommand c){turns[c.username] = Turns(c)+1; return c;}
    // the next request if the cooldown is over and its name starts with `kind` (its turn is counted), else null
    public SummonCommand Pop(string kind){
        if(!spawnSkill.isReady || summonQ.Count<=indexQ || !Next(summonQ,indexQ).spawnableName.StartsWith(kind))return null;
        return Count(summonQ[indexQ++]);
    }
}

[System.Serializable]
public class PotionLine : SummonLine{
    public List<Loot> potions=new();
    public int potionsPerRoom = 3;
    public PotionLine(){spawnSkill = new(){chatType = ChatType.potion, cooldown = 5};} //test: 10 later
}

[System.Serializable]
public partial class SimpleSummonDB : SummonLine{ // summon order, potions: AI/ChatPotion.cs
    public List<Enemy> summonableEnemy;
    public int limitPerPlayer = 10;
    public List<EnemySO> unlocked=new();
    public PotionLine potion = new();
    [UnityEngine.HideInInspector] public List<Loot> potions=new(); // old place of potion.potions
    // chat skills (AI/ChatSkills.cs). Short for testing; later berserk 15 s/60, invincible 10/60, shields 15/60, floating 10/30, earthquake 3/45
    public BuffSkill berserk = new(ChatType.berserk, BuffType.berserk, 3, 5);
    public BuffSkill invincible = new(ChatType.invincible, BuffType.invincible, 3, 5);
    public BuffSkill magicShield = new(ChatType.magicShield, BuffType.magicShield, 3, 5);
    public BuffSkill physicalShield = new(ChatType.physicalShield, BuffType.physicalShield, 3, 5);
    public BuffSkill floating = new(ChatType.floating, BuffType.floating, 5, 5);
    public BuffSkill earthquake = new(ChatType.earthquake, BuffType.stun, 3, 5);
    public BuffSkill[] skills => new[]{berserk, invincible, magicShield, physicalShield, floating, earthquake};

    public Enemy GetToSpawn(){
        if(!spawnSkill.isReady)return null;
        var output = _Pop();
        if(output!=null)spawnSkill.Call();
        return output;
    }
    public Enemy _Pop()=>summonQ.Count>indexQ?getEnemy(Count(Next(summonQ,indexQ++)).spawnableName):null;
    public void Unlock(EnemySO e){if(!unlocked.Contains(e))unlocked.Add(e);}
    public Enemy getEnemy(string enemyName){
        string n = enemyName.ToLowerInvariant().Trim();
        foreach(Enemy e in summonableEnemy)if(unlocked.Contains(e.enemyData) && e.enemyData.enemyName.ToLowerInvariant().Trim()==n)return e;
        return null;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Flags] public enum AutoVote{Weapons=1,Skills=2}

// Chat picks one of some names: types it, or "vote" and the name. One vote per chatter, again = moved
public class ChatVote{
    public static ChatVote current; // the open one
    public readonly List<string> options;
    public float end; // it doesn't close by itself
    public float timeLeft => Mathf.Max(end-Time.time, 0);
    readonly Dictionary<string,int> ballots = new(); // chatter: option
    static float nextVote, nextSkill;

    public ChatVote(List<string> options, float time){this.options = options; end = Time.time+time; current = this;}
    public void Close(){if(current==this)current = null;}
    // Chat.addToDB. true: it was a vote
    public bool Read(string username, string msg){
        string word = Key(msg);
        if(msg.TrimStart().StartsWith("vote ", System.StringComparison.OrdinalIgnoreCase))word = word.Substring("vote".Length);
        int i = options.FindIndex(o=>Key(o)==word);
        if(i<0 && word.Length>=Experimental.I.skillMinLetters){ // how only one of them starts
            var fits = options.FindAll(o=>Key(o).StartsWith(word, System.StringComparison.Ordinal));
            if(fits.Count==1)i = options.IndexOf(fits[0]);
        }
        if(i>=0)ballots[username] = i;
        return i>=0;
    }
    static string Key(string s)=>s.Replace(" ","").ToLowerInvariant();
    public int Votes(int option){
        int n = 0;
        foreach(var b in ballots.Values)if(b==option)n++;
        return n;
    }
    public int Winner(){ // a tie, no votes: one of them at random
        var top = new List<int>();
        for(int i=0;i<options.Count;i++){
            if(top.Count>0 && Votes(i)>Votes(top[0]))top.Clear();
            if(top.Count==0 || Votes(i)==Votes(top[0]))top.Add(i);
        }
        return top[Random.Range(0, top.Count)];
    }

    // GameManager.Update: made-up chatters vote at random (Experimental.autoVote)
    public static void Auto(ChatSkill[] skills){
        var x = Experimental.I;
        if(x.autoVote.HasFlag(AutoVote.Weapons) && current!=null && Time.time>nextVote){
            nextVote = Time.time+x.autoVoteEvery;
            current.ballots[Bot()] = Random.Range(0, current.options.Count);
        }
        if(x.autoVote.HasFlag(AutoVote.Skills) && Time.time>nextSkill){
            nextSkill = Time.time+x.autoSkillEvery;
            skills[Random.Range(0, skills.Length)].Vote(Bot());
        }
    }
    static string Bot()=>"auto"+Random.Range(0, 1000);
}

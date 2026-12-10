using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A chat vote between options: "vote 2", "vote spear". One per chatter, again = moved. The weapon room's
public class ChatVote{
    public static ChatVote current; // the open one (one at a time)
    public readonly List<string> options;
    readonly Dictionary<string,int> ballots = new(); // chatter: option
    readonly float end;
    public float timeLeft => end-Time.time;

    public ChatVote(List<string> options, float time){this.options = options; end = Time.time+time; current = this;}
    public void Close(){if(current==this)current = null;}
    // Chat.addToDB: a number (1, 2...) or how a name starts (3+ letters)
    public static void Vote(string username, string[] words){
        if(current==null || words.Length<2)return;
        var w = words[1].ToLowerInvariant();
        int i = int.TryParse(w, out int n) ? n-1 : w.Length<3 ? -1 : current.options.FindIndex(o=>o.StartsWith(w));
        if(i>=0 && i<current.options.Count)current.ballots[username] = i;
    }
    public void Add(string username, int option)=>ballots[username] = option; // the streamer: the last vote
    public string Counts(){ // for UI: "1 sword 4  2 spear 2"
        var t = new List<string>();
        for(int i=0;i<options.Count;i++)t.Add($"{i+1} {options[i]} {Votes(i)}");
        return string.Join("  ", t);
    }
    int Votes(int i){int c = 0; foreach(var b in ballots.Values)if(b==i)c++; return c;}
    public int Winner(){ // the most votes; tie or none: random
        var top = new List<int>();
        int most = -1;
        for(int i=0;i<options.Count;i++){
            int v = Votes(i);
            if(v>most){most = v; top.Clear();}
            if(v==most)top.Add(i);
        }
        return top[Random.Range(0, top.Count)];
    }
}

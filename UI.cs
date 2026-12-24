using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI : MonoBehaviour
{
    public LayoutGroup healthUI;
    List<Image> heart = new();
    public Sprite[] healthSprite = new Sprite[2]; // full, empty
    public Image leftWeapon,rightWeapon;
    public LayoutGroup skillSlot;
    public List<Image> skills = new();
    public List<Image> skillsReload = new();
    public Image[] wepImages; //get by correct index
    [UnityEngine.Serialization.FormerlySerializedAs("d_textBox")]
    public GameObject enemyNameTextbox; 
    public GameObject dialogueTextbox;
    [Tooltip("What chat cast and its open votes (chat can't be answered in chat): \"Bob +1: berserk!\" \"berserk 1/2 +Bob 9s\"")]
    public TMP_Text chatText;
    [Tooltip("An open vote: {0} the skill, {1} votes, {2} needed, {3} the last voter, {4} seconds left")]
    public string voteText = "{0} {1}/{2} +{3} {4:0}s";
    [Tooltip("A cast: {0} who opened the vote, {1} how many joined, {2} the skill")]
    public string castText = "{0} +{1}: {2}!";
    [Tooltip("Seconds a cast stays on Chat Text")]
    public float castTextTime = 4;
    [Tooltip("A room vote's box (Experimental > voteBox): where and how big, 1 = the whole screen")]
    public Rect voteBox = new(.02f,.3f,.25f,.35f);
    [Tooltip("Its first line: {0} seconds left. Then each option: {0} its name, {1} votes")]
    public string voteBoxTitle = "VOTE {0:0}s", voteBoxLine = "{0}  {1}";
    [Tooltip("Its letters, 1 = the screen's height")]
    public float voteBoxLetters = .03f;
    [Tooltip("The whole screen fades to this (AI/WeaponRoom.cs)")]
    public Color fadeColor = Color.black;
    [PlayModeOnly] public float fade; // 0 = clear, 1 = covered
    [Tooltip("On a RespawnPoint: what to do, then that it's done. Empty: nothing shown")]
    public string respawnAsk, respawnSet;
    TMP_Text dialogueTextLabel;
    string[] dialogueTextToShow;
    public float dialogueSpeed = 30; // typewriter: letters per second
    [Tooltip("Seconds a press does nothing after a line starts, and again once it's all there: no skipping by accident")]
    public float dialogueCooldown = .5f;
    [Tooltip("A dialogue that can't be skipped: seconds a line stays once it's all there")]
    public float dialogueWait = 2;
    float dialogueStart, dialogueTyped; // dialogueTyped: when the line was all there
    bool dialogueSkip, dialogueStay;
    TMP_Text enemyNameTextLabel;
    Coroutine d_hide;
    Image leftFill, rightFill;
    Image leftCharge, rightCharge;
    bool showCharge = false; // on when the weapon icons have a "Charge" image, like "Fill"
    Player player => GameManager.Instance.player;

    void Awake(){
        heart.Clear(); skills.Clear(); skillsReload.Clear();
        foreach(Transform o in healthUI.transform)heart.Add(o.GetComponent<Image>());
        foreach(Transform o in skillSlot.transform){var img = o.GetComponent<Image>(); skills.Add(img); skillsReload.Add(img.transform.GetChild(0).GetComponent<Image>());}
        enemyNameTextLabel = enemyNameTextbox.GetComponentInChildren<TMP_Text>();
        dialogueTextLabel = dialogueTextbox.GetComponentInChildren<TMP_Text>();
        leftFill = leftWeapon.transform.Find("Fill").GetComponent<Image>();
        rightFill = rightWeapon.transform.Find("Fill").GetComponent<Image>();
        if(showCharge){
            leftCharge = leftWeapon.transform.Find("Charge").GetComponent<Image>();
            rightCharge = rightWeapon.transform.Find("Charge").GetComponent<Image>();
        }
    }
    void Start(){
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = GameManager.Instance.uiCam;
        gameObject.AddComponent<MiniMap>();
        gameObject.AddComponent<TouchControls>();
        UpdateWeap();
    }
    void Update(){
        UpdateWeap();
        UpdateMaxHP(player.maxHP); UpdateHP(player.HP);
        UpdateSkill();
        if(chatText)chatText.text = ChatText();
        UpdateDialogue();
    }

    public void ShowText(string txt){
        if(string.IsNullOrEmpty(txt))return;
        enemyNameTextLabel.SetText(txt);
        if(d_hide!=null)StopCoroutine(d_hide);
        d_hide = StartCoroutine(d_foo());
    }
    IEnumerator d_foo(){
        enemyNameTextbox.SetActive(true);
        yield return new WaitForSeconds(2);
        enemyNameTextbox.SetActive(false);
    }
    public void UpdateMaxHP(int maxHP){
        Transform t = healthUI.transform;
        while(heart.Count<=maxHP)heart.Add(Instantiate(heart[0],t.position,Quaternion.identity,t));
        for(int i=1;i<heart.Count;i++)heart[i].enabled = i<maxHP;
    }
    public void UpdateHP(int HP){for(int i=0;i<heart.Count;i++)heart[i].sprite = healthSprite[i<HP?0:1];}
    public void UpdateSkill(){
        var db = GameManager.Instance.summondb;
        Skill[] skill = {db.spawnSkill, Experimental.I.potionSamePool?db.spawnSkill:db.potion.spawnSkill}; // summon, potion
        for(int i=0;i<skillsReload.Count && i<skill.Length;i++)skillsReload[i].fillAmount=skill[i].getReloadPercent();
    }
    string ChatText(){ // the open votes and what chat cast lately
        string t = "";
        foreach(var s in GameManager.Instance.summondb.skills){
            var v = s.votes;
            if(s.castBy.Count>0 && Time.time<s.castAt+castTextTime)t += string.Format(castText, s.castBy[0], s.castBy.Count-1, s.chatType)+"\n";
            if(s.isVoting)t += string.Format(voteText, s.chatType, v.Count, s.need, v[v.Count-1], s.until-Time.time)+"\n";
        }
        return t.Trim();
    }
    public void UpdateWeap(){
        UpdateWeap(player.lWeapon, wepImages[0], leftFill, leftCharge);
        UpdateWeap(player.rWeapon, wepImages[1], rightFill, rightCharge);
        foreach(var p in GameManager.Instance.players){UpdateWeap(p.lWeapon); UpdateWeap(p.rWeapon);} // their own icons, if set
    }
    void UpdateWeap(HoldingWeapons hand)=>UpdateWeap(hand, hand.icon, hand.iconFill, hand.iconCharge);
    void UpdateWeap(HoldingWeapons hand, Image icon, Image fill, Image charge){ // null: not shown
        if(fill)fill.fillAmount=hand.getReloadPercent();
        if(charge)charge.fillAmount=hand.getChargePercent();
        if(icon && hand.weapon!=null)icon.sprite = hand.weapon.uiWep;
    }
    public void Dialogue(string[] text, bool canSkip=true, bool stay=false){ // !canSkip: goes on by itself. stay: the last line, until Dialogue(null)
        dialogueTextToShow=text;
        dialogueSkip=canSkip;
        dialogueStay=stay;
        dialogueStart=dialogueTyped=Time.time;
        GameManager.Instance.controller.attackLeft.isPressedOnce("dialogue");
    }
    public float DialogueTime(string[] text){ // seconds, when nobody skips
        float t = 0;
        foreach(var line in text)t += line.Length/dialogueSpeed+dialogueWait;
        return t;
    }
    public bool inDialogue => dialogueTextToShow!=null && dialogueTextToShow.Length>0;
    void OnGUI(){ // a fade, a room vote, for now
        if(fade>0){
            GUI.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, fade);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        var v = ChatVote.current;
        if(v==null || !Experimental.I.voteBox)return;
        string t = string.Format(voteBoxTitle, v.timeLeft);
        for(int i=0;i<v.options.Count;i++)t += "\n"+string.Format(voteBoxLine, v.options[i], v.Votes(i));
        var style = new GUIStyle(GUI.skin.box){fontSize = (int)(voteBoxLetters*Screen.height), alignment = TextAnchor.UpperLeft};
        GUI.Box(new Rect(voteBox.x*Screen.width, voteBox.y*Screen.height, voteBox.width*Screen.width, voteBox.height*Screen.height), t, style);
    }
    void UpdateDialogue(){
        if(dialogueTextToShow==null||dialogueTextToShow.Length==0){
            dialogueTextbox.SetActive(false);
            return;
        }
        player.froze();
        player.invincibleTime = Time.time+1;
        player.lWeapon.lastUse = player.rWeapon.lastUse = Time.time;
        dialogueTextbox.SetActive(true);
        dialogueTextLabel.SetText(dialogueTextToShow[0]);
        int shown = (int)((Time.time-dialogueStart)*dialogueSpeed); // typewriter
        dialogueTextLabel.maxVisibleCharacters = shown;
        bool typed = shown>=dialogueTextToShow[0].Length;
        if(!typed)dialogueTyped=Time.time;
        float since = Time.time-(typed ? dialogueTyped : dialogueStart);
        bool pressed = GameManager.Instance.controller.attackLeft.isPressedOnce("dialogue"); // too early: that press is used up
        if(dialogueSkip ? pressed && since>=dialogueCooldown : typed && since>=dialogueWait){
            if(!typed){dialogueStart-=9999;return;}
            if(dialogueStay && dialogueTextToShow.Length==1)return;
            dialogueStart=dialogueTyped=Time.time;
            if(dialogueTextToShow.Length==1)dialogueTextToShow=null;
            else dialogueTextToShow = dialogueTextToShow[1..];
        }
    }
}

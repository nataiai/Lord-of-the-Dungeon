using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI : MonoBehaviour
{
    public LayoutGroup healthUI;
    [Tooltip("PvP (AI/PvpRoom.cs): player 2's hearts, children like Health UI's. Shown only then")]
    public LayoutGroup healthUI2;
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
    [Tooltip("Weapon room vote: {0} the options with their votes, {1} seconds left (AI/ChatVote.cs)")]
    public string chatVoteText = "VOTE {0}  {1:0}s";
    [Tooltip("Seconds a cast stays on Chat Text")]
    public float castTextTime = 4;
    TMP_Text dialogueTextLabel;
    string[] dialogueTextToShow;
    public float dialogueSpeed = 30; // typewriter: letters per second
    float dialogueStart;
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
        UpdateWeap();
    }
    void Update(){
        UpdateWeap();
        UpdateMaxHP(player.maxHP); UpdateHP(player.HP);
        if(healthUI2){healthUI2.gameObject.SetActive(PvpRoom.on); if(PvpRoom.on)UpdateHP(healthUI2, PvpRoom.other.HP);}
        UpdateSkill();
        if(chatText)chatText.text = ChatText();
        UpdateDialogue();
    }

    public void ShowText(string txt){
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
    void UpdateHP(LayoutGroup ui, int HP){int i = 0; foreach(Transform o in ui.transform)o.GetComponent<Image>().sprite = healthSprite[i++<HP?0:1];}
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
        if(ChatVote.current!=null)t += string.Format(chatVoteText, ChatVote.current.Counts(), ChatVote.current.timeLeft);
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
    public void Dialogue(string[] text){
        dialogueTextToShow=text;
        dialogueStart=Time.time;
        GameManager.Instance.controller.attackLeft.isPressedOnce("dialogue");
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
        if(GameManager.Instance.controller.attackLeft.isPressedOnce("dialogue")){
            if(shown<dialogueTextToShow[0].Length){dialogueStart-=9999;return;}
            dialogueStart=Time.time;
            if(dialogueTextToShow.Length==1)dialogueTextToShow=null;
            else dialogueTextToShow = dialogueTextToShow[1..];
        }
    }
}

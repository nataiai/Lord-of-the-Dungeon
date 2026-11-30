** KeyBronze keyId ("bronze") must match door/chest keyId **

# Weapons update: throwing, boomerang, keys, loot slide

>> Fields and small hooks sit next to code like it (UI in UI.cs, summon fields in SummonDB.cs); the logic is in AI/.
>> [TWEAK] = a setting designers can change.  [SETUP] = assign once or it won't work.

[TWEAK]  Experimental > Weapons: throwing, boomerangReturns, yoink, locks  (untick = feature off)


Throw      hold Q / pad X + weapon button. Lands as loot; the hand goes back to Fist (Unequip).
[TWEAK]    Weapon > Throw Settings (foldout): initSpeed, knockback, canThrow, isBounce, and
             damage        x the weapon's damage (0.5 = half, 0 = none), x attack, rounded down
             deceleration  0 = flies until a wall
             size          radius it hits with
             maxHits       0 = no limit
             bounciness    speed kept per bounce
             spinSpeed     0 = flies point first (a boomerang spins with this too)
             spriteAngle   which way the art points (0 = right)
             shadowHeight  how high it flies above its shadow (0 = no shadow)

Charge     hold a weapon button: one normal attack, then it charges (player glows when ready). Let go: the skill.
[TWEAK]    Experimental > Player > chargeSkills (untick = feature off)
[SETUP]    Charge UI (off): give LeftWeapon / RightWeapon a "Charge" child Image (Filled, like "Fill"),
           then set showCharge = true in UI.cs
[TWEAK]    Weapon > Charge Settings (foldout): autoAttack (holding keeps attacking, the old way), chargeTime,
             skill   Multi (normal attacks in a row, the default; interval 0 = one per cooldown) / Big (one big hit) / Spin (hits all around) / Volley (fan of shots) / Flurry (quick hits) / Lunge (dash, then hit)
             damage  x the weapon's damage;  count, interval, spread, size, dashSpeed  show only for the skills that use them
             Multi   noKnockback (hits don't push back), stun (stunned until the next hit): ticks
             Spin    spinCount (8 = every 45 degrees, 3 = every 120), spinAnim: the facing swing anim, turned toward every hit (default on),
                     spinRandom: the first hit in front, the others in random directions
           Set now: Fist, KeyBronze, GameBreaker autoAttack. Sword1 Spin, Zweihander Big, Rapier Flurry,
           Spear1 Lunge, Arrow Volley, RodFire1 Big, RodIce1 Spin.

Hit effect Weapon > hitEffect: a prefab made on each enemy it hits (swung, shot, thrown), plays its animation once.
           Each weapon its own prefab (or prefab variant) = its own hit animation.

Chat       no internet, a drop or Twitch down never stops the game: chat tries again by itself (about every 20 s).
           Quiet for 10 s: it pings Twitch; no answer for 20 s: it reconnects (Lexone, Twitch, WebGL, YouTube).
[TWEAK]    IRC object: untick connectIRCOnStart, or the game can freeze at load when Twitch can't be reached.

Buffs      Weapon > Buff > Type is a mask: tick several at once (burn + slow ...). power = burn / heal HP per second

Boomerang  a weapon of type Boomerang: its attack comes back through walls. The hand waits until it's back.
[TWEAK]    Weapon > boomerangDeceleration  slow-down going out

Keys       >> a weapon with a keyId is a key. A Door / Chest / Lock with a keyId is locked.
           The key with the same keyId opens it, swung or thrown.
[TWEAK]    keyId on the weapon and on the Door / Chest;  consumeKey = key is used up (default off)

Loot       dropped loot slides and bounces (placed loot stays put; still falls in Holes).
[TWEAK]    in code: LootYoink.speed / deceleration / bounciness (AI/Yoink.cs)

PlayOnce   AI/PlayOnce.cs: play an animation once, then hide / destroy. Use it anywhere.
           Door opens with it (plays once, then gone); the heal effect lasts as long as its animation.

Mini map   top right all the time. M (gamepad Select): the big map, moved with the move keys / stick (player can't move or attack).
           Shows rooms you've been in (the one you're in brighter), doors (yellow = leads to a room you haven't been in),
           a ? just past each door to a room you haven't entered, and you (red). AI/MiniMap.cs, made by UI.Start.
           The room you're in is filmed live (enemies, you); a room you left keeps its last picture.
[TWEAK]    Experimental > miniMap (off: no corner map, M still works), bigMapPauses (on: the big map pauses the game). In Play mode: UI > MiniMap scales, colors, panSpeed

Summon     each cooldown, the chatter with the fewest turns goes first, then the oldest request (AI/ChatPotion.cs).
           e.g. A A . A B . A B . A B  (. = cooldown done)  spawns  A A B B A ...  One spammer can't make the others wait.
           A new room clears the summon and potion lines (the spawn counts stay).

Potions    chat types "potion" (the first one) or "potion health" (how its name starts): it appears near the player.
           A room gets a few, ever (coming back doesn't refill). Full: the request is dropped.
[SETUP]    TwitchChat > Summondb > Potion > Potions: Loot prefabs (Loot Type = Instant Item, Instant Item = HealthBone, a sprite).
           It slides out like dropped loot. Prefabs set at the old place (Summondb > Potions) move there by themselves
[TWEAK]    Summondb > Potion > Potions Per Room (3)
           UI: skill slot 2 (the 2nd child of Skill Slot) shows the potion cooldown, like slot 1 shows summon
[TWEAK]    Experimental > Chat > potionSamePool
             off  own line, Summondb > Potion > Spawn Skill > Cooldown (5 for testing, 10 later), its own turn counts
             on   waits in the summon line with the enemies, uses Spawn Skill's cooldown



# Enemies and chat skills update

Enemies    a life span of 24 hours (game time).
           Not noticed you yet and pushed off its spot (a hit, an earthquake): it walks back there and stands still.
           A stunned player (knocked back, frozen, a Lunge dash, earthquake shakes) stops at a doorway: no push into the next room.
[TWEAK]    Enemy data > Buff Resistance: buffs that don't work on it (tick several); the rest of a buff still does
[TWEAK]    Enemy data > Is Magical: its touch is magic damage (attackMagic). Ghost: on

Reset      you leave a room: its enemies freeze. You come back: each one is reset once, by how long you were away.
[TWEAK]    Experimental > Enemy reset
             resetPosition  back to where it started;  walkBack: walks there at its speed (off: straight there)
             resetHealth    heals enemyRegen HP per second away (0 = full at once)
             forgetPlayer   waits until you come within its noticeRange again
             clearBuffs     burn, slow... end
             pauseLifeSpan  time away doesn't count toward its 24 hours

Chat skills a one-word chat message votes: berserk, invincible, magicshield, physicalshield, floating, earthquake (or quake).
           Any start of the word with 3+ letters works ("ber", "inv", "phy", "float", "qua"). "F" or "b" is no vote.
           Enough different chatters within 20 s: it casts and its cooldown starts. Too few: the vote just ends.
           Need = crowdNeed x sqrt(chatters with any command in the last 2 min), at least 1 (1-2 chatters: 1, 3-6: 2, 7-12: 3).
           On cooldown, or earthquake in a room with no enemies (chests don't count): the word is ignored.
           berserk     damage x2 at full HP up to x4 at 0 HP; no healing. The player looks red
           invincible  no damage, no knockback
           magicshield / physicalshield  no magic / no physical damage (burn is physical)
           floating    the player floats over a shadow: holes don't take it (still over one when it ends: it falls),
                       knockback slides further
           earthquake  stuns the room's enemies and the player (not if invincible, floating or in hit invincibility),
                       then shakes them all, each a random way
[TWEAK]    Experimental > Chat > chatSkills (off: words do nothing), skillKeys (test: keys 1-6 vote as one chatter "keys"), crowdNeed
[TWEAK]    TwitchChat > Summondb > Berserk ... Earthquake: Cooldown, Buff (Duration, Effect: a prefab shown on the player).
             Floating: Height, Rise Time, Friction.  Earthquake: Knockback, Shakes, Shake Time.
             Durations and cooldowns are short for testing (cooldowns 5 s).
[SETUP]    UI > Chat Text: a TextMeshPro text for "Ann +2: earthquake!" and open votes "berserk 1/2 +Ann 9s"
             (the game can't answer in chat). Empty: no feedback

# Dev (code only)

ShowIf     AI/ShowIf.cs: [ShowIf("skill", WeaponSkill.Big)] on a field = Inspector shows it only for those values. Use it anywhere.
           Several on one field: all must match. Experimental > Inspector > useShowIf off: every field shows.

Chat skill a new one: a ChatType at the END of the enum (saved as numbers), a row in Chat.commands,
           a case in Chat.addToDB. Queued ones: like potions (AI/ChatPotion.cs AddPotion / GetPotionToSpawn).

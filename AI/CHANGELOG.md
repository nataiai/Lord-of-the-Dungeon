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

Enemies    Experimental > Enemy reset, while you're out of their room (worked out when you come back):
             resetPosition  back to where they started: walkBack (along the path, as far as their speed gets them) or straight there
             resetHealth    heal enemyRegen HP per second (0 = back to full)
             forgetPlayer, clearBuffs, pauseLifeSpan (their 24 hour life span stops)
[TWEAK]    Enemy data > Buff Resistance: buffs that don't work on it (tick several). An enemy now lives 24 h (was 6 min).

Doors      a knockback can't push a player on a door through it: it stops there, like at a wall.

Mini map   top right all the time. M (gamepad Select): the big map, moved with the move keys / stick (player can't move or attack).
           Shows rooms you've been in (the one you're in brighter), doors (yellow = leads to a room you haven't been in),
           a ? just past each door to a room you haven't entered, and you (red). AI/MiniMap.cs, made by UI.Start.
           The room you're in is filmed live (enemies, you); a room you left keeps its last picture.
[TWEAK]    Experimental > miniMap (off: no corner map, M still works), bigMapPauses (on: the big map pauses the game). In Play mode: UI > MiniMap scales, colors, panSpeed
Map        Experimental > Map > procGen: a new map each run from the scene's rooms, joined door to door at random
           (a door's way out is where its partner is in the scene). procGenSeed 0 = new each run, the seed is in the Console.
[SETUP]    each RoomTrigger: a child "Wall" (off), shown when its door leads nowhere.
[TWEAK]    procGenRooms: then copies of the scene's rooms (not the start, not ones paired by hand) until this many. 0 = no copies.
           The boss rooms come last, at the room most doors from the start, a rest room (roomType) just before them.
           Treasure rooms (Room Type) are dead ends: joined last, at a door left over, with nothing behind them
           (one may sit behind the boss room). No door left that faces it: it's left out, like any room that fits nowhere.
           Copies are of enemies / traps / rest rooms only: the other kinds are there as often as in the scene.
           A boss or treasure room that fits no door: a warning in the Console.
           Room Types weapons, village: there for those rooms to come (placed anywhere, never copied).
[TWEAK]    DungeonMap > Room Places: a row per Room Type: At (any / deadEnd / last / after: behind a room of After),
           Copy (copies fill up to procGenRooms). No row: anywhere, never copied.
           DungeonRoom > Gen > Chance: each room and copy of it is in the map (1 = always). Left out: stays hidden.
[SETUP]    a new Room Type needs its music in SoundPlayer > Room Type List / Room Music List, or its room is silent.

Versus     player vs chat: while you're in a versus room chat's summons come faster and chat can summon its specials
room       ("summon <name>", the name is the special's Enemy data > Enemy Name). Leaving puts both back. AI/VersusRoom.cs
           A special the player killed stays this room's; its loot is its prefab's (a summon made from a kill drops none).
[SETUP]    the room: Room Type = versus (by hand), Add Component > Versus Room, its Specials: enemy prefabs.
[TWEAK]    Versus Room > Summon Speed (2 = twice as fast, testWithoutChat too). Rage: starts full, then every Rage Window
           seconds it's chat's summon rate: Calm Rate x normal (1 / Spawn Skill cooldown) or slower = 0, Summon Speed x = full.
           Summons come 1x (rage 0) to Summon Speed x (full). Seconds: then the doors open once rage is 0, enemies or not
           (0 = no timer: with All Enemies Defeated they stay shut while chat summons).

Chat skills chat types a skill's word (3+ letters: "ber" works). A crowd vote casts it; its buff goes on every player.
             berserk     attack x2 at full HP up to x4 (Summondb > Berserk > Full / No HP Damage), no healing (15 s)
                         The player looks red (Berserk > Color: a copy on top, AI/SpriteCopy.cs, for now; nicer: an aura prefab in Berserk > Buff > Effect)
             invincible  no damage, no knockback (10 s)
             shields     magicshield / physicalshield: block magic / physical damage (15 s). Enemy data > isMagical: its touch is magic (Ghost)
             earthquake  or quake (cooldown 45): shakes push every enemy (chat's and chests too) and every player at once,
                         each a random way (Summondb > Earthquake > Knockback; Shakes in Shake Time: 30 in 1.5 s), stunned until 3 s after the last.
                         Not a player while invincible (buff, or the frames after a hit).
                         Experimental > Chat > quakeNeedsEnemies: on = no enemies, no votes (it would only stun the players)
                         An enemy that hasn't seen you walks back to where it was (after it's shaken off its spot; Experimental > resetPosition on)
             floating    holes don't take the player (10 s, cooldown 30); if it ends over a hole, the player falls. Earthquakes don't shake it.
                         The player floats up (Summondb > Floating > Height, Rise Time), a shadow stays below like a
                         thrown weapon's, and lands as it ends.
                         Friction: how fast knockback slows down in the air (1 = like the ground, 0 = slides on until the stun ends)
           A vote: it casts when need chatters typed the word within voteTime (20 s) of the first one. Typing it again does nothing.
             need = voteNeed, or (0) crowdNeed x sqrt(chatters with a command in the last activeTime: 2 min), at least 1 (1-2: 1, 3-6: 2, 7-12: 3, 100: 10)
             Time up: nothing, no cooldown used. On cooldown: no votes. Several skills can be voted at once
[TWEAK]    Summondb > each skill: Cooldown (60 unless its line says), Buff (duration as its line says, effect prefab). To test: short ones there
[TWEAK]    Experimental > Chat > chatSkills (off: the words do nothing), voteNeed (0: by crowdNeed), crowdNeed (1; 0 = one chatter is enough), voteTime,
             activeTime, skillMinLetters (3)
[TWEAK]    Experimental > Chat > skillKeys: number keys vote, like one chatter named keys, in Summondb's order (1 berserk, 2 the next...).
             The Arrows player attacks on the numpad, not these
[SETUP]    UI > Chat Text: a TMP text. It shows the votes ("berserk 1/2 +Ann 9s") and what chat cast ("Ann +1: berserk!")
[TWEAK]    UI > Vote Text, Cast Text: what it says ({0}, {1}... as their tooltips say). Cast Text Time: how long a cast stays

Summon     each cooldown, the chatter with the fewest turns goes first, then the oldest request (ChatLine in Connector/SummonDB.cs).
           e.g. A A . A B . A B . A B  (. = cooldown done)  spawns  A A B B A ...  One spammer can't make the others wait.
           A new room clears the summon and potion lines (the spawn counts stay).

Potions    chat types "potion" (the first one) or "potion health" (how its name starts): it appears near the player.
           A room gets a few, ever (coming back doesn't refill). Full: the request is dropped.
[SETUP]    TwitchChat > Summondb > Potion > Potions: Loot prefabs (Loot Type = Instant Item, Instant Item = HealthBone, a sprite).
           It slides out like dropped loot
[TWEAK]    Summondb > Potion > Potions Per Room (3)
           UI: skill slot 2 (the 2nd child of Skill Slot) shows the potion cooldown, like slot 1 shows summon
[TWEAK]    Experimental > Chat > potionSamePool
             off  own line, Summondb > Potion > Spawn Skill > Cooldown (5 for testing, then 10)
             on   waits in the summon line with the enemies, uses Spawn Skill's cooldown


# Co-op: 2, 3 or more players

Players    every active Player in the scene plays. GameManager > Player is player 1:
           the HUD's weapon icons, map and dialogue are player 1's.
[SETUP]    an extra Player: copy player 1 (drop its camera / AudioListener if it has them), give it a Controller
           (Add Component > Controller, unless it has one) and pick its Control.
[TWEAK]    Controller > Control
             WASD     WASD moves, O / P attack, Q throw, M map. The mouse: only alone, with Experimental > disableMouse off
             Arrows   arrow keys move, Numpad 1 / 2 attack, Numpad 0 throw, Numpad . map
             Gamepad  Pad: which one, by plug order (0 = the first). Not plugged in: stands still
           Moving aims (arrow keys don't aim any more). A gamepad no longer takes over WASD: alone with one, pick Gamepad.

Camera     alone: follows you, as before. 2+: stays on the room (rooms should fit the screen).

Doors      2+: a door holds you until all the others stand on it. The one who walks through then takes everyone along:
           all move by the vector from this door's RoomTrigger to the other room's.
           The room's doors close (trap) when the last one steps off the door into the room.
           Through = out the door's far side, toward the other room (1 player too). Out a side: still in this room.
[SETUP]    RoomTriggers: each one the doorway's full width, its far side at the doorway, deep enough for every player at once.
           A door's two: the same size, lined up across the doorway, on open floor with open floor right behind (you come out there).

Health     one for everyone (the hearts, player 1's Max HP). At 0 everyone goes back to the first room.

Icons      every player's hand can have its own weapon icons (e.g. at its feet), none by default. The HUD's are player 1's.
[SETUP]    Player > L Weapon / R Weapon > Icon (the weapon), Icon Fill (reload), Icon Charge: UI Images, e.g. on a world-space
             Canvas under the player. Fill and Charge: Image Type Filled. Empty: not shown.

Enemies    chase a player: the nearest when they pick, and they pick again now and then
           (Experimental > Enemy AI > switchTime: about every 3 s; 0 = always the nearest). They hurt whoever they touch.
Spawns     chat enemies come by each player in turn, potions too (their own turns). Kept off every player, not only player 1.
[TWEAK]    Experimental > Chat > spawnSpeedPerPlayer: chat spawns come this much faster per extra player, so each player
             gets as many as alone. 1 (default): 2 players 2x, 3 players 3x. 0: as alone.
             Spawn Skill's reload icon and testWithoutChat follow it. Potions too while they share the summon line (potionSamePool).
[SETUP]    TwitchChat > Summondb > Spawn Skill > Chat Type: keep summon (the default), else it doesn't speed up.


# Dev (code only)

Players    GameManager.players: every Player (player 1 too), found in Awake. A Player uses the Controller on it, else GameManager's.

ShowIf     AI/ShowIf.cs: [ShowIf("skill", WeaponSkill.Big)] on a field = Inspector shows it only for those values. Use it anywhere.
           Several on one field: all must match. Experimental > Inspector > useShowIf off: every field shows.

Chat skill a new one: a ChatType at the END of the enum (saved as numbers), a row in Chat.commands,
           a case in Chat.addToDB. Queued ones: a ChatLine child, like AI/ChatPotion.cs.
           Voted ones: a ChatSkill child (AI/ChatSkill.cs: its word and buff in its constructor; override Cast(p) for more than its buff
           on each player, or Cast() for one cast for all), a Summondb field, in Summondb.skills. No case in addToDB: ChatSkill.Read votes.

Room kind  a new one: a RoomType at the END of the enum (saved as numbers). Where the map puts it and if it's copied:
           a row in DungeonMap > Room Places (not there: anywhere, never copied). What it does while the player is in it:
           a RoomEvent child on the room (AI/RoomEvent.cs: Enter, Leave), like AI/VersusRoom.cs.

Weapon     chat votes the player's right hand. AI/WeaponRoom.cs, AI/ChatVote.cs
room       Coming in stuns the player (Stun Time). Chat votes Vote Time seconds: "vote 2", "vote spear" (3+ letters).
           Time up: the spot the streamer stands on is the last vote; most votes wins (tie: random). The player walks to
           it, the old right-hand weapon drops there. Chat's pick stays in the right hand (no swap, no throw) until the
           next weapon room, through death too. The others vanish (Experimental > destroyUnpicked off: they stay as loot).
           Leaving before time up: the vote starts again next visit. Picked once: the room does nothing after.
[SETUP]    the room: Room Type = weapons, Add Component > Weapon Room: Weapons, Spots (SpriteRenderers, one per weapon),
           Drop At. On Voted: e.g. the exit Door's OpenDoor. UI > Chat Text shows the vote (UI > Chat Vote Text).
[TWEAK]    Weapon Room > Vote Time (30), Stun Time (3), Spot Range, Reach, Walk Time.

Trap room  chat takes part: "trap 2" fires trap 2 (each its own cooldown), "go up/down/left/right" moves the player
           a step that way. Cleared once the player leaves by another door than the one it came in by: then chat's part
           is over, later visits too. AI/TrapRoom.cs
[SETUP]    the room: Room Type = traps, Add Component > Trap Room. Traps: one row per trap, its Fire event = what it does
           (e.g. a spike's Animator.Play, turning a hole on); its number is its row (1, 2...).
[TWEAK]    Trap Room > a trap's Cooldown, Step Time (how long a "go" walks), Step Cooldown, Door Range.

PvP        a PvP Room on a room (the village, probably): while 2+ players are in it, player 2 is player 1's enemy
           (Team.Player2), each has its own HP. Chat and its summons stay as they are (the enemy of both).
           At 0 HP: the usual death, everyone back to the first room, everyone's HP full. Leaving: the shared HP is
           the lower of the two. One player: nothing changes. AI/PvpRoom.cs
[SETUP]    the room: Room Type = village, Add Component > PvP Room. UI > Health UI 2: a copy of Health UI (as many
           hearts as Max HP), for player 2. Player 2's weapons: its hands' own icons (Player > R/L Weapon > Icon).

Door vote  a Door Vote on a room: coming in, its doors shut and chat votes which one opens ("vote 2", "vote left"
           = how the Door's name starts). The others stay shut till the player leaves. Once per room. AI/DoorVote.cs
           Leaving before time up (death): the doors open again and the vote starts again next visit.
           A locked door isn't voted on. With enemies: the pick opens once they're gone.
[SETUP]    the room: Add Component > Door Vote, Doors: 2+ of its Doors, named so chat can say them (left, right...).
           Its All Enemies Defeated event: no Open All Doors, or the losers open too.
[TWEAK]    Door Vote > Vote Time (15).

Tiers      Experimental > procGenTiers (with procGen): the map is built tier by tier, not by procGenRooms.
           Lowest tier first; a room joins a room of its own tier or of the tier placed just before (2 joins 1.5,
           so a 1.5 room with quota 1 is the one junction between 1 and 2). Musts first, then random picks (Chance
           rolls) until the tier's quota. A room is used once, then copied, up to its Amount.
           Boss (last) and treasure (deadEnd) rooms still come at the end, as before.
[TWEAK]    DungeonRoom > Gen: Tier, Amount, Must, Chance. DungeonMap > Tier Quotas: tier, quota (no row: every room, Amount each).
Random     DungeonRoom > Gen: Enemies (prefabs), Spawn Points (objects in the room), Count (min, max).
enemies    At the start each room gets that many, each on a different spot. With procGen: same seed (procGenSeed), same enemies.
           A resetOnDeath room comes back with the same ones.

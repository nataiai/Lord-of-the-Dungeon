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

Chests     not counted as enemies (Enemy.fights / Enemy.FindFighting): rooms with chests clear, Needs Enemies skips them.
Mimic      Mimic.cs, a Chest: a chest until it's hit, then an enemy: bites, turns to you, takes damage, dies (counts as one).
           Back in its place after you leave (Experimental > forgetPlayer, resetPosition): a closed chest again, facing as at the start.
[SETUP]    a chest prefab with Mimic instead of Chest, its own Enemy Data (speed, HP; Chest's has speed 0), an Animator for awake.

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

Dialogue   [TWEAK] UI > Dialogue Cooldown: a press does nothing this long after a line starts, and again once it's all there.
           Dialogue Wait: how long a line stays in a dialogue that can't be skipped (Can Skip, on each Dialogue; WeaponRoom's never can).

God mode   G (phone: the God button): every player hit does 100, max HP 20. Again: off. To test only.
[TWEAK]    Experimental > Player > godMode (off: G and the button do nothing), godDamage, godHP

Restart    hold R (phone: the Restart button): the scene again, a new map. Chat connects again by itself.
[SETUP]    the scene has to be in Build Settings.
[TWEAK]    Experimental > Player > restart (off: neither does anything), restartHold (seconds), Map > procGenSeed (not 0: the same map each time)

Mini map   top right all the time. M (gamepad Select): the big map, moved with the move keys / stick (player can't move or attack).
           Shows rooms you've been in (the one you're in brighter), doors (yellow = leads to a room you haven't been in),
           a ? just past each door to a room you haven't entered, and you (red). AI/MiniMap.cs, made by UI.Start.
           The room you're in is filmed live (enemies, you); a room you left keeps its last picture.
[TWEAK]    Experimental > miniMap (off: no corner map, M still works), bigMapPauses (on: the big map pauses the game). In Play mode: UI > MiniMap scales, colors, panSpeed

Chat skills chat types a skill's word (3+ letters: "ber" works). A crowd vote casts it; its buff goes on every player.
             berserk     attack x2 at full HP up to x4 (Summondb > Berserk > Full / No HP Damage), no healing (15 s)
                         The player looks red (Berserk > Color: a copy on top, AI/SpriteCopy.cs, for now; nicer: an aura prefab in Berserk > Buff > Effect)
             invincible  no damage, no knockback (10 s)
             shields     magicshield / physicalshield: block magic / physical damage (15 s). Enemy data > isMagical: its touch is magic (Ghost)
             earthquake  or quake (cooldown 45): shakes push every enemy (chat's too; not chests, sleeping mimics) and every player at once,
                         each a random way (Summondb > Earthquake > Knockback; Shakes in Shake Time: 30 in 1.5 s), stunned until the push slows down.
                         Not a player while invincible (buff, or the frames after a hit).
                         Summondb > Earthquake > Needs Enemies: on = no enemies, no votes (it would only stun the players)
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

Death      HP is shared. Everyone goes back to the start, each where it started (not all on one spot).
Respawn    a RespawnPoint: step on it, press a weapon button, and every player comes back there from then on (AI/RespawnPoint.cs).
[SETUP]    an object in a room with a trigger Collider2D and RespawnPoint, on open floor. Chosen Look: an object shown while it's chosen.
[TWEAK]    RespawnPoint > spacing (co-op). UI > respawnAsk, respawnSet: its texts (empty: none)

Off        a Player turned off (or falling in a Hole) does nothing at doors, doesn't hold one for the others, isn't chased.

Camera     alone: follows you, as before. 2+: stays on the room (rooms should fit the screen).

Doors      2+: a door holds you until all the others stand on it. The one who walks through then takes everyone along:
           all move by the vector from this door's RoomTrigger to the other room's.
           The room's doors close (trap) when the last one steps off the door into the room.
           Until then its enemies don't notice you and can't be hit (chests too). [TWEAK] Experimental > Enemy AI > doorTruce
           Through = out the door's far side, toward the other room (1 player too). Out a side: still in this room.
[SETUP]    RoomTriggers: each one the doorway's full width, its far side at the doorway, deep enough for every player at once.
           A door's two: the same size, lined up across the doorway, on open floor with open floor right behind (you come out there).

Health     one for everyone (the hearts, player 1's Max HP). At 0 everyone goes back to the first room.
[TWEAK]    Experimental > Player > friendlyFire: Player = players hit players, Enemy = enemies hit enemies, Everything = both
[TWEAK]    Experimental > Player > teamDamage: a player hits another player for this (1). -1: the weapon's damage
[TWEAK]    Experimental > Player > walkInKnockback: walk while knocked back (steers the push). Off: wait until it slows down

Icons      every player's hand can have its own weapon icons (e.g. at its feet), none by default. The HUD's are player 1's.
[SETUP]    Player > L Weapon / R Weapon > Icon (the weapon), Icon Fill (reload), Icon Charge: UI Images, e.g. on a world-space
             Canvas under the player. Fill and Charge: Image Type Filled. Empty: not shown.

Enemies    chase a player: the nearest when they pick, and they pick again now and then
           (Experimental > Enemy AI > switchTime: about every 3 s; 0 = always the nearest). They hurt whoever they touch.
Spawns     chat enemies come by each player in turn, potions too (their own turns). Kept off every player, not only player 1.
[TWEAK]    Summondb > a skill > Needs Enemies (Spawn Skill, Potion's, each chat skill): on = not while there are no enemies (chests don't count)
             (a peaceful room, a cleared one): no votes, no chat spawns. Potions too while they share the summon line (potionSamePool).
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

Map        Experimental > Map > procGen: a new map each run from the scene's rooms, joined door to door at random
           (a door's way out is where its partner is in the scene). procGenSeed 0 = new each run, the seed is in the Console.
[SETUP]    each RoomTrigger: a child "Wall" (off), shown when its door leads nowhere.
[TWEAK]    procGenRooms: then copies of the scene's rooms (not the start, not ones paired by hand) until this many. 0 = no copies.
           The boss rooms come last, at the room most doors from the start.
           Treasure rooms (Room Type) are dead ends: joined last, at a door left over, with nothing behind them.
           A boss or treasure room that fits no door: a warning in the Console.
[TWEAK]    DungeonMap > Room Places: a row per Room Type: At (any / deadEnd / last / after: behind a room of After),
           Copy (copies fill up to procGenRooms). No row: anywhere, never copied.
           DungeonRoom > Gen > Chance: each room and copy of it is in the map (1 = always). Left out: stays hidden.
[SETUP]    a new Room Type needs its music in SoundPlayer > Room Type List / Room Music List, or its room is silent.
Test a     tick DungeonRoom > Test: the start leads to the junction, the junction to every ticked room, then the rest of the map as usual.
room       Works with procGen off too (the map is made by procGen for that run). More rooms than doors that fit: more junctions, one behind the other.
[SETUP]    GameManager > Junction Room: a room of the scene or a prefab, best with a door on each side. Empty: they join the start itself.
           All the start's doors paired by hand: those pairs are let go for the run. No way to join one: a warning in the Console.
[TWEAK]    Experimental > Map > testRooms (off: the ticks do nothing)
Tiers      Experimental > procGenTiers (with procGen): the map is built tier by tier, not by procGenRooms.
           Lowest tier first; a room joins a room of its own tier or of the tier placed just before.
           Each room's Amount at least first, then random picks (Chance rolls) until the tier's quota. A room is used once, then copied, up to its Amount at most.
[TWEAK]    DungeonRoom > Gen: Tier, Amount (at least, at most), Chance. DungeonMap > Tier Quotas: tier, quota (no row: every room, Amount each).
Search     procGen tries each room that fits at each free door and undoes what can't be finished (AI/DungeonGen.cs Find), until
           every Amount at least is met with the fewest doors to nowhere (a warning lists them). Only if no map has them all: a warning
           per room short. Rooms don't overlap; extra rooms and copies only where they leave no door open (quotas, procGenRooms: at most).
[TWEAK]    Experimental > Map > procGenLess, procGenNoOverlap, procGenLoops, procGenMoreExits, procGenNeedLeast, procGenEndsAll: its rules.
           procGenSteps: a cap on the search (0 = none; hit: a warning, the best map so far).
Random     DungeonRoom > Gen: Enemies (prefabs), Spawn Points (objects in the room), Count (min, max).
enemies    At the start each room gets that many, each on a different spot. Same procGenSeed, same enemies.
Floor      PrefabDatabase > Floor Tiles: tiles that are walls, holes or spikes wherever they're painted, e.g. on Ground
tiles      (AI/FloorTiles.cs, AI/Spike.cs). Not on a tilemap that has its own TilemapCollider2D.
           Walls are added to the room's InvisibleWall tilemap (Wall Map).
Weapon     a room where chat votes the right hand weapon of every player (AI/WeaponRoom.cs, AI/ChatVote.cs). They walk in and can't move,
vote       a ghost appears (Ghost Text), flies into each player and asks which weapon (Choose Text). Chat types a name (or "vote name"),
           time's up: they throw the old weapon where they look, walk to the winner and take it. The others vanish. Once per room.
[SETUP]    DungeonRoom > Room Type: weaponVote. It gets a WeaponRoom with every weapon (no keys) and 3 WeaponSpots in its middle: take out
           weapons, move / add spots to where they should stand. Another type: hidden and off, back as they were with weaponVote. A spot with a Weapon keeps it, an empty one gets one of the room's. Music: see a new Room Type above.
           It can't be swapped or thrown until the next vote, or for Lock Time seconds; a death keeps it. (Experimental > Weapons > lockVoted)
           The doors close behind them. Then the room's closed doors open (WeaponRoom > Open All Doors; off: only those), and On Picked: anything else.
[TWEAK]    WeaponRoom: dialogues (the question stays until the vote is over), vote time, ghost (Ghost Spot: its side, Ghost Fade; its speed is its Enemy data's), Vote Walk (once the ghost is in, until the vote is over: Stay, Closer to the weapons, Around them; Vote Offset, Around Time; Ghost Pull, Pull Vary, Pull Speed, Pull Grow (stronger after the vote), Smooth: the player struggles against it, faces where it wants to go, until the weapon is in the hand), walk, lock time. Weapon > Title (what chat types), Description (the dialogue).
           The ghost and the struggle are in AI/GhostRoom.cs, for other rooms too: a child class like WeaponRoom.
           Experimental > Chat > autoVote (made-up chatters, weapons and / or skills), voteBox (the plain vote counts).
Locked     a locked Door at a RoomTrigger locks the Door behind it in the next room too (same key); opening one opens both.
doors      Hand-made map and procGen. [TWEAK] DungeonMap > Door Range: how near a RoomTrigger its Door is (0 = off).

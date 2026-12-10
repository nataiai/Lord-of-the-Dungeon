# Dungeon rooms

The owner's ask (Dec 2026), in their words:

> making dungeon procedure generate with future room include boss, treasure, weapon room that get voted
> from chatter, trap room that chatter take part control, player vs chatter that can spawn special and
> faster, and make it be able too further improve with other idea you can come up

> And village room, for future trading mechanic. Then pvp took where 2 player fight with different ui to
> indicate 2 players health and skill while chatter remain the same.

So: the map makes itself (Experimental > procGen) from rooms of many kinds, and a new kind is cheap to add.

## How to work on it
`.claude/CLAUDE.md`, all of it. `/next` does one piece. And:
- What's done is what git says (the branches on origin, AI/CHANGELOG.md), not this file.
- Build first what needs no answer from the owner. "Open" = not answered yet: take the default written with
  it, behind an Inspector field or an `Experimental` bool, and ask afterwards with answers to tap (the owner
  types little). An answer goes where its Open line was, as "Owner: ...".
- Nothing compiles here: the repo is only the Scripts folder, Unity is on the owner's PC. Open the declaration
  of every member you use. `core-review` reads the branch before its last push. The report says the code never ran.
- The scene is the owner's. Code only: a room's set-up is one component with Tooltips, written down in
  AI/CHANGELOG.md ([SETUP], [TWEAK]).
- An old branch gives the idea, not the code: write it again by today's CLAUDE.md. Owner: "the code need to be
  revised to follow new principal anyway".

## What a kind of room is made of
- `RoomType` (Map/DungeonRoom.cs): its name. New ones at the END (saved as numbers). It picks the music: a new
  one needs its entry in SoundPlayer > Room Type List / Room Music List, or its room is silent ([SETUP]).
- `DungeonGen.kinds` (AI/DungeonGen.cs): where the map puts it (any / deadEnd / last) and if copies of it fill
  the map. No row: anywhere, never copied.
- `RoomEvent` (AI/RoomEvent.cs): what it does while the player is in it. A component on the room: Enter when
  the player comes in, Leave when it leaves. AI/VersusRoom.cs is the example.
- Doors: a room with an All Enemies Defeated event shuts them behind the player until its enemies are gone
  (`DungeonRoom.Trap`, called from DungeonMap).
- Chat: the words are `Chat.commands` / `ChatType` (Connector/Chat.cs), read in `Chat.addToDB`. No room listens
  to chat yet: the first that does adds the way in, one line in `addToDB` like `ChatSkill.Read`.
  The word "vote" is there (`ChatType.vote`) and nothing reads it. `ChatSkill` (AI/) has a vote of its own:
  enough chatters type one word. It doesn't choose between options.

## Pieces, in order
1. `core/procgen-rooms`: the map by kind, treasure, RoomEvent, versus. Pushed, not merged. Left: Piece 1, below.
2. `room-weapon`
3. `room-trap`
4. `core/room-village`: the village, with the PvP in it
5. An idea from the list at the end, when the owner picks one. Owner: "Chat votes next door": `room-door-vote` (AI/DoorVote.cs).

A piece's branch starts from `main` if the piece before it is merged there, else from that piece's branch (the
guard then counts only the new branch's own lines). `core/` in front only when it must edit the owner's lines:
the PvP will (teams, UI.cs), and in November the weapon room did.

## Piece 1: what's left on core/procgen-rooms
A fresh review read the branch. Fixed since: the boss gets its door before the treasure rooms. Left, one commit:
1. VersusRoom makes chat faster by changing Spawn Skill's cooldown. That misses testWithoutChat (its own timer)
   and shows a halved cooldown in the Inspector. Speed has one place: `GameManager.spawnSpeed` (Skill.cs and
   testWithoutChat's timer both read it). Give it a factor the room sets on Enter and puts back on Leave; the
   cooldown juggling goes.
2. VersusRoom lends a special with `db.Unlock(...)` and takes it back with `unlocked.Remove(...)`. If its data
   was unlocked already, Leave removes what was there before. Add and remove the same way.
3. `RoomEvent.Reset` sets the room's Room Type on another component: on a prefab instance that isn't saved.
   Drop `kind`, `Reset` and `[RequireComponent]`; the CHANGELOG says to set Room Type by hand.
4. RoomEvent's `OnEnable` / `OnDisable` are private: a child that writes its own replaces them without a
   warning, and Enter / Leave never run. Make that loud (`protected virtual`).
5. `Join(g, free, rnd, false, true)` reads better as `Join(g, free, rnd, end:true)`.
6. A boss or treasure room that fits no door is left out without a word (Join's result is dropped). Say it in
   the Console.
7. Comments: the headers of RoomEvent.cs, VersusRoom.cs and DungeonGen.cs repeat the CHANGELOG. Few, short.
8. CHANGELOG: a special's word is its Enemy data > Enemy Name. What a killed special and its loot do (Versus, below).

Then, same branch:
9. The RoomTypes the rooms below need, now, at the END: `weapons, village`. A later piece then has no enum
   line to edit, and the owner can build those rooms already. [SETUP]: their music.
10. Versus: the way out (below).

Believed, not tested by anyone: Unity calls a private message of an abstract base on the child; `yield return null`
comes back next frame; turning the room off stops its coroutine.

## The rooms

### Boss (done)
Last, at the door most doors from the start, a rest room just before it.

### Treasure (piece 1)
A dead end: joined after the boss at a door left over, nothing behind it. What's in it is the scene's.
- Owner: "That's what kind of thing i want to tweak after. Eg, a junction after a room with many enemy which one
  can lead to trap. But I will tweak after you finish coding so make it support customize". Read as: where each kind
  goes is set in the Inspector, not in `DungeonGen.kinds`. Owner: "Inspector list" on DungeonMap: Room Type, place,
  copied or not. Owner: also "behind a room of kind X", and "make every hunting a probability" (read: a chance per
  row). Built: DungeonMap.roomPlaces. Owner, rage bar UI: "Not your job. I'll put it in game object" (VersusRoom.rage).

### Versus: player vs chat (piece 1)
While the player is in it chat's summons come faster (Summon Speed) and chat can summon the room's Specials.
- Owner, the way out: "When time up and chat rave bar reach zero, i expect chat to throw their rage in streamer.
  And spawn cooldown are differ too, from rage probably". Built so far: Seconds (0 = no timer), time up: doors open.
  Owner, rage: "Start after it measure player summon rate compare to normal. If it reach normal×.8 rate, that mean
  rate=0"; "Rage spent = doors open". Built: rage on VersusRoom. Open: the rage bar's UI.
- Owner: a special the player killed stays this room's.
- Owner: a special's loot is its prefab's: "it'll be separate prefab from normal enemy anyway".

### Weapon room: chat votes the weapon (piece 2)
The room offers weapons, chat votes, the player gets the winner.
The November branch `weapons-room` built it once: AI/WeaponRoom.cs, AI/ChatVote.cs and 9 of the owner's files
(+59 -12). Read it, don't merge it: `main` went another way since (ChatSkill's votes, UI.voteText).
Its rules: coming in stuns the player a moment. Chat votes 30 s ("vote 2", "vote spear"). The streamer's vote is
the last one (the spot they stand at). The player walks to the winner. It stays in the right hand (no swap, no
throw) until the next weapon room, also through death; the old one drops. The others vanish
(Experimental > destroyUnpicked) or stay as loot.
Its `RoomType.weapons` was number 4. That number is `treasure` now: a room the owner set to weapons back then
shows as treasure ([SETUP]).
- Owner: "November rules". Those rules again, on today's `main`. Built on `room-weapon` (plurality only, no runoff).

### Trap room: chat takes part (piece 3)
`RoomType.traps` is there (music only). The one trap in code is Map/Hole.cs: a spike has no script yet.
Owner: "Fire a trap", and "Control player, room will have trap like spike or hole. And it can be cleared so
chat don't need to do it a second time".
- Fire: a chatter types a trap's number and that trap fires, a cooldown per trap. The traps (spikes, holes) are
  the scene's: the component fires what the owner hangs on it.
- Control: chat takes part of the player's control. Open: which part. Default: a chatter types a direction and
  the player takes a step that way (the forced walk of the weapon room); the player's own keys still count.
- Cleared: once the room is cleared chat's part is over, on a later visit too. Open: what clears it. Default:
  the player leaves by another door than the one it came in by.
- Built on `room-trap` with the defaults: "trap 2", "go up". A step is forced for Step Time (keys don't count then).

### Village, with the PvP in it (piece 4)
For trading, later. Now only its RoomType (piece 1), so the map can place it and the owner can build it.
Trading: not now.
Owner, on the PvP: "it'll probably be inside village". So the PvP is no kind of room: it's a RoomEvent the
owner puts on a room, the village probably.
While both players are in it they fight each other. Its own UI shows both players' health and skills. Chat
stays as it is, summons too.
- The players are one team today (`Player.team`, `Character.IsEnemyOf`). Here each is the other's enemy, and
  chat's summons are still the enemy of both.
- The UI is the owner's and shows one player (UI.cs: `GameManager.player`'s hearts, skills, weapons). The
  two-player view goes there: keep it there.
- Owner, on a player at 0 HP: "Tragic death". Read as: a real death, the usual one (`diedFunc`: today everyone
  goes back to the first room). No rounds, no heal, no prize. Open: is that what it means?
- Open: only one player. Default: nothing changes, the room is just the village.
- Built on `core/room-village` with the defaults: AI/PvpRoom.cs, UI > Health UI 2. Trading: not built.
- Open, when trading comes: where on the map, how often.

### Ideas ("other idea you can come up")
Offer them, build none unasked:
- chat votes the next door (the word "vote" is waiting)
- a locked treasure room, its key in another room (the game has keys and locks: AI/Lock.cs, KeyBronze)
- an elite room: stronger enemies, better loot
- for the village: a shop, a shrine (HP for a buff)

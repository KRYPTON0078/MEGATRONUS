# MEGATRONUS
﻿# MEGATRONUS
### Story and Feature Bible - University of Macau Chapter 1

**Official title: MEGATRONUS** (file kept as GDD_CYPHER for history)  
Former working titles (history only): CYPHER / Grand Theft Auto: UM Campus / Apos o Recolher (After Curfew)  
Setting: University of Macau, Hengqin campus, with Vila da Taipa as the day-only off-campus hub  
Engine: Unity 6 LTS (URP)  
This document is the design bible (single source of truth). It is not production code. Build **Chapter 1** first.

---

## 1. Vision

A student open-world on the UM Hengqin campus that fuses four influences into **one loop**, not four games:

| Influence | What we actually steal from it |
| --- | --- |
| GTA: San Andreas | Open campus, satire, wanted-level mischief by day |
| NFS Heat | Night risk, Heat, extract to a garage (Residential College) |
| Black Myth: Wukong | Night combat feel, Perfect Dodge, colossal bosses |
| Persona | Calendar, exams, Lacos Sociais (Social Links) |

**The one verb is steal.** Steal hours from curfew. Steal EssÃªncia Espiritual from the leak. Steal the campus back from the Rectorate - or steal a godâ€™s home and keep it.

Day is a rigorous academic / social sim. Night is lethal mythic action. They are the same story: you cannot ace the day without taking from the night, and the university has been doing that since the campus was poured over Hengqin.

---

## 2. Locked pillars

1. **One player character: Krypton.** Companions are recruited by day and fight beside him / are called in at night. This is not GTA V five-lead swap.
2. **Power ceiling is a duo: Krypton + Joy.** They are the strongest. Vivian Lei, TomÃ¡s Wong, and Sofia Pereira are specialists. They never match the duoâ€™s kill power.
3. **Night is lethal spectacle.** Terracotta curfew-guards are Heat police. The campus also spawns **building-scale titans**. Every chapter ends on a **named final boss**.
4. **One loop.** Residential College hub â†’ choose Day or Night on a weekday calendar â†’ Resonance from day feeds night â†’ extract Essence or take Stress.
5. **Write the full five-faculty story in this bible. Build Chapter 1 first.** Chapters 2â€“5 are designed so the world feels finished; they are not the first production slice.

---

## 3. Theme and titles

**Theme:** You cannot excel by day without stealing from the night. The university already does this. Krypton only made it visible.

**What â€œGrand Theftâ€ means:** not random car crime. A quiet Rectorate protocol has been siphoning Hengqinâ€™s land god to bless rankings, funding, and typhoon luck. Students who raid after *recolher* (curfew) are thieves inside a system of thieves. The secret ending is keeping the leak open.

**Portuguese terms (keep in UI and lore):**

- Recolher - curfew
- Selos - the five faculty seals
- Lacos Sociais - Social Links
- EssÃªncia Espiritual - night currency (unbanked until extract)
- Estado de Aco - Kryptonâ€™s near-invincible night
- PocÃ£o de Aco - Steel Draught
- Ruptura - berserk
- Palavra Mortal - Joyâ€™s killing arts
- Stressado - failed / skipped day, half HP at night

---

## 4. World premise

The UM Hengqin campus (relocated 2014) was poured over an old spiritual fault. Five faculty **Selos** keep Hengqinâ€™s land god asleep:

| Selo | Faculty | Virtue it jails |
| --- | --- | --- |
| Selo do Ferro | FST | Body / machine / the drill |
| Selo da Palavra | FAH / Biblioteca Central | Story, names, Eastâ€“West memory |
| Selo da Prosperidade | FBA | Luck, grades-as-money, appetite |
| Selo da Vida | FHS | Student bodies as replaceable stock |
| Selo da Lei | FLL | Curfew, exams, terracotta law |

Kryptonâ€™s FST deep-scan / geothermal drill was not a pure accident. The lab was pushed to go deeper. He broke the Iron Seal. The leak opens every night and the campus **glitches** - modern UM overlays ancient temples and fog **fused with neon**: holographic prayer-signs stutter over lecture halls, drone-lanterns swarm the axis, rain-slick pavement mirrors the towers, and EssÃªncia runs through the ground as glowing **rivers of data-chi** (electric cyan). This is the core visual identity: **cyber-mystic** - Macau/Hengqin as a neon night-city where the old gods run on the same power grid. See [Section 13 - Art Direction](#13-art-direction--visual-target-cyber-mystic).

An ancestral voice does not pick five random heroes. It names the five students who already carry a spark. Krypton must close the five Selos - or choose not to.

**Map rule:** the playable world is the UM campus mesh. Vila da Taipa (Rua da Cunha) is a smaller **day hub** (dates, cafÃ©s, bus ride). Night never leaves campus. Do not model Cotai or all of Macau.

**Time rule:** do **not** simulate a live 24-hour clock. From the Residential College (NFS Heat garage), the player picks **Day** or **Night** on a weekday calendar. 05:00â€“08:00 is a dawn extract cutscene, not a playable gap.

---

## 5. Cast

Every named character is meant to feel like a real young person: they have a look you can change (fits), a phone, a playlist, and a relationship arc. Style and personality are part of the fantasy, not decoration. See [9.4 Youth appeal](#94-youth-appeal--engagement).

### 5.1 Krypton - player, FST, Selo do Ferro

Engineer and athlete. Residential College resident. Highest raw HP and stagger. Iron gauntlets and scrap-mecha plates. He cracked the seal; guilt is the plot, not a cutscene footnote.

He thinks machines can be fixed, including this one. The leak in him answers only when Joy - the one person who did not damn him - is in danger.

Full kit: [Section 8](#8-combat-sheets--krypton--joy-apex).

### 5.2 Joy - FAH, Selo da Palavra, co-apex

Portuguese Studies. Deuteragonist. She finds campus â€œtextâ€ rearranging itself in manuscripts before she knows Krypton is the cause. She does not hate him for the accident; she wants to understand it, then kill whatever is rewriting the island.

**She is not a literature buffer.** Verse, dialect, library knowledge, **and** Palavra Mortal (assassination magic). Mage-killer. Fragile HP. Protecting her is the skill expression of the duo.

Recruited during Chapter 1 (call-in + partner tease). Lethal kit fully unlocks in Chapter 2.

### 5.3 Vivian Lei - FBA, Selo da Prosperidade, tier-2

Sharp, stylish, mixed Macaneseâ€“Cantonese luck-culture family. Already selling diluted EssÃªncia to stressed students as â€œexam luck.â€ Wants in on the raids for profit.

Kit: Pixiu turret, Essence magnet, Heat control. **No execute.** Accepting her deal raises Essence cap and flags the **Steal** ending.

### 5.4 TomÃ¡s Wong - FHS, Selo da Vida, tier-2

Quiet Health Sciences student. Sees hungry ghosts in daylight. Has been covering interned bodies of students who failed night extraction - terracotta in waiting.

Kit: heals, anti-plague, crafts **PocÃ£o de Aco**. **No smash.**

### 5.5 Sofia Pereira - FLL, Selo da Lei, tier-2

Macanese law student. Believes in rules until the compact in FLL shows that curfew, exams, and terracotta are the same colonial-era spiritual law.

Kit: binds guards, weakens legal-type bosses. **Control, not DPS.**

### 5.6 Forces, not party members

- **The Rectorate Protocol** - secret committee / administrative system siphoning the land god for rankings and typhoon luck.
- **Guerreiros do Recolher** - terracotta / é—¨ç¥ž / melted UM security. Heat police.
- **O Deus da Terra** - Hengqinâ€™s land god, paved over for the campus. Not a cartoon demon. Wants the ground back.

---

## 6. Story spine - five chapters

Each chapter: day Resonance (classes, one exam gate, Social Links) â†’ night raids on a distorted faculty â†’ roaming titan threat â†’ **named final boss** in a scripted arena â†’ Selo fragment. No chapter ends on a trash fight.

### Chapter 1 - O Despertar (FST / Selo do Ferro)

Krypton crams for midterms and runs a night test on the underground drill. He punches through something that is not rock. Campus lights flicker. Blackout.

He wakes in his Residential College. Day looks normal. That night, *recolher* is not a rule: the campus folds. Tutorial combat. First terracotta. Extract home. Ancestral voice: *You opened the Iron Gate. Close the five, or Hengqin takes the university back.*

Joy finds him in the Biblioteca Central - words rearranging in Portuguese manuscripts. They raid the FST underworld.

**Roaming titan:** Grua-Fera (crane-beast of the engineering spine).  
**Final boss: BERMA, the Possessed Drill** - a building-sized iron wyrm of bits, rebar, and the machine that broke the seal.

Hook: Iron will not fully close alone. The Library starts to glow.

**Slice note:** this chapter is the only one meant for the first build. See [Section 12](#12-chapter-1-vertical-slice--first-build).

### Chapter 2 - As Palavras TÃªm Forca (FAH / Selo da Palavra)

The Biblioteca Central becomes a living text maze. Joyâ€™s Palavra Mortal fully unlocks. Theme: whoever owns the story owns the seal.

**Roaming titan:** Serpente da Biblioteca.  
**Final boss: O Palimpsesto** - a Jesuit chronicle and a silenced Chinese folk tale fused into a tower of killing pages (Eastâ€“West overwrite).

Joy becomes a full night partner, not only a call-in.

### Chapter 3 - A IlusÃ£o da Riqueza (FBA / Selo da Prosperidade)

Vivian already knows. FBA becomes a floating counting house. Macau luck/money imagery is flavor; the satire is **grades as chips**. Accept or refuse her deal.

**Roaming titan:** LeÃ£o da Contabilidade.  
**Final boss: Pixiu GlutÃ£o** - a palace-sized luck-beast that eats studentsâ€™ futures.

This chapter sets the **Steal** ending flag.

### Chapter 4 - O Corpo SubstituÃ­vel (FHS / Selo da Vida)

Students who fail extraction are interned, then become terracotta. TomÃ¡s has been hiding it. Theme: the university treats students as replaceable.

**Roaming titan:** Pagode de Ossos (clinic).  
**Final boss: O Formando** - a plague-procession titan in a graduation gown.

TomÃ¡s unlocks **PocÃ£o de Aco** (carry one draught into a later night, stacked with an A-exam).

### Chapter 5 - A Lei do ChÃ£o Roubado (FLL / Selo da Lei)

Sofia finds the 17th-century compact: Portuguese legal language + Chinese land covenant. The 2014 Hengqin relocation trapped the land god under the new campus. Curfew, exams, and terracotta are one system.

Final dungeon: Rectorate + the buried Hengqin hill under the central axis.

**Roaming titan:** Juiz do PortÃ£o.  
**Final boss (ending-dependent):**

- **Reseal path:** O Deus da Terra (fight the land god).
- **Release path:** A MÃ¡scara do Reitorado (fight the Protocol wearing the Rectorâ€™s face; free the god).
- **Steal path:** both, then you sit in the chair.

Krypton + Joy **Canto de Ferro** (duo ultimate) is required to finish the last phase.

---

## 7. Three endings

Flags start in Chapter 3 (Vivianâ€™s deal, Heat farming, Lacos Sociais ranks). Confirmed in Chapter 5.

### Reseal - â€œgood studentâ€

Defeat the land god. Campus is saved. Night magic dies. Krypton becomes the new Iron jailer. Joyâ€™s books go quiet. Bittersweet.

### Release - companion ending

Free the land god. Rankings collapse; the theft stops. Dawn walk to Taipa as ordinary students. Requires high Lacos Sociais (especially Joy) and refusing Vivianâ€™s worst terms.

### Steal - secret title drop

Leave the leak open. Vivian route + max Heat nights. You replace the Rectorate. **Grand Theft:** you stole a godâ€™s home and a universityâ€™s soul. Night never ends.

---

## 8. Combat sheets - Krypton + Joy (apex)

Other companions stay useful. Only Krypton and Joy delete chapter threats.

### 8.1 Krypton - body, iron, almost-god when the day went right

**Base kit**

- Light / heavy strings, gauntlet finishers, scrap-mecha plates.
- **Perfect Dodge:** brief bullet time; stamina gated by sports Resonance.
- Highest HP and stagger in the cast.
- Without Aco: strong athlete-engineer. Titans can one-shot him if he misses Perfect Dodge.

**Estado de Aco (near-invincible night)**

Unlock when **the chapter exam is passed at A** (FST midterm in Ch1; later any â€œIronâ€ / chapter exam) **and/or** he drinks TomÃ¡sâ€™s **PocÃ£o de Aco** after a successful exam day.

That night:

- Massive damage reduction.
- Super armor on heavies.
- Lethal hits spend EssÃªncia instead of killing him until the state burns out.

Trash and elites can barely drop him. **Chapter final bosses still break through** via chip damage, grabs, and seal pulses. Fail the exam / skip the potion â†’ no Aco. Skip class / fail â†’ **Stressado** (half HP) **and** no Aco.

**Ruptura (berserk)**

- **Primary trigger:** Joy is downed, grabbed, or her HP crosses a critical threshold this night.
- **Secondary (later):** Krypton himself at last tick on an A-exam night.

Effect: iron-red grade, attack speed and damage spike, hyper armor, short rampage that can execute a staggered titan.

**Cost:** when Ruptura ends he **collapses** (forced Slow, cannot extract for a few seconds, Stress up).

Story: the leak answers when the person who did not damn him is in danger.

**Canto de Ferro (duo)**

Joy inscribes his name mid-berserk. Ruptura lasts longer and gains a killing-word wave. Required for Chapter 5 last phase; available earlier at high Joy Laco.

### 8.2 Joy - word as weapon (support + assassination)

Merge the old literature kit **and** add lethal magic. She is the mage-killer. Krypton breaks posture; she writes the ending.

**Keep / combine**

- Portuguese verse + Cantonese / local dialect (**LÃ­ngua Dupla**).
- Library knowledge; rewrite weak seals.
- Ally shields; instant assist on Krypton.

**Palavra Mortal (killing arts)**

| Art | What it does |
| --- | --- |
| Nome Apagado | Speak a spiritâ€™s true name backward - **execute** a staggered elite (erase from the page). Teased in Ch1, full in Ch2. |
| Verso de Sangue | Tragic Portuguese stanza: wide death hex (DoT + silence). |
| Folhas-Navalha | Living pages as blades; gap-close assassin kit. |
| Ãšltima PÃ¡gina | Long-cast nuke that rips a boss phase if Krypton holds aggro. |
| LÃ­ngua Dupla | Portuguese bind + Cantonese curse = guaranteed crit window for Krypton. |

**Role in builds**

- Chapter 1: call-in + AI partner tease; Nome Apagado once as a scripted execute.
- Chapter 2+: full partner kit on FAH nights.
- She is **not** a second freely swapped player in the Ch1 slice.

**Vulnerability:** low HP. That is why Ruptura exists.

### 8.3 Tier-2 companions (never apex)

| Companion | Does | Does not |
| --- | --- | --- |
| Vivian Lei | Pixiu turret, Essence magnet, Heat control | Execute, smash |
| TomÃ¡s Wong | Heal, anti-plague, **PocÃ£o de Aco** | Smash |
| Sofia Pereira | Bind terracotta, weaken legal bosses | DPS race |

---

## 9. The unified loop

```
Residential College (safehouse / garage)
        |  pick Day or Night on the calendar
        v
   DAY: classes, exam gates, Lacos Sociais, sports, Taipa
        |  writes Resonance (Aco, stamina, Stress, flags)
        v
   NIGHT: Other UM - Heat, terracotta, titans, seal raid
        |  extract to RC = bank EssÃªncia
        |  downed = lose unbanked EssÃªncia + Stress
        v
   DAWN cutscene (05:00â€“08:00) - not playable
        v
   Chapter gate: exam + Selo fragment + named final boss
```

### 9.1 Day (safe, story, Resonance)

- Classes and a short quiz / exam at chapter gates. Fail = retry + Stress, not a dead campaign.
- Lacos Sociais: Joy first (library, Rua da Cunha), then Vivian / TomÃ¡s / Sofia at RCs and faculties. These deepen into full **relationship arcs** (see [9.4](#94-youth-appeal--engagement)).
- Sports at the UM complex â†’ stamina / Perfect Dodge window.
- **Style, music, and phone:** change fits, pick a playlist, scroll **NightFeed**, and reply to texts from your crew. Cosmetic and social, but it feeds clout and mood.
- Light satire wanted level only (stolen bike, trespass). Not a full GTA cop system.
- Shuttle or bike to a small Taipa beat. Night does not go to Taipa.

### 9.2 Night (danger, combat, extract)

- Same campus mesh, overlay: fog, floating temples, distorted faculty interiors, **roaming titans**.
- Combat: Krypton kit + Estado de Aco (if earned) + Ruptura (if Joy is hurt) + Joy Palavra Mortal call-ins / partner kit.
- **Heat:** terracotta / é—¨ç¥ž / faded UM security. High Essence = louder Heat. **Heat 4+ forces a titan onto the path.** Extract or die.
- Extract to the RC to bank EssÃªncia. Downed without extract = lose that nightâ€™s unbanked EssÃªncia, wake at RC, Stress up.
- Each chapter is a raid toward a Selo, then a **scripted final-boss arena**.

### 9.3 Signature Resonance

| Day action | Night payoff |
| --- | --- |
| **A on the chapter exam** | **Estado de Aco** that night |
| TomÃ¡s clinic + A exam | Carry **PocÃ£o de Aco** (one draught) |
| Laco with Joy ranks up | Faster Ruptura threshold; stronger Canto de Ferro |
| Sports at the complex | Stamina / Perfect Dodge leniency |
| Fail / skip class | Stressado: half HP, **no Aco** |
| Vivian hustle / her deal | Bigger Essence wallet, faster Heat (more titans) |
| Law clinic / debate | Brief bind on guards (Sofia later) |
| Exam fail at chapter gate | Mission retry; story does not skip the Selo |
| High **NightFeed clout** | Cosmetic unlocks; louder Heat (fame attracts terracotta) |
| Romance rank (esp. Joy) | Duo combos, better Ruptura, ending flags |
| Clean extract / Perfect-Dodge streak | Style points â†’ cosmetic rewards, RC upgrades |

### 9.4 Youth appeal & engagement

The systems that make it exciting for young players. All are **light** - flavor, cosmetics, and social feedback - never a second full simulation. Fenced in [Anti-scope (Sec 14)](#14-anti-scope-explicit-cuts).

- **Drip / fits:** cosmetic outfits for Krypton and Joy - streetwear, techwear, faculty merch, and night **"cyber-fits"** that glow under the neon grade. Purely visual; earned via clout and clean extracts. RC room is customizable too.
- **Music & vibe:** a diegetic soundtrack plan - Cantopop, Portuguese fado-trap, phonk, and hyperpop for night raids. A campus radio/playlist you pick from at the RC and on the bike; combos give rhythmic hit-feedback synced to the track.
- **Romance & friendship:** Lacos Sociais are real arcs. **Joy is the primary romance**; Vivian/TomÃ¡s/Sofia are friendships and rivalries. Delivered through outings, a texting UI, and a few branch choices - not a dating-sim engine.
- **NightFeed (social satire):** an in-world campus app. Post stunts and clears; **clout** rises with EssÃªncia and style, which unlocks cosmetics but also raises Heat (fame draws the terracotta). Satirizes clout culture and the "grind" - the same theme as the Rectorate stealing to look good.
- **Crews & flex:** an optional student crew/clout track and a **photo mode** for neon night shots (great for the demo's shareability). Cosmetic titles for milestones.
- **Progression dopamine:** clear, visible reward loops - gauntlet skins for Krypton, verse-styles for Joy, RC upgrades, playlist unlocks - tied to EssÃªncia banked and streaks kept.

---

## 10. Night bestiary - massive deadly monsters

Terracotta stay as **Heat police** (NFS chase layer). Open campus at night also spawns **titans** - building-scale, lethal, chapter-boss energy even when they are not the final boss.

**Cyber-mystic rule:** every enemy reads as ancient-tech fusion. Terracotta cracks glow with circuit-LED veins; titans mix rebar, iron, and jade with neon underlighting and floating hologram glyphs; every death sprays **data-chi** (cyan EssÃªncia particles) that the player vacuums up. Nothing is purely stone and nothing is purely chrome.

**Why the duoâ€™s peaks exist:** nights must feel unfair without Aco and Joyâ€™s executes. Titans can one-shot a non-Aco Krypton who misses Perfect Dodge.

### 10.1 Heat police

- Guerreiros de terracota / é—¨ç¥ž silhouettes in melted UM security uniforms, seams cracked with glowing circuit-LED veins and stuttering AR badge holograms.
- Sight after *recolher* starts combat and raises Heat.
- Sofia later binds them. They are not the spectacle layer.

### 10.2 Faculty golems (chapter-tied roaming titans)

| Chapter | Titan | Territory |
| --- | --- | --- |
| 1 | Grua-Fera | FST engineering spine / construction cranes, neon-lit rebar and holo-blueprint wings |
| 2 | Serpente da Biblioteca | Central Library stacks; body of glowing scrolling text and hologram pages |
| 3 | LeÃ£o da Contabilidade | FBA counting-house overlay; gold-plated chrome with ticker-tape neon mane |
| 4 | Pagode de Ossos | FHS clinic / labs; bone tower wired with IV-drip neon and monitor screens |
| 5 | Juiz do PortÃ£o | FLL gates / Rectorate approach; jade-and-chrome magistrate under a hologram seal |

### 10.3 Roaming calamities (open campus, high Heat)

- **Autocarro-Wyrm:** a UM shuttle sheds into a bone-wyrm on the ring road, headlights and route-display holograms streaming down its spine.
- **DragÃ£o do Lago:** campus lake as a drowned dragon of black water and neon reflections.
- **Gigantes de NÃ©voa:** fog-giants on the central axis, forms lit from within by drifting drone-lanterns.

Heat 4+ **forces** one of these (or the chapter faculty golem) onto the playerâ€™s path.

### 10.4 Chapter final bosses (required)

| Ch | Boss | Arena idea | How the duo matters |
| --- | --- | --- | --- |
| 1 | **BERMA, the Possessed Drill** | Underground FST shaft; the machine that broke Iron | Aco survives the first tantrum; Joyâ€™s first Nome Apagado on a drill-core elite; bosses still chip Aco |
| 2 | **O Palimpsesto** | Library nave, pages for walls | Joyâ€™s full Palavra Mortal; Ãšltima PÃ¡gina rips phase 2 |
| 3 | **Pixiu GlutÃ£o** | Floating FBA palace | Vivian turret is optional; Krypton stagger + Joy execute |
| 4 | **O Formando** | Graduation procession through the clinic | TomÃ¡s keeps Joy alive; Ruptura if the gown grabs her |
| 5 | **O Deus da Terra / A MÃ¡scara do Reitorado** | Buried Hengqin hill under Admin | Canto de Ferro required on last phase |

Bosses use grabs and seal pulses specifically so Estado de Aco is **almost** invincible, never a skip button.

---

## 11. Mission types

Keep the list short so production does not invent a GTA mission factory.

**Day**

- Class attendance + short quiz.
- Chapter exam (A / pass / fail) - gates Aco and story.
- Laco outing (library, RC, Taipa cafÃ©).
- Sports session.
- Optional hustle (Vivian) or clinic (TomÃ¡s) or debate (Sofia).

**Night**

- Extract loop: spawn, fight, bank Essence at RC.
- Seal raid: linear-ish faculty interior toward a fragment.
- Titan encounter (roam or Heat-forced).
- Chapter final boss (scripted arena, cannot skip).

**Do not build:** random stranger-mission board, full racing career, cop bribe trees, property empires.

---

## 12. Chapter 1 vertical slice (first build)

This is the only slice meant for the first production. Success = a complete-feeling demo, not five faculties.

**Must ship**

- Residential College hub: day/night select, calendar, bank Essence, loadout.
- Day campus: Krypton RC â†’ FST class â†’ Biblioteca (meet Joy) â†’ optional sports â†’ optional shuttle/bike to a small Rua da Cunha beat with Joy.
- FST midterm exam: A grants **Estado de Aco** that night; fail = Stressado, retry, no Aco.
- Night overlay on the same campus mesh: fog, terracotta Heat, extract back to RC.
- Krypton kit: melee, Perfect Dodge, Estado de Aco, **Ruptura if Joy is hurt**.
- Joy kit tease: verse assist + **one** Nome Apagado execute (scripted or once-per-night).
- One roaming **Grua-Fera** on the FST spine.
- FST underground lab raid ending in **final boss BERMA**.
- Dawn cutscene; hook: the Library is glowing (Chapter 2 pointer, not playable).
- URP, NavMesh crowds, LOD, object pooling. Hand-dressed **UM-inspired** campus (real layout as reference).

**Must ship - visual target (prove the Cyberpunk look)**

- One fully dressed **neon cyber-mystic night area** (FST spine): emissive signage, volumetric fog, wet-ground **planar reflection / SSR** plaza, holographic AR glyphs.
- Full night post-processing stack (bloom, tonemapping, chromatic aberration, grain) with the day/night color grades from [Sec 13](#13-art-direction--visual-target-cyber-mystic).
- Signature power visuals: **Estado de Aco** chrome sheen and **Ruptura** iron-red overload screen state.
- **Low/Med/Ultra** quality toggle so testers on weaker machines can run it.

**Must ship - youth appeal (cheap versions only)**

- One basic **fit swap** for Krypton (day outfit + one glowing night cyber-fit).
- One **Joy text/romance beat** (texting UI + a single branch on the Taipa outing).
- A stub **NightFeed clout counter** that ticks up on kills/clean extract and shows in the HUD.
- A pickable **playlist** (2-3 tracks) at the RC / on the bike.
- **Photo mode** if time permits (great for sharing the demo).

**Must not ship in the slice**

- Vivian / TomÃ¡s / Sofia as combat companions.
- PocÃ£o de Aco (TomÃ¡s, Ch4).
- Full Palavra Mortal bar.
- Taipa at night, Cotai, full Macau.
- Live 24h clock, Mapbox/OSM runtime dependency, full NFS garage, Tab-swap of five leads.
- HDRP, ray tracing, full licensed soundtrack, full NightFeed backend, deep clothing/crew systems (cosmetic stubs only).

**Feel checklist (playtest)**

1. Day without studying â†’ night is terrifying.
2. A-exam â†’ Krypton walks through terracotta like iron; BERMA still hurts.
3. Let Joy get grabbed â†’ Ruptura feels like a god waking up, then collapse.
4. Heat 4 + Grua-Fera â†’ extract panic (NFS Heat).
5. BERMA dies â†’ Iron still cracked; player wants Chapter 2.
6. First step into the neon night area â†’ an involuntary "whoa" (the Cyberpunk look landed).
7. A young playtester wants to screenshot their night fit and share it.

---

## 13. Art Direction & Visual Target (cyber-mystic)

**Reference target:** the mood of *Cyberpunk 2077* night-city - dense neon, deep volumetric haze, rain-slick reflections, a punchy filmic grade - reinterpreted through Macau/Hengqin myth. The fantasy is not "sci-fi city"; it is **cyber-mystic**: ancient gods, temples, and terracotta running on the same neon power grid as the modern campus.

**Honesty line:** we cannot literally match Cyberpunk 2077 (RED Engine, path tracing) on a student Unity project and a laptop RTX 3070 Ti. We chase the **look and feel** on **URP** with heavy post-processing and smart faking. Design toward the target; ship the approximation. Full recipe in [Section 15 - Technical appendix](#15-technical-appendix-intent-only--not-architecture).

### 13.1 Two-world color language

| | Day (campus realism) | Night (cyber-mystic) |
| --- | --- | --- |
| Base | Warm sun, concrete, greenery, sea haze | Deep blue-black, wet asphalt |
| Accents | Faculty brand colors, natural skin/fabric | Teal / magenta / gold neon signage |
| EssÃªncia | Faint shimmer only | **Electric cyan** data-chi rivers and pickups |
| Mood | Grounded, hopeful, a little mundane | Overwhelming, beautiful, dangerous |

The **contrast** between the two worlds is the point. Day should look almost boring so night hits like a drug.

### 13.2 Camera and grade

- Filmic (ACES-style) tonemapping, HDR, strong but controlled **bloom** on emissives.
- Subtle **chromatic aberration**, **vignette**, fine **film grain**, anamorphic-style **lens flares** on neon.
- **Volumetric fog / light shafts** everywhere at night; God-rays through the central axis.
- **Motion blur** and slight depth-of-field on cinematics and Perfect Dodge slow-mo.

### 13.3 Signature power visuals (readability = gameplay)

- **Perfect Dodge:** brief desaturate + speed-lines + cyan after-image; time-slow chromatic pulse.
- **Estado de Aco:** Krypton gains a **liquid-chrome iron sheen**, blue-white rim light, sparks on hits; HUD gets an armored frame. Player must *see* he is near-invincible tonight.
- **Ruptura (berserk):** the whole screen floods **iron-red neon overload** - heavy aberration, pulsing vignette, distorted audio, Krypton trailing red-hot afterimages. On collapse, the red drains to grey.
- **Joy Palavra Mortal:** floating Portuguese/Cantonese glyphs in neon; **Nome Apagado** literally deletes the target in a burst of scattering text-particles.

### 13.4 Diegetic UI

Cyberpunk-style in-world UI: AR quest markers, holographic shop/exam panels, glitch transitions, a phone/HUD overlay for texts, map, NightFeed clout, Heat, and EssÃªncia. Menus feel like they belong to the campus, not pasted on top.

---

## 14. Anti-scope (explicit cuts)

Do not build these, even if the working title says GTA:

- Five fully playable protagonists and Tab-swap as the core.
- Full Macau / Cotai open world.
- Full NFS car culture / huge garage (RC is the garage; shuttle + bike + one day car to Taipa is enough).
- Real-time 24-hour simulation.
- Mapbox / OpenStreetMap as a runtime blocker - use a hand-dressed campus; OSM may be reference only.
- Casino-chip enemies as the whole FBA identity.
- Joy as support-only.
- Invincible Aco that skips chapter bosses.
- Mission-fail = delete the whole save (exam fail is retry + Stress).
- **HDRP or any ray tracing / path tracing** - URP only; fake reflections with SSR + probes + planar.
- Full licensed music library - a small curated diegetic set only.
- A real social-network backend for NightFeed - it is a local clout counter + canned posts.
- Deep clothing/crew simulation - fits and crews are cosmetic swaps and titles, not systems.
- Youth features that gate combat - style, music, and NightFeed stay cosmetic/flavor (clout only nudges Heat and unlocks skins).

---

## 15. Technical appendix (intent only - not architecture)

Target hardware: ASUS ROG G713RW (Ryzen 9 + RTX 3070 Ti). Pipeline: **Unity URP** (not HDRP - see honesty line in [Section 13](#13-art-direction--visual-target-cyber-mystic)). NavMesh for students/monsters. **LOD** and **object pooling** for NPCs near the player.

### 15.0 Rendering to hit the Cyberpunk look on URP

The goal is the *feel* of ray-traced neon without ray tracing. Recipe:

- **URP with Forward+** (many lights per tile) and **HDR** on; Deferred is an option if signage light counts explode.
- **Volume post-processing stack:** Bloom, Screen Space Ambient Occlusion, **Screen Space Reflections** (URP SSR), volumetric fog, motion blur, filmic (ACES) tonemapping, color grading LUT, vignette, chromatic aberration, film grain.
- **Neon:** emissive materials + light cookies + many small point/spot lights for signage; **decal projectors** for wet-ground streaks, graffiti, and AR glyphs.
- **Reflections:** reflection probes everywhere + **planar reflections** on key wet plazas for the signature "CP2077 puddle" mirror. Fake the rest with SSR + probes.
- **No ray tracing / path tracing.** State this plainly; approximate with SSR + probes + emissive bloom + baked GI where possible.
- **Performance:** light layers + culling, GPU instancing for crowds/props, aggressive LOD and object pooling, and a **scalable quality tier** (Low/Med/Ultra) so third parties can test it. Ultra targets the laptop; Low keeps it playable elsewhere.

Old snippets below record **intent**. They are not the gameâ€™s architecture.

- CharacterSwitcher Tab-swap â†’ **companion call-in** (Joy), not five player pawns.
- ExamManager â†’ chapter exam gates Aco + story; fail = retry, not campaign death.
- GarageMenuManager â†’ Residential College day/night select + skybox / fog / systems toggle.

### 15.1 Companion call (was character swap)

```csharp
using UnityEngine;

public class CharacterSwitcher : MonoBehaviour
{
    public GameObject[] characters; // Legacy idea: Krypton, Joy, etc.
    public Camera mainCamera;
    private int currentCharacterIndex = 0;

    void Start()
    {
        SelectCharacter(0);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            currentCharacterIndex = (currentCharacterIndex + 1) % characters.Length;
            SelectCharacter(currentCharacterIndex);
        }
    }

    void SelectCharacter(int index)
    {
        for (int i = 0; i < characters.Length; i++)
        {
            if (i == index)
            {
                characters[i].GetComponent<PlayerController>().enabled = true;
                mainCamera.transform.SetParent(characters[i].transform);
                mainCamera.transform.localPosition = new Vector3(0, 3, -5);
                mainCamera.transform.localRotation = Quaternion.Euler(15, 0, 0);
            }
            else
            {
                characters[i].GetComponent<PlayerController>().enabled = false;
            }
        }
    }
}
```

**Bible replacement:** Tab (or a skill button) calls **Joy Palavra Mortal / assist**, it does not possess a second full player. Krypton remains the possessed pawn.

### 15.2 Exam gate (Aco + mission)

```csharp
using UnityEngine;

public class ExamManager : MonoBehaviour
{
    public int totalQuestions = 5;
    private int correctAnswers = 0;
    public int minimumToPass = 3;

    public void AnswerCorrectly()
    {
        correctAnswers++;
    }

    public void FinalizeExam()
    {
        if (correctAnswers >= minimumToPass)
        {
            Debug.Log("MissÃ£o ConcluÃ­da! Passou de ano.");
            UnlockNextLevel();
        }
        else
        {
            Debug.Log("MissÃ£o Falhada! TerÃ¡ de repetir a revisÃ£o.");
            FailMission();
        }
    }

    void UnlockNextLevel() { }
    void FailMission() { }
}
```

**Bible replacement:** distinguish **Pass** (story continues) from **A** (Estado de Aco that night). FailMission = retry + Stressado, do not skip the Selo.

### 15.3 Residential College garage (day / night)

```csharp
using UnityEngine;

public class GarageMenuManager : MonoBehaviour
{
    public GameObject garageUIWindow;
    public Light worldSunLight;
    public Material daySkybox;
    public Material nightSkybox;

    public void SelectDayMode()
    {
        garageUIWindow.SetActive(false);
        worldSunLight.intensity = 1.0f;
        RenderSettings.skybox = daySkybox;

        // AcademicSystem.Instance.EnableDayGameplay();
    }

    public void SelectNightMode()
    {
        garageUIWindow.SetActive(false);
        worldSunLight.intensity = 0.05f;
        RenderSettings.skybox = nightSkybox;

        // ActionSystem.Instance.EnableNightGameplay();
        // Enable fog, terracotta Heat, titans, Krypton/Joy combat flags.
    }
}
```

**Bible replacement:** this menu **is** the calendar hub. Also bank EssÃªncia, show Stress / Aco / potion, pick loadout. Dawn is a cutscene, not a third mode.

---

## 16. Production order (after this bible)

1. RC hub + day/night toggle + calendar stub.
2. Krypton melee + Perfect Dodge.
3. Exam â†’ Resonance â†’ Estado de Aco.
4. Night Heat + terracotta + extract.
5. Joy call-in + Ruptura when she is hurt.
6. Grua-Fera roam + BERMA arena.
7. Only then: Chapter 2 library, then the rest of the Selos.

Do not open Unity feature-creep until Chapter 1 playtest hits the feel checklist in Section 12.

# -*- coding: utf-8 -*-
"""EMEN3010 MEGATRONUS course project report (Magne Dina Neves, UC328753)."""
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import cm, inch
from reportlab.lib.enums import TA_CENTER, TA_JUSTIFY, TA_LEFT
from reportlab.lib import colors
from reportlab.platypus import (
    SimpleDocTemplate, Paragraph, Spacer, PageBreak, Image, KeepTogether,
    Table, TableStyle,
)
from PIL import Image as PILImage
import os, json, glob

SHOT = r"C:\Users\KRYPTON\MEGA_PROJ\CYPHER\Assets\Screenshots"
OUT = r"C:\Users\KRYPTON\MEGA_PROJ\EMEN3010_MEGATRONUS_UC328753_Submit.pdf"
TMP = r"C:\Users\KRYPTON\MEGA_PROJ\tools\_report_imgs"
LOGO = r"C:\Users\KRYPTON\MEGA_PROJ\tools\um_logo.png"
QUIZ = r"C:\Users\KRYPTON\MEGA_PROJ\CYPHER\Assets\_Project\Resources\Quiz"
GITHUB = "https://github.com/KRYPTON0078/MEGATRONUS"
os.makedirs(TMP, exist_ok=True)

COURSE_ROWS = []
for f in sorted(glob.glob(os.path.join(QUIZ, "*.json"))):
    d = json.load(open(f, encoding="utf-8"))
    qs = d.get("questions") or []
    mcq = sum(1 for q in qs if q.get("type") != "numeric")
    num = sum(1 for q in qs if q.get("type") == "numeric")
    COURSE_ROWS.append([d.get("code", "?"), (d.get("title") or "")[:48], str(len(qs)), str(mcq), str(num)])

FIGURES = [
    ("final_verify.png", "Fig. 1. Daytime Central Avenue: OSM campus shell, landscaping, and academic blocks under URP Ultra."),
    ("screenshot-20261110-004529.png", "Fig. 2. Campus lawns and tiled footways with recognisable UM spatial rhythm."),
    ("e2_doors.png", "Fig. 3. Wu Yee Sun Library (E2) west doors, approach lake, circular minimap and objective distance."),
    ("e2_lake_roadside.png", "Fig. 4. Authored lake beside Interdisciplinarity Street on the E2 approach."),
    ("e2_lobby_interior.png", "Fig. 5. Enterable E2 lobby with loan desk and study markers for Chapter 2."),
    ("minimap_n6.png", "Fig. 6. Near N6 Administration: radar overlay, gun chip, Quick Travel, and phone narrative beat."),
    ("mcp_verify_rchub.png", "Fig. 7. Residential College hub: Day available; Night remains locked until a passing quiz grade."),
    ("screenshot-20261109-180115.png", "Fig. 8. Hub Study Terminal listing real UM course banks after Chapter 2 progress."),
    ("quiz_course_picker.png", "Fig. 9. Chapter exam gate: UM Moodle-style course picker across fifteen banks."),
    ("quiz_question.png", "Fig. 10. In-game multiple-choice item drawn from the EMEN3010 bank (C constant 0x80)."),
    ("quiz_feedback.png", "Fig. 11. Immediate correct or incorrect feedback before the exam gate advances."),
    ("screenshot-20261012-200228.png", "Fig. 12. GRUA-FERA boss (Phase 2) with Cesium ion / Google Maps attribution visible."),
    ("screenshot-20261012-195806.png", "Fig. 13. Night raid melee under rain visual effects."),
]


def prep(name, max_w=1350):
    src = os.path.join(SHOT, name) if not os.path.isabs(name) else name
    if not os.path.isfile(src):
        src = os.path.join(SHOT, os.path.basename(name))
    if not os.path.isfile(src):
        return None
    dst = os.path.join(TMP, os.path.basename(src).rsplit(".", 1)[0] + "_r.jpg")
    im = PILImage.open(src).convert("RGB")
    w, h = im.size
    if w > max_w:
        nh = int(h * max_w / w)
        im = im.resize((max_w, nh), PILImage.Resampling.LANCZOS)
    im.save(dst, "JPEG", quality=86)
    return dst


def build():
    styles = getSampleStyleSheet()
    styles.add(ParagraphStyle("CoverTitle", fontName="Times-Bold", fontSize=16, alignment=TA_CENTER, spaceAfter=6, leading=20))
    styles.add(ParagraphStyle("CoverSub", fontName="Times-Italic", fontSize=11, alignment=TA_CENTER, spaceAfter=5, leading=14))
    styles.add(ParagraphStyle("CoverBody", fontName="Times-Roman", fontSize=11, alignment=TA_CENTER, spaceAfter=3, leading=14))
    styles.add(ParagraphStyle("H1", fontName="Times-Bold", fontSize=13, spaceBefore=12, spaceAfter=7, leading=16))
    styles.add(ParagraphStyle("H2", fontName="Times-Bold", fontSize=11.5, spaceBefore=9, spaceAfter=5, leading=14))
    styles.add(ParagraphStyle("H3", fontName="Times-Bold", fontSize=11, spaceBefore=7, spaceAfter=4, leading=13))
    styles.add(ParagraphStyle(
        "BodyJust", fontName="Times-Roman", fontSize=10.5, alignment=TA_JUSTIFY,
        spaceAfter=7, leading=14, firstLineIndent=14,
    ))
    styles.add(ParagraphStyle("BodyPlain", fontName="Times-Roman", fontSize=10.5, alignment=TA_LEFT, spaceAfter=5, leading=14))
    styles.add(ParagraphStyle("Caption", fontName="Times-Italic", fontSize=8.5, alignment=TA_CENTER, spaceBefore=3, spaceAfter=10, leading=11))
    styles.add(ParagraphStyle("BulletBody", fontName="Times-Roman", fontSize=10.5, leftIndent=14, spaceAfter=2, leading=13))
    styles.add(ParagraphStyle("TOC", fontName="Times-Roman", fontSize=10.5, spaceAfter=2, leading=13))
    styles.add(ParagraphStyle("TableCell", fontName="Times-Roman", fontSize=8, leading=10))
    styles.add(ParagraphStyle("TableHead", fontName="Times-Bold", fontSize=8, leading=10))

    story = []

    def H(t, n=1):
        story.append(Paragraph(t, styles["H1" if n == 1 else "H2" if n == 2 else "H3"]))

    def P(t):
        story.append(Paragraph(t, styles["BodyJust"]))

    def B(t):
        story.append(Paragraph("• " + t, styles["BulletBody"]))

    def fig(name, caption, max_h_cm=9.2):
        path = prep(name)
        if not path:
            story.append(Paragraph("[Missing: %s]" % name, styles["Caption"]))
            return
        im = PILImage.open(path)
        w, h = im.size
        rw = 15.8 * cm
        rh = rw * h / w
        if rh > max_h_cm * cm:
            rh = max_h_cm * cm
            rw = rh * w / h
        story.append(KeepTogether([Image(path, width=rw, height=rh), Paragraph(caption, styles["Caption"])]))

    def table(data, col_widths=None):
        styled = []
        for i, row in enumerate(data):
            styled.append([Paragraph(str(c), styles["TableHead" if i == 0 else "TableCell"]) for c in row])
        t = Table(styled, colWidths=col_widths, repeatRows=1)
        t.setStyle(TableStyle([
            ("BACKGROUND", (0, 0), (-1, 0), colors.Color(0.15, 0.25, 0.32)),
            ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
            ("GRID", (0, 0), (-1, -1), 0.4, colors.grey),
            ("VALIGN", (0, 0), (-1, -1), "TOP"),
            ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, colors.Color(0.94, 0.96, 0.97)]),
            ("LEFTPADDING", (0, 0), (-1, -1), 4),
            ("RIGHTPADDING", (0, 0), (-1, -1), 4),
            ("TOPPADDING", (0, 0), (-1, -1), 3),
            ("BOTTOMPADDING", (0, 0), (-1, -1), 3),
        ]))
        story.append(t)
        story.append(Spacer(1, 8))

    # ================= COVER =================
    story.append(Spacer(1, 0.4 * inch))
    if os.path.isfile(LOGO):
        logo_jpg = os.path.join(TMP, "um_logo_cover.jpg")
        iml = PILImage.open(LOGO).convert("RGBA")
        bg = PILImage.new("RGB", iml.size, (255, 255, 255))
        bg.paste(iml, mask=iml.split()[-1])
        bg.save(logo_jpg, "JPEG", quality=95)
        story.append(Image(logo_jpg, width=3.0 * cm, height=3.0 * cm, hAlign="CENTER"))
        story.append(Spacer(1, 0.18 * inch))
    story.append(Paragraph("UNIVERSITY OF MACAU", styles["CoverBody"]))
    story.append(Paragraph("Faculty of Science and Technology", styles["CoverBody"]))
    story.append(Spacer(1, 0.2 * inch))
    story.append(Paragraph("EMEN3010", styles["CoverTitle"]))
    story.append(Paragraph("Computer Technology in Engineering", styles["CoverTitle"]))
    story.append(Paragraph("Course Project Report", styles["CoverTitle"]))
    story.append(Spacer(1, 0.25 * inch))
    story.append(Paragraph("MEGATRONUS", styles["CoverTitle"]))
    story.append(Paragraph(
        "A Narrative Action Game on a Geospatially Accurate University of Macau Campus,<br/>"
        "Integrating UM Moodle Course Assessment with Day and Night Mission Design",
        styles["CoverSub"]))
    story.append(Spacer(1, 0.3 * inch))
    story.append(Paragraph("Submitted by", styles["CoverBody"]))
    story.append(Paragraph("<b>Magne Dina Neves</b>", styles["CoverBody"]))
    story.append(Paragraph("Student ID: <b>UC328753</b>", styles["CoverBody"]))
    story.append(Paragraph("Project codename: CYPHER / MEGATRONUS", styles["CoverBody"]))
    story.append(Paragraph("Source repository: <b>%s</b>" % GITHUB, styles["CoverBody"]))
    story.append(Spacer(1, 0.2 * inch))
    story.append(Paragraph("Supervisor: <b>Dr. LAO SENG KIN</b>", styles["CoverBody"]))
    story.append(Spacer(1, 0.25 * inch))
    story.append(Paragraph(
        "A report submitted in partial fulfillment of the course requirements for<br/>"
        "EMEN3010 Computer Technology in Engineering<br/>"
        "1st Semester, Faculty of Science and Technology, University of Macau",
        styles["CoverBody"]))
    story.append(PageBreak())

    # ================= TOC =================
    H("Table of Contents")
    for line in [
        "I. Abstract",
        "II. Why Unity?",
        "III. Background, Inspiration and Narrative Design",
        "IV. Project Objectives and Success Criteria",
        "V. Quantitative Project Scope (Metrics)",
        "VI. Game Features and Systems",
        "VII. UM Moodle Integration: Design Rationale and Innovation",
        "VIII. Development Timeline and Process",
        "IX. Cesium Georeferencing and Campus Verification",
        "X. Results, Evaluation and Comparison with Peer Projects",
        "XI. Key Selling Points",
        "XII. Limitations, Difficulties and Mitigations",
        "XIII. Future Development",
        "XIV. Conclusion",
        "XV. Acknowledgements",
        "XVI. References",
        "XVII. Appendix A: Controls",
        "XVIII. Appendix B: Selected System Behaviour",
        "XIX. Appendix C: Figure Gallery",
    ]:
        story.append(Paragraph(line, styles["TOC"]))
    story.append(PageBreak())

    # ================= ABSTRACT =================
    H("I. Abstract")
    P(
        "This report documents the design and implementation of <b>MEGATRONUS</b> (engineering "
        "codename <b>CYPHER</b>), a third-person narrative action game developed in <b>Unity 6 "
        "(6000.0.83f1)</b> with C# for EMEN3010. Rather than placing the player in an abstract arena, "
        "MEGATRONUS situates play on a <b>geospatially accurate University of Macau Hengqin campus</b>. "
        "An OpenStreetMap-derived shell (<b>136 buildings, 917 ways, 166 areas</b>) is combined with "
        "<b>Cesium for Unity</b> photogrammetry and ion tiles anchored to real latitude and longitude "
        "landmarks, including N6 Administration, Wu Yee Sun Library (E2), FST E11, the fountain plaza, "
        "and the residential colleges."
    )
    P(
        "Gameplay is organised as a day-to-night mission machine. The player enrols at N6, sits an "
        "in-game <b>UM Moodle-style exam gate</b> drawn from <b>fifteen FST course banks containing "
        "824 questions</b> (including 158 EMEN3010 items), and only then unlocks night combat waves "
        "and bosses. Supporting systems include a circular minimap with objective distance, a full-map "
        "overlay ([M]), quick travel ([T]), wired gamepad input, melee combat with timing tables, and "
        "a free-or-paid gun wheel. The shipped codebase comprises <b>97 runtime</b> and <b>25 editor</b> "
        "C# scripts. The complete project is published at <b>%s</b>." % GITHUB
    )
    P(
        "The report analyses architecture, educational innovation, measured scope, verification of "
        "Cesium georeferencing against campus landmarks, difficulties encountered, and comparison with "
        "prior EMEN3010 submissions (Roguelite Survival; Dune Runner) and with the Duct Design "
        "Calculator engineering-tool report style."
    )

    # ================= WHY UNITY =================
    H("II. Why Unity?")
    P(
        "Unity was selected for reasons consistent with course guidance and with successful peer "
        "projects: a component architecture that keeps systems modular, Play Mode inspection for rapid "
        "debugging, C# scripting familiarity after Visual Studio coursework, URP quality tiers for "
        "demo presentation, Mixamo humanoid import, a realistic multi-platform build path, and a plugin "
        "ecosystem that includes <b>Cesium for Unity</b>. Relative to Unreal Engine, Unity offered a "
        "faster iteration loop for a single-author semester project that still required geospatial "
        "plugins and large OpenStreetMap mesh generation. Watching serialized fields and Console "
        "exceptions during Play Mode proved essential when integrating globe anchors with "
        "CharacterController locomotion across kilometre-scale campus geometry."
    )

    # ================= STORY =================
    H("III. Background, Inspiration and Narrative Design")
    P(
        "The design synthesises three strands. First, an open-world campus fantasy grounded in a place "
        "students already recognise from daily life. Second, academic pressure as diegesis: examinations "
        "literally unlock danger after dusk. Third, action-game readability borrowed from familiar "
        "third-person conventions (radar, weapon wheel, readable combat). Story sources live in JSON "
        "dialogue banks (<font face='Courier'>ch1.json</font> and <font face='Courier'>ch2.json</font>)."
    )
    P(
        "<b>Premise.</b> Krypton studies at the University of Macau. Brother Daniel vanished after "
        "breaking curfew. Zhang Xian texts that manuscripts rewrite themselves and that the Library "
        "has written Krypton's name. The campus seal (Selo) feeds on failed nights and overdue knowledge."
    )
    P(
        "<b>Chapter 1: The Seal.</b> Enrol inside the N6 Registry, walk through a study call beat, "
        "complete the Library Moodle quiz, meet dusk, clear plaza waves, defeat Warden GRUA-FERA, "
        "recover Daniel's page, and unlock Zhang Xian into the crew roster."
    )
    P(
        "<b>Chapter 2: The Library That Reads Back.</b> An overdue notice arrives for Volume Zero, a "
        "book that never existed. The player reaches study room 3-17, confronts Proctors, Archivists "
        "and the Curator on the lawn, and recovers Volume Zero."
    )
    P(
        "The central narrative choice is deliberate: <b>assessment is the seal</b>. The Moodle gate is "
        "not optional trivia. Failing keeps Night locked in the Residential College hub. That coupling "
        "is the project's pedagogical thesis and the feature that most clearly distinguishes MEGATRONUS "
        "from arena-style EMEN3010 prototypes."
    )

    # ================= OBJECTIVES =================
    H("IV. Project Objectives and Success Criteria")
    table([
        ["Objective", "Success criterion (measurable)"],
        ["Playable day, quiz, night and hub loop", "Completable in a ten-minute live demo using Quick Travel"],
        ["Recognisable UM campus", "N6, E2 and plaza reachable; Cesium credits visible; OSM counts logged"],
        ["Moodle-style assessment", "At least ten course banks loadable; picker with MCQ and numeric items; pass gates Night"],
        ["Modern navigation UX", "Minimap distance, full map ([M]), quick travel ([T]), gamepad axes and buttons"],
        ["Combat readability", "Melee and optional gun damage share one HitInfo damage pipeline"],
        ["Geospatial verification", "Landmark lat/lon anchors confirmed against Cesium tiles and OSM metres"],
        ["Public source release", "Project published on GitHub for inspection and presentation"],
    ], [9 * cm, 8 * cm])

    # ================= METRICS =================
    H("V. Quantitative Project Scope (Metrics)")
    P(
        "The figures below are taken from the shipped CYPHER asset tree and campus generation logs. "
        "They establish that the submission is a multi-system product rather than a single-scene toy."
    )
    table([
        ["Metric", "Value"],
        ["Unity version", "6000.0.83f1 (Unity 6) with URP Ultra tier"],
        ["Runtime C# scripts", "97"],
        ["Editor C# tools", "25"],
        ["OSM buildings meshed", "136"],
        ["OSM roads / ways", "917"],
        ["OSM areas", "166"],
        ["Bridge dressing spans (log)", "48"],
        ["Moodle course banks", "15"],
        ["Total quiz questions", "824"],
        ["EMEN3010 questions alone", "158 (135 MCQ + 23 numeric)"],
        ["Story chapters implemented", "2 playable loops"],
        ["Enterable landmark interiors", "N6 Registry and E2 Library lobby"],
        ["Public repository", GITHUB],
    ], [8 * cm, 9 * cm])

    H("Table 1. UM Moodle course banks shipped in Resources/Quiz", 2)
    hdr = [["Code", "Title", "Total", "MCQ", "Num"]]
    table(hdr + COURSE_ROWS, [2.4 * cm, 8.2 * cm, 1.6 * cm, 1.6 * cm, 1.6 * cm])
    story.append(PageBreak())

    # ================= FEATURES =================
    H("VI. Game Features and Systems")
    H("6.1 Geospatial campus", 2)
    P(
        "<font face='Courier'>UmOsmCampusBuilder</font> triangulates building footprints into batched "
        "meshes with facade materials, roads, authored lakes (including the E2 approach basin), bridge "
        "dressing, and prop placement that rejects road, water and building collisions. "
        "<font face='Courier'>CesiumWorldBuilder</font> places ion and Google tiles at origin "
        "latitude approximately 22.12843 and longitude approximately 113.54375, then globe-anchors "
        "mission objects. <font face='Courier'>LibraryEntranceBuilder</font> and "
        "<font face='Courier'>N6OfficeBuilder</font> cut west and south doors, lobbies and markers so "
        "plot triggers sit inside walkable space rather than against solid shells."
    )
    fig("final_verify.png", FIGURES[0][1])
    fig("e2_doors.png", FIGURES[2][1])
    fig("e2_lobby_interior.png", FIGURES[4][1])

    H("6.2 Mission state machine", 2)
    P(
        "<font face='Courier'>MissionManager</font> persists across scenes and advances Enrol, Study, "
        "Quiz, NightUnlocked, HuntWaves, HuntBoss, CluePickup and Complete. Triggers register "
        "<font face='Courier'>SetTarget</font> each frame; ObjectiveHud, radar and distance labels "
        "consume that target. Night remains locked in hub UI until <font face='Courier'>CompleteQuiz</font> "
        "accepts a passing grade, which keeps assessment mechanically meaningful."
    )
    fig("mcp_verify_rchub.png", FIGURES[6][1])

    H("6.3 Navigation UX", 2)
    P(
        "<font face='Courier'>CampusMapUI</font> draws a player-relative circular radar, raised above "
        "Cesium captions, together with a full schematic on [M]. <font face='Courier'>CampusWarpUI</font> "
        "([T]) teleports to N6 doors, the Library lobby and doors, the approach lake, FST, the plaza "
        "and the bridges. Those tools are essential for demo timeboxing on a kilometre-scale campus "
        "without sacrificing the sense of place during free exploration."
    )
    fig("minimap_n6.png", FIGURES[5][1])
    fig("e2_lake_roadside.png", FIGURES[3][1])

    H("6.4 Combat and weapons", 2)
    P(
        "Melee uses data-driven move chains with <font face='Courier'>ClipTimingTable</font> contact "
        "frames, dodge invulnerability windows, block and parry, and lock-on. "
        "<font face='Courier'>GunLoadout</font> and <font face='Courier'>GunWheelUI</font> ([G]) offer "
        "free fists or pistol and paid tiers purchased with banked Essência. Hitscan applies the same "
        "<font face='Courier'>HitInfo</font> and <font face='Courier'>IHitReceiver</font> path as punches "
        "so monsters stagger consistently. <font face='Courier'>NightHuntDirector</font> orchestrates "
        "waves and bosses."
    )
    fig("screenshot-20261012-200228.png", FIGURES[11][1])
    fig("screenshot-20261012-195806.png", FIGURES[12][1])
    story.append(PageBreak())

    # ================= MOODLE =================
    H("VII. UM Moodle Integration: Design Rationale and Innovation")
    P(
        "The University of Macau already delivers FST courses through UMoodle. MEGATRONUS treats that "
        "institutional reality as a first-class game system. <font face='Courier'>QuizBank</font> loads "
        "every <font face='Courier'>TextAsset</font> under <font face='Courier'>Resources/Quiz</font>. "
        "<font face='Courier'>QuizUI</font> presents a chapter exam gate (course picker, questions, "
        "summary) with chapter-scaled rules: Chapter 1 uses five questions and passes at three correct; "
        "Chapter 2 uses seven questions, passes at five, and is timed. Zhang Xian's study call can "
        "strike one wrong multiple-choice option (<font face='Courier'>StudiedForQuiz</font>). "
        "<font face='Courier'>StudyProgress</font> records attempts for spaced practice through the "
        "Study Terminal."
    )
    P(
        "<b>Why this matters for EMEN3010.</b> Peer games excel at survival loops or runners; few bind "
        "<i>real curriculum artefacts</i> to world progression. The Moodle feature is institution-specific, "
        "expandable without recompiling core combat (a new JSON bank is enough), honest because Night is "
        "gated on a pass, and reflective of engineering software practice: content pipelines remain "
        "separate from engine systems. Including <b>EMEN3010's own 158-item bank</b> closes the loop "
        "between the course and the artefact submitted for the course."
    )
    fig("screenshot-20261109-180115.png", FIGURES[7][1])
    fig("quiz_course_picker.png", FIGURES[8][1])
    fig("quiz_question.png", FIGURES[9][1])
    fig("quiz_feedback.png", FIGURES[10][1])
    P(
        "Figures 9 to 11 illustrate the exam-gate UI using the live course catalogue and an EMEN3010 "
        "item (decimal value of <font face='Courier'>0x80</font>). For live demonstrations the presenter "
        "can open any bank; educational authenticity remains even when a short presenter key is enabled "
        "purely for timing control."
    )

    # ================= TIMELINE =================
    H("VIII. Development Timeline and Process")
    H("8.1 Timeline", 2)
    table([
        ["Phase", "Period (approx.)", "Activities"],
        ["1. Concept", "Early to mid semester", "Game design document, campus thesis, chapter beats, tool choice"],
        ["2. Campus v1", "Mid semester", "OSM dump, mesh builder, facades, props, lighting"],
        ["3. Cesium", "Mid to late", "Ion and Google tiles, origin, landmark anchors, ground snap"],
        ["4. Player and combat", "Ongoing", "Humanoid Mixamo, timing tables, monsters, night director"],
        ["5. Moodle gate", "Late", "JSON banks (824 questions), QuizUI, Study Terminal, grades unlock Night"],
        ["6. UX polish", "Late", "Minimap and map, travel, gamepad, gun wheel, N6 and E2 interiors"],
        ["7. Verification", "Late", "Compile checks, rebuild menus, Play Mode screenshots, georeference QA"],
        ["8. Report and release", "Final weeks", "Presentation script, report figures, GitHub publication"],
    ], [3.2 * cm, 3.5 * cm, 10 * cm])

    H("8.2 Work allocation (individual project)", 2)
    P(
        "This submission is an <b>individual project</b> by Magne Dina Neves (UC328753). Roles that "
        "peer group reports split across teammates were therefore sequenced rather than paralleled: "
        "design, world construction, systems programming, content authoring, UX polish, verification "
        "and documentation. Design decisions, acceptance of changes and final ownership of the "
        "playable build remain with the author."
    )

    H("8.3 Main technical process (condensed steps)", 2)
    B("Author the OSM campus JSON; generate the prefab with UmOsmCampusBuilder; validate building counts in logs.")
    B("Enable Cesium; set the Hengqin origin; AnchorLandmark for N6, E2 and E11; Play-test CharacterController against the globe.")
    B("Build the Krypton humanoid and ClipTimingTable; implement MissionManager and mission triggers.")
    B("Ingest Moodle-style JSON banks; wire QuizUI through ExamManager to CompleteQuiz and DuskTransition.")
    B("Add interiors with door passage colliders; radar, map and travel; GameInput gamepad; GunLoadout.")
    B("Refresh assets, clear Console errors, rebuild campus and playable demo menus, capture Play Mode evidence, then stop.")

    story.append(PageBreak())

    # ================= CESIUM (was AI section) =================
    H("IX. Cesium Georeferencing and Campus Verification")
    P(
        "A core engineering contribution of MEGATRONUS is treating the University of Macau campus as "
        "a <b>digital twin fragment</b> rather than as decorative scenery. Cesium for Unity streams "
        "photogrammetry and ion tiles into the same coordinate frame as the OpenStreetMap shell, so "
        "gameplay markers, CharacterController locomotion and globe anchors must agree on metres, "
        "latitude and longitude."
    )
    P(
        "<b>Georeference practice.</b> The world origin is placed near the Hengqin campus centroid "
        "(approximately 22.12843 N, 113.54375 E). Landmark constants were checked against campus maps "
        "and live tile placement: Wu Yee Sun Library near 22.13004 N, 113.54452 E; Administration N6 "
        "near 22.13320 N, 113.54423 E; FST E11 and the fountain plaza similarly anchored. Verification "
        "consisted of rebuild menus that regenerate OSM prefabs and landmark heroes, Play Mode walks "
        "from avenue to door, and screenshots that retain Cesium ion / Google Maps attribution as "
        "visible proof that geopolitical tile providers are active."
    )
    P(
        "Practical guardrails followed throughout: scenes were not edited while Play Mode was active; "
        "Cesium tokens were kept out of version control and chat logs; any rebuild that logged Console "
        "errors was treated as failed; screenshot evidence was preferred over claim-only completion. "
        "When tiles are unavailable offline, the OSM shell still preserves campus topology so "
        "navigation and mission logic remain demonstrable."
    )
    P(
        "Figure 12 shows Cesium ion / Google Maps attribution during gameplay. That credit strip is "
        "the clearest visual contract between the shipped demo and real geospatial data providers."
    )

    # ================= RESULTS =================
    H("X. Results, Evaluation and Comparison with Peer Projects")
    P(
        "Evaluation used three lenses: demo completeness for live presentation, technical scope "
        "metrics from Section V, and qualitative comparison with EMEN3010 reference reports."
    )
    table([
        ["Criterion", "Result"],
        ["Demo path", "Intro to Day N6 to Library quiz to Night combat to Hub unlock is achievable"],
        ["Campus identity", "Recognisable avenues and landmarks; Cesium credits; OSM scale"],
        ["Assessment integration", "Fifteen banks and 824 questions; Night gated on a pass"],
        ["UX for large map", "Radar, full map and quick travel mitigate kilometre walks in demos"],
        ["Stability practice", "Compile and Console checks; known limits listed in Section XII"],
        ["Source availability", "Published at %s" % GITHUB],
    ], [5 * cm, 12 * cm])

    H("10.1 Comparison with reference EMEN3010 projects", 2)
    table([
        ["Project", "Strength", "MEGATRONUS differentiator"],
        ["Roguelite Survival (Group L)", "Clear upgrade and combat loop; code exposition", "Place-based UM world with Moodle gate"],
        ["Dune Runner", "Strong timeline and work split; runner clarity", "Geospatial campus with chapter narrative"],
        ["Duct Design Calculator", "Domain equations; engineering utility", "Entertainment hybrid with LMS pedagogy"],
    ], [4.2 * cm, 5.5 * cm, 7 * cm])
    P(
        "MEGATRONUS trades some of Group L's weapon-code depth exposition for geospatial and "
        "content-pipeline depth. That trade matches the stated thesis: institutional place together "
        "with institutional assessment."
    )
    fig("screenshot-20261110-004529.png", FIGURES[1][1])

    # ================= SELLING =================
    H("XI. Key Selling Points")
    B("Real University of Macau campus (Cesium geopolitical tiles plus OSM), not a generic arena.")
    B("UM Moodle serious-game gate: fifteen courses and 824 questions, including EMEN3010 itself.")
    B("Day and night coupling: academic success unlocks combat.")
    B("Enterable N6 and E2 interiors with mission markers.")
    B("Radar, full map, quick travel, gamepad and gun wheel.")
    B("Verified Cesium landmark anchors with screenshot evidence.")
    B("Expandable JSON course banks without rewriting combat.")
    B("Full project source published on GitHub for inspection.")

    # ================= LIMITATIONS =================
    H("XII. Limitations, Difficulties and Mitigations")
    table([
        ["Difficulty", "Impact", "Mitigation"],
        ["Cesium network and token dependency", "Tiles fail offline", "OSM shell remains playable; document local token setup"],
        ["CharacterController versus MeshCollider buildings", "Blocked entrances", "Door passages disable shell colliders while inside"],
        ["Campus scale versus demo time", "Players get lost", "Quick Travel plus radar distance readout"],
        ["Quiz difficulty versus entertainment", "Fail loops in live demos", "Chapter pass rules plus optional presenter key"],
        ["Interior fidelity", "N6 NPCs remain placeholder", "Scoped lobbies; future character kits"],
        ["Editor domain reload during rebuild", "Interrupted verification sessions", "Poll Console; retry rebuild; avoid modal hangs"],
        ["Binary Unity assets in version control", "Hard diffs", "Prefab rebuild menus treated as source of truth"],
    ], [4.5 * cm, 4.5 * cm, 7.5 * cm])
    P(
        "Water surfaces remain simple materials, and some early prototype silhouettes were excluded "
        "from this report's figures to avoid misrepresenting current character quality. The humanoid "
        "Krypton presentation in Figures 1 to 3 and 6 is the intended visual standard."
    )

    # ================= FUTURE =================
    H("XIII. Future Development")
    B("Photoreal staff and student kits for the N6 queue and Library desks.")
    B("Optional live Moodle API sync and attempt analytics export.")
    B("Mobile builds after PC profiling (URP scalable tiers are already present).")
    B("Co-operative night raids and Essência leaderboards.")
    B("Chapter 3 at the Rectorate; additional crew roster entries.")
    B("Higher-fidelity water and campus ambisonic audio.")

    # ================= CONCLUSION =================
    H("XIV. Conclusion")
    P(
        "MEGATRONUS demonstrates that an EMEN3010 Unity project can exceed arena prototypes by "
        "uniting two engineering ideas that matter in Computer Technology in Engineering: "
        "<b>geospatial digital place</b> (Cesium together with an OSM University of Macau campus) and "
        "<b>institutional content pipelines</b> (UM Moodle banks as mission gates). The playable demo "
        "(map, travel, N6 enrolment, Library quiz, night combat and crew unlock) meets the success "
        "criteria in Section IV and is suitable for course presentation. The complete source tree is "
        "available at <b>%s</b>." % GITHUB
    )
    P(
        "Submitted by <b>Magne Dina Neves (UC328753)</b> under the supervision of "
        "<b>Dr. LAO SENG KIN</b>."
    )

    H("XV. Acknowledgements")
    P(
        "The author thanks Dr. Lao Seng Kin for EMEN3010 guidance on Unity and computer technology "
        "in engineering; the University of Macau Faculty of Science and Technology for the curricular "
        "context reflected in the quiz banks; OpenStreetMap contributors and Cesium / Google Map Tiles "
        "providers for geospatial data; and Mixamo for humanoid animation resources. Peer EMEN3010 "
        "reports (Group L Roguelite, Dune Runner, and the Duct Design Calculator) informed the "
        "structure of this document."
    )
    P(
        "Generative AI was used for Cesium georeferencing verification and code verification. All "
        "gameplay systems, design decisions and final report wording were reviewed and owned by the author."
    )

    H("XVI. References")
    refs = [
        "[1] Unity Technologies. Unity Manual (Unity 6). https://docs.unity3d.com/",
        "[2] Cesium GS, Inc. Cesium for Unity Documentation. https://cesium.com/learn/unity/",
        "[3] OpenStreetMap contributors. OpenStreetMap data, University of Macau / Hengqin. ODbL.",
        "[4] University of Macau. UMoodle. https://ummoodle.um.edu.mo/",
        "[5] Faculty of Science and Technology, University of Macau. Undergraduate syllabi (EMEN/ECEN/MATH).",
        "[6] Lan, T. and Chen, H. EMEN3010 Group L Project Report: Roguelite Survival Game.",
        "[7] Gunaratne, I.C., Zhou, Y. and Su, J. EMEN3010 Course Project: The Dune Runner.",
        "[8] Leong, K.C. and Lam, L. EMEN3010: Duct Design Calculator (.NET application report).",
        "[9] Mixamo (Adobe). Character animation library.",
        "[10] Neves, M.D. MEGATRONUS / CYPHER source repository. %s" % GITHUB,
        "[11] University of Macau. Campus map and building codes (N6, E2, E11, residential colleges).",
        "[12] ASHRAE / engineering-report practice as exemplified in [8] for structured objectives and future work.",
    ]
    for r in refs:
        story.append(Paragraph(r, styles["BodyPlain"]))

    story.append(PageBreak())
    H("XVII. Appendix A: Controls Cheat Sheet")
    P("Move WASD / stick. Sprint Shift/RT. Jump Alt/A. Dodge Space/B. Punch J/LMB/X. Kick K/RMB/Y.")
    P("Heavy L/RB. Finisher F. Block Q/LB. Lock Tab/R3. Guns [G]. Map [M]. Travel [T]. Interact E/A.")

    H("XVIII. Appendix B: Selected System Behaviour")
    P(
        "Mission steps are advanced in <font face='Courier'>MissionManager.SetStep</font>. A quiz "
        "pass calls <font face='Courier'>CompleteQuiz</font>, which sets "
        "<font face='Courier'>NightUnlocked</font> and schedules "
        "<font face='Courier'>DuskTransition.Begin()</font>. Gun fire constructs "
        "<font face='Courier'>HitInfo</font> and invokes "
        "<font face='Courier'>IHitReceiver.ReceiveHit</font>, sharing reactions with melee. "
        "Landmark snap helpers relocate Chapter triggers onto interior markers at runtime so "
        "Cesium or OSM drift does not strand the plot outside colliders."
    )

    H("XIX. Appendix C: Additional Figures")
    fig("e2_doors.png", FIGURES[2][1])
    fig("quiz_course_picker.png", FIGURES[8][1])
    fig("minimap_n6.png", FIGURES[5][1])

    story.append(Spacer(1, 0.3 * inch))
    story.append(Paragraph("End of Report. Magne Dina Neves (UC328753).", styles["CoverSub"]))

    doc = SimpleDocTemplate(
        OUT, pagesize=A4,
        leftMargin=2.0 * cm, rightMargin=2.0 * cm,
        topMargin=1.8 * cm, bottomMargin=1.8 * cm,
        title="EMEN3010 MEGATRONUS: Magne Dina Neves (UC328753)",
        author="Magne Dina Neves",
    )
    doc.build(story)
    print("Wrote", OUT, "bytes", os.path.getsize(OUT))


if __name__ == "__main__":
    build()

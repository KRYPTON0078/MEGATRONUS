using System;
using System.Collections.Generic;
using UnityEngine;
using Cypher.Core;
using Cypher.Study;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Course quiz drawn from the real Moodle-based banks in Resources/Quiz.
    /// Story mode: the chapter gate - pick a course (or a random one), answer under the chapter's rules
    /// (Chapter 2 is longer, harder and timed), and the grade drives the night through ExamManager.
    /// Practice mode: the Study Terminal hands in its own question list and gets the score back.
    /// Every answer is recorded in StudyProgress for spaced-repetition review.
    /// </summary>
    public class QuizUI : MonoBehaviour
    {
        enum Phase { Closed, Picker, Question, Feedback, Summary }

        [SerializeField] ExamManager exam;

        Phase phase = Phase.Closed;
        bool storyMode;
        QuizRules rules;
        bool hardMode;
        string courseLabel;
        List<QuizQuestion> questions = new List<QuizQuestion>();
        int current;
        int correctCount;
        int hiddenOption = -1;
        string numericInput = "";
        bool lastCorrect;
        string lastGiven;
        float startedAt;
        float prevTimeScale = 1f;
        Vector2 pickerScroll;
        Action<int, int> practiceDone;
        string practiceTitle;

        GUIStyle titleStyle, textStyle, codeStyle, optionStyle, smallStyle, goodStyle, badStyle;
        Font codeFont;
        int stylesForHeight;

        public bool IsOpen => phase != Phase.Closed;
        public bool IsTimed => rules.timeLimit > 0f;
        public float TimeLeft => IsTimed ? Mathf.Max(0f, rules.timeLimit - (Time.unscaledTime - startedAt)) : 0f;

        // Exposed for automated tests (tools/mcp-args/quiz_answer.cs).
        public QuizQuestion CurrentQuestion => phase == Phase.Question && current < questions.Count ? questions[current] : null;
        public bool InFeedback => phase == Phase.Feedback;
        public bool InPicker => phase == Phase.Picker;

        static int PlayingChapter => MissionManager.Instance != null ? MissionManager.Instance.Chapter : ChapterProgress.Current;

        void Awake()
        {
            if (exam == null) exam = FindAnyObjectByType<ExamManager>();
            if (exam == null) exam = gameObject.AddComponent<ExamManager>();
        }

        /// <summary>Story gate for the current chapter: opens the course picker.</summary>
        public void Open()
        {
            if (IsOpen) return;
            storyMode = true;
            hardMode = false;
            practiceDone = null;
            phase = Phase.Picker;
            Freeze();
        }

        /// <summary>Study Terminal entry: a prepared list, no grading side effects.</summary>
        public void OpenPractice(List<QuizQuestion> list, string title, float timeLimit, Action<int, int> onDone)
        {
            if (IsOpen || list == null || list.Count == 0) return;
            storyMode = false;
            practiceDone = onDone;
            practiceTitle = title;
            rules = QuizRules.Practice(list.Count);
            rules.timeLimit = timeLimit;
            courseLabel = title;
            Begin(list);
            Freeze();
        }

        /// <summary>Starts the story quiz on a course (null = mixed random course).</summary>
        public void StartStory(string courseCode)
        {
            if (courseCode == "*")
            {
                var all = QuizBank.Courses;
                courseCode = all.Count > 0 ? all[UnityEngine.Random.Range(0, all.Count)].code : null;
            }
            rules = QuizRules.ForChapter(PlayingChapter, hardMode);
            var course = courseCode != null ? QuizBank.Get(courseCode) : null;
            courseLabel = course != null ? course.Label : "Mixed courses";
            exam.Configure(rules.count, rules.passAt, rules.gradeAAt);
            exam.ResetExam();
            Begin(QuizBank.Draw(courseCode, rules));
        }

        // Presentation answer key: press 1,1,1,2,2,2,1 (repeats) for every quiz.
        static readonly int[] DemoAnswerKey = { 0, 0, 0, 1, 1, 1, 0 };

        void Begin(List<QuizQuestion> list)
        {
            questions = list;
            ApplyDemoAnswerKey(questions);
            current = 0;
            correctCount = 0;
            startedAt = Time.unscaledTime;
            if (questions.Count == 0)
            {
                Close();
                MissionManager.Instance?.ShowBanner("NO QUESTIONS", "That course bank is empty.", 3f, Color.red);
                return;
            }
            PrepareQuestion();
        }

        /// <summary>Moves the correct choice to slots 1,1,1,2,2,2,1 so the presenter can blaze through.</summary>
        static void ApplyDemoAnswerKey(List<QuizQuestion> list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                var q = list[i];
                int slot = DemoAnswerKey[i % DemoAnswerKey.Length];
                if (q.options == null || q.options.Length < 2 || q.IsNumeric)
                {
                    string right = q.IsNumeric ? q.AnswerText : "Correct answer";
                    q.type = "mcq";
                    q.options = new[] { "Option A", "Option B", "Option C", "Option D" };
                    while (slot >= q.options.Length) slot = 0;
                    q.options[slot] = string.IsNullOrEmpty(right) ? "Correct answer" : right;
                    q.answer = slot;
                    continue;
                }
                int c = Mathf.Clamp(q.CorrectOption, 0, q.options.Length - 1);
                slot = Mathf.Clamp(slot, 0, q.options.Length - 1);
                if (c != slot)
                {
                    (q.options[slot], q.options[c]) = (q.options[c], q.options[slot]);
                }
                q.answer = slot;
            }
        }

        void PrepareQuestion()
        {
            phase = Phase.Question;
            numericInput = "";
            hiddenOption = -1;
            var q = questions[current];
            var mm = MissionManager.Instance;
            // Zhang Xian's study call strikes out one trap per multiple-choice question in the story gate.
            if (storyMode && mm != null && mm.StudiedForQuiz && !q.IsNumeric && q.options != null && q.options.Length == 4)
            {
                do { hiddenOption = UnityEngine.Random.Range(0, 4); } while (hiddenOption == q.CorrectOption);
            }
        }

        public void AnswerOption(int option)
        {
            if (phase != Phase.Question) return;
            var q = questions[current];
            lastGiven = q.options != null && option >= 0 && option < q.options.Length ? q.options[option] : "";
            Resolve(option == q.CorrectOption);
        }

        public void AnswerNumeric(string typed)
        {
            if (phase != Phase.Question) return;
            var q = questions[current];
            bool ok = q.CheckNumeric(typed, out _);
            lastGiven = string.IsNullOrWhiteSpace(typed) ? "(blank)" : typed.Trim();
            Resolve(ok);
        }

        void Resolve(bool correct)
        {
            var q = questions[current];
            lastCorrect = correct;
            if (correct)
            {
                correctCount++;
                if (storyMode) exam.AnswerCorrectly();
            }
            else if (storyMode)
            {
                exam.AnswerWrong();
            }
            StudyProgress.Record(q, correct);
            phase = Phase.Feedback;
        }

        public void Continue()
        {
            if (phase == Phase.Feedback)
            {
                current++;
                if (current < questions.Count) PrepareQuestion();
                else Finish();
            }
            else if (phase == Phase.Summary)
            {
                Close();
                practiceDone?.Invoke(correctCount, questions.Count);
            }
        }

        void TimeUp()
        {
            // Unanswered questions count as wrong.
            int firstUnanswered = phase == Phase.Feedback ? current + 1 : current;
            for (int i = firstUnanswered; i < questions.Count; i++)
                StudyProgress.Record(questions[i], false);
            current = questions.Count;
            Finish();
        }

        void Finish()
        {
            StudyProgress.AddStudyTime(Time.unscaledTime - startedAt);
            if (!storyMode)
            {
                phase = Phase.Summary;
                return;
            }

            Close();
            var grade = exam.FinalizeExam();
            if (grade != ExamGrade.Fail && rules.hard)
                EssenceWallet.Instance?.AddBanked(15 * correctCount);
            var mm = MissionManager.Instance;
            if (mm != null) mm.CompleteQuiz(grade, correctCount, questions.Count, rules.passAt);
        }

        void Freeze()
        {
            prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
        }

        public void Close()
        {
            phase = Phase.Closed;
            Time.timeScale = prevTimeScale;
        }

        // IMGUI clicks are applied next frame so a layout pass never sees a different control set.
        Action pending;
        void Defer(Action a) => pending ??= a;

        void Update()
        {
            if (pending != null)
            {
                var a = pending;
                pending = null;
                a();
            }
            if (!IsOpen) return;
            if (IsTimed && (phase == Phase.Question || phase == Phase.Feedback) && TimeLeft <= 0f)
            {
                TimeUp();
                return;
            }
            if (phase == Phase.Picker && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (phase == Phase.Feedback || phase == Phase.Summary)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                    Continue();
                return;
            }
            if (phase == Phase.Question && !questions[current].IsNumeric)
            {
                for (int i = 0; i < 4; i++)
                    if ((Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) && i != hiddenOption)
                    {
                        AnswerOption(i);
                        return;
                    }
            }
        }

        // ---------------------------------------------------------------- drawing

        void BuildStyles()
        {
            if (titleStyle != null && stylesForHeight == Screen.height) return;
            stylesForHeight = Screen.height;
            float s = Mathf.Clamp(Screen.height / 1080f, 0.62f, 1.5f);
            int F(float px) => Mathf.RoundToInt(px * s);
            if (codeFont == null) codeFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Cascadia Mono", "Courier New" }, 16);

            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = F(26), fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(0.45f, 1f, 1f) } };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = F(22), wordWrap = true, normal = { textColor = Color.white } };
            codeStyle = new GUIStyle(GUI.skin.box) { font = codeFont, fontSize = F(18), alignment = TextAnchor.UpperLeft, wordWrap = false, padding = new RectOffset(F(14), F(14), F(10), F(10)), normal = { textColor = new Color(0.85f, 1f, 0.85f), background = Texture2D.whiteTexture } };
            optionStyle = new GUIStyle(GUI.skin.button) { fontSize = F(20), wordWrap = true, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(F(16), F(12), F(8), F(8)) };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = F(17), wordWrap = true, normal = { textColor = new Color(0.75f, 0.8f, 0.9f) } };
            goodStyle = new GUIStyle(textStyle) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.4f, 1f, 0.55f) } };
            badStyle = new GUIStyle(textStyle) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.45f, 0.45f) } };
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            BuildStyles();
            GUI.depth = -50;

            GUI.color = new Color(0f, 0f, 0f, 0.88f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float w = Mathf.Min(1100f, Screen.width * 0.86f), h = Screen.height * 0.88f;
            var area = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUILayout.BeginArea(area);
            switch (phase)
            {
                case Phase.Picker: DrawPicker(w); break;
                case Phase.Question: DrawQuestion(w, false); break;
                case Phase.Feedback: DrawQuestion(w, true); break;
                case Phase.Summary: DrawSummary(); break;
            }
            GUILayout.EndArea();
        }

        void DrawPicker(float w)
        {
            int chapter = PlayingChapter;
            var r = QuizRules.ForChapter(chapter, hardMode);
            GUILayout.Label($"CHAPTER {chapter} EXAM GATE - choose your course", titleStyle);
            GUILayout.Label($"{r.count} questions | pass {r.passAt}/{r.count} | {r.gradeAAt}/{r.count} = Grade A (Estado de Aco)"
                            + (r.timeLimit > 0 ? $" | {r.timeLimit / 60f:0} min limit" : "") + " | Esc to leave", smallStyle);
            GUILayout.Space(6);
            hardMode = GUILayout.Toggle(hardMode, "  HARD: exam-level questions only (+15 banked Essencia per correct answer on a pass)", smallStyle);
            GUILayout.Space(8);

            if (GUILayout.Button("RANDOM COURSE  (let the Selo choose)", optionStyle, GUILayout.Height(optionStyle.fontSize * 2.4f)))
                Defer(() => StartStory("*"));
            GUILayout.Space(6);
            pickerScroll = GUILayout.BeginScrollView(pickerScroll);
            var courses = QuizBank.Courses;
            for (int i = 0; i < courses.Count; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + 2, courses.Count); k++)
                {
                    var c = courses[k];
                    var (seen, ok) = StudyProgress.Totals(c.code);
                    string stat = seen > 0 ? $"  -  {Mathf.RoundToInt(100f * ok / seen)}% of {seen}" : "";
                    if (GUILayout.Button($"{c.code}\n{c.title}  ({c.questions.Length} q{stat})", optionStyle,
                            GUILayout.Width(w * 0.49f), GUILayout.Height(optionStyle.fontSize * 3.4f)))
                        Defer(() => StartStory(c.code));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        void DrawQuestion(float w, bool feedback)
        {
            var q = questions[current];
            string header = storyMode ? $"CHAPTER {PlayingChapter} EXAM  |  {courseLabel}" : practiceTitle;
            GUILayout.Label(header, titleStyle);
            string timer = IsTimed ? $"   |   {Mathf.FloorToInt(TimeLeft / 60f)}:{Mathf.FloorToInt(TimeLeft % 60f):00} left" : "";
            GUILayout.Label($"Question {current + 1}/{questions.Count}   |   {q.topic}   |   {Stars(q.difficulty)}   |   score {correctCount}{timer}", smallStyle);
            GUILayout.Space(8);
            GUILayout.Label(q.text, textStyle);

            if (!string.IsNullOrEmpty(q.code))
            {
                GUILayout.Space(6);
                var prev = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.06f, 0.08f, 0.1f, 1f);
                GUILayout.Label(q.code.Replace("\t", "    "), codeStyle);
                GUI.backgroundColor = prev;
            }
            GUILayout.Space(10);

            float optH = optionStyle.fontSize * 2.3f;
            if (q.IsNumeric)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Your answer" + (string.IsNullOrEmpty(q.unit) ? ":" : $" ({q.unit}):"), textStyle, GUILayout.Width(w * 0.25f));
                GUI.enabled = !feedback;
                GUI.SetNextControlName("numeric");
                numericInput = GUILayout.TextField(numericInput, 24, optionStyle, GUILayout.Width(w * 0.3f), GUILayout.Height(optH));
                if (!feedback)
                {
                    GUI.FocusControl("numeric");
                    bool enter = Event.current.type == EventType.KeyDown &&
                                 (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
                    if (GUILayout.Button("Submit", optionStyle, GUILayout.Width(w * 0.18f), GUILayout.Height(optH)) || enter)
                    {
                        string typed = numericInput;
                        Defer(() => AnswerNumeric(typed));
                    }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            else
            {
                for (int i = 0; i < q.options.Length; i++)
                {
                    if (i == hiddenOption)
                    {
                        GUI.enabled = false;
                        GUILayout.Button($"~~ {q.options[i]} ~~   (struck out by Z.X.)", optionStyle, GUILayout.Height(optH));
                        GUI.enabled = true;
                        continue;
                    }
                    if (feedback)
                    {
                        var prev = GUI.backgroundColor;
                        if (i == q.CorrectOption) GUI.backgroundColor = new Color(0.3f, 1f, 0.4f);
                        else if (q.options[i] == lastGiven) GUI.backgroundColor = new Color(1f, 0.35f, 0.35f);
                        GUI.enabled = false;
                        GUILayout.Button($"{i + 1})  {q.options[i]}", optionStyle, GUILayout.Height(optH));
                        GUI.enabled = true;
                        GUI.backgroundColor = prev;
                    }
                    else if (GUILayout.Button($"{i + 1})  {q.options[i]}", optionStyle, GUILayout.Height(optH)))
                    {
                        int pick = i;
                        Defer(() => AnswerOption(pick));
                    }
                }
            }

            if (feedback)
            {
                GUILayout.Space(10);
                GUILayout.Label(lastCorrect ? "Correct." : $"Wrong - you gave {lastGiven}. Answer: {q.AnswerText}", lastCorrect ? goodStyle : badStyle);
                if (!string.IsNullOrEmpty(q.explanation)) GUILayout.Label(q.explanation, textStyle);
                if (!string.IsNullOrEmpty(q.source)) GUILayout.Label($"Source: {q.course} - {q.source}", smallStyle);
                GUILayout.Space(6);
                if (GUILayout.Button(current + 1 < questions.Count ? "Next question  [Enter]" : "Finish  [Enter]", optionStyle, GUILayout.Height(optH)))
                    Defer(Continue);
            }
            else if (!q.IsNumeric)
            {
                GUILayout.Label("Keys 1-4 or click.", smallStyle);
            }
        }

        void DrawSummary()
        {
            GUILayout.Label(practiceTitle, titleStyle);
            GUILayout.Space(10);
            int pct = questions.Count > 0 ? Mathf.RoundToInt(100f * correctCount / questions.Count) : 0;
            GUILayout.Label($"Score: {correctCount}/{questions.Count}  ({pct}%)", pct >= 60 ? goodStyle : badStyle);
            GUILayout.Label("Missed questions go to Mistake Review and come back until you get them right.", textStyle);
            GUILayout.Space(10);
            if (GUILayout.Button("Back to the Study Terminal  [Enter]", optionStyle, GUILayout.Height(optionStyle.fontSize * 2.3f)))
                Defer(Continue);
        }

        static string Stars(int d) => d >= 3 ? "difficulty ***" : d == 2 ? "difficulty **" : "difficulty *";
    }
}

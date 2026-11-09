using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Cypher.Study;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Residential College study desk: real-course practice outside the story.
    /// Topic drills, Leitner mistake review and a timed mock exam, all feeding StudyProgress.
    /// </summary>
    public class StudyTerminalUI : MonoBehaviour
    {
        const int DrillSize = 10;
        const int MockSize = 20;
        const float MockMinutes = 30f;
        const int EssenciaPerPractice = 2;
        const int EssenciaPerMock = 4;

        QuizUI quiz;
        QuizCourse course;
        Vector2 scroll;
        string lastResult = "";
        GUIStyle title, text, small, button, bar;

        public bool IsOpen { get; private set; }
        public QuizCourse SelectedCourse => course;

        void Awake()
        {
            quiz = FindAnyObjectByType<QuizUI>();
            if (quiz == null) quiz = gameObject.AddComponent<QuizUI>();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            IsOpen = true;
            course = null;
            scroll = Vector2.zero;
        }

        /// <summary>Safe to call from another OnGUI.</summary>
        public void OpenNextFrame() => Defer(Open);

        public void Close()
        {
            IsOpen = false;
            StudyProgress.Flush();
        }

        public void SelectCourse(string code)
        {
            course = QuizBank.Get(code);
            scroll = Vector2.zero;
        }

        public void StartDrill(string topic)
        {
            if (course == null) return;
            var list = QuizBank.Draw(course.code, QuizRules.Practice(DrillSize), topic);
            string label = $"PRACTICE  {course.code}" + (topic != null ? $"  -  {topic}" : "  -  mixed");
            quiz.OpenPractice(list, label, 0f, (ok, total) => Reward(label, ok, total, EssenciaPerPractice));
        }

        public void StartReview()
        {
            var list = StudyProgress.DueReview(course?.code, DrillSize);
            string label = "MISTAKE REVIEW  " + (course?.code ?? "all courses");
            quiz.OpenPractice(list, label, 0f, (ok, total) => Reward(label, ok, total, EssenciaPerPractice));
        }

        public void StartMock()
        {
            if (course == null) return;
            var list = MockExam(course, MockSize);
            string label = $"MOCK EXAM  {course.code}  ({MockMinutes:0} min)";
            quiz.OpenPractice(list, label, MockMinutes * 60f, (ok, total) =>
                Reward(label, ok, total, ok * 10 >= total * 6 ? EssenciaPerMock : 0));
        }

        /// <summary>Topic coverage proportional to the bank, with an exam-like 30/45/25 difficulty mix.</summary>
        public static List<QuizQuestion> MockExam(QuizCourse c, int count)
        {
            var picked = new List<QuizQuestion>();
            var byTopic = c.questions.GroupBy(q => q.topic).ToList();
            foreach (var g in byTopic)
            {
                int share = Mathf.Max(1, Mathf.RoundToInt(count * g.Count() / (float)c.questions.Length));
                var pool = g.ToList();
                QuizBank.Shuffle(pool);
                picked.AddRange(pool.OrderBy(q => q.difficulty == 2 ? 0 : 1).Take(share));
            }
            QuizBank.Shuffle(picked);
            if (picked.Count > count) picked = picked.Take(count).ToList();
            if (picked.Count < count)
            {
                var rest = c.questions.Except(picked).ToList();
                QuizBank.Shuffle(rest);
                picked.AddRange(rest.Take(count - picked.Count));
            }
            return picked.OrderBy(q => q.difficulty).ToList();
        }

        void Reward(string label, int ok, int total, int perCorrect)
        {
            int essencia = ok * perCorrect;
            if (essencia > 0) EssenceWallet.Instance?.AddBanked(essencia);
            lastResult = $"{label}: {ok}/{total}" + (essencia > 0 ? $"  (+{essencia} Essencia banked)" : "");
            StudyProgress.Flush();
        }

        System.Action pending;
        void Defer(System.Action a) => pending ??= a;

        void Update()
        {
            if (pending != null)
            {
                var a = pending;
                pending = null;
                a();
            }
            if (IsOpen && !quiz.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                if (course != null) course = null;
                else Close();
            }
        }

        int F(int px) => Mathf.RoundToInt(px * Screen.height / 1080f);

        void Styles()
        {
            if (title != null && title.fontSize == F(30)) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = F(30), fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.45f, 0.95f, 1f) } };
            text = new GUIStyle(GUI.skin.label) { fontSize = F(20), wordWrap = true, normal = { textColor = Color.white } };
            small = new GUIStyle(text) { fontSize = F(16), normal = { textColor = new Color(0.75f, 0.8f, 0.9f) } };
            button = new GUIStyle(GUI.skin.button) { fontSize = F(19), alignment = TextAnchor.MiddleLeft, wordWrap = true, padding = new RectOffset(F(14), F(10), F(6), F(6)) };
            bar = new GUIStyle(GUI.skin.box);
        }

        void OnGUI()
        {
            if (!IsOpen || quiz.IsOpen) return;
            Styles();
            GUI.depth = -40;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float w = Mathf.Min(1150f, Screen.width * 0.88f), h = Screen.height * 0.9f;
            GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h));
            if (course == null) DrawCourses(w);
            else DrawCourse(w);
            if (!string.IsNullOrEmpty(lastResult))
                GUILayout.Label(lastResult, text);
            GUILayout.EndArea();
        }

        void DrawCourses(float w)
        {
            GUILayout.Label("STUDY TERMINAL  -  real UM courses", title);
            var (seen, ok) = StudyProgress.Totals(null);
            int due = StudyProgress.DueCount(null);
            GUILayout.Label($"Answered {seen}  |  accuracy {(seen > 0 ? 100 * ok / seen : 0)}%  |  study time {StudyProgress.StudyMinutes} min  |  {due} mistakes due  |  Esc closes", small);
            GUILayout.Space(6);
            if (due > 0 && GUILayout.Button($"Review {Mathf.Min(due, DrillSize)} due mistakes across all courses", button, GUILayout.Height(F(44))))
                Defer(StartReview);
            GUILayout.Space(6);

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var c in QuizBank.Courses)
            {
                GUILayout.BeginHorizontal();
                float m = StudyProgress.Mastery(c, null);
                int d = StudyProgress.DueCount(c.code);
                if (GUILayout.Button($"{c.code}  {c.title}\n{c.questions.Length} questions  |  mastery {m * 100f:0}%" + (d > 0 ? $"  |  {d} due" : ""),
                        button, GUILayout.Width(w * 0.7f), GUILayout.Height(F(58))))
                    Defer(() => SelectCourse(c.code));
                DrawBar(m, w * 0.26f);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        void DrawCourse(float w)
        {
            GUILayout.Label($"{course.code}  {course.title}", title);
            var (seen, ok) = StudyProgress.Totals(course.code);
            GUILayout.Label($"Answered {seen}  |  accuracy {(seen > 0 ? 100 * ok / seen : 0)}%  |  Esc goes back", small);
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Mixed drill ({DrillSize})", button, GUILayout.Height(F(46)))) Defer(() => StartDrill(null));
            int due = StudyProgress.DueCount(course.code);
            GUI.enabled = due > 0;
            if (GUILayout.Button($"Mistake review ({due} due)", button, GUILayout.Height(F(46)))) Defer(StartReview);
            GUI.enabled = true;
            if (GUILayout.Button($"Mock exam: {MockSize} q, {MockMinutes:0} min", button, GUILayout.Height(F(46)))) Defer(StartMock);
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            GUILayout.Label("Drill one topic:", text);

            scroll = GUILayout.BeginScrollView(scroll);
            var topics = course.topics != null && course.topics.Length > 0
                ? course.topics
                : course.questions.Select(q => q.topic).Distinct().ToArray();
            foreach (var t in topics)
            {
                int n = course.questions.Count(q => q.topic == t);
                if (n == 0) continue;
                float m = StudyProgress.Mastery(course, t);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"{t}   ({n} q, {m * 100f:0}%)", button, GUILayout.Width(w * 0.7f), GUILayout.Height(F(40))))
                    Defer(() => StartDrill(t));
                DrawBar(m, w * 0.26f);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        void DrawBar(float value, float width)
        {
            var r = GUILayoutUtility.GetRect(width, F(18), GUILayout.Width(width));
            r.y += F(12);
            GUI.Box(r, GUIContent.none, bar);
            var fill = new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(value), r.height - 4);
            GUI.color = Color.Lerp(new Color(1f, 0.35f, 0.35f), new Color(0.35f, 1f, 0.5f), value);
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}

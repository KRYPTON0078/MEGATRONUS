using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Cypher.Study
{
    [Serializable]
    public class QuizQuestion
    {
        public string id;
        public string topic;
        public int difficulty = 1;
        public string type = "mcq";
        public string text;
        public string code;
        public string[] options;
        public float answer;
        public float tolerance;
        public string unit;
        public string explanation;
        public string source;

        [NonSerialized] public string course;

        public bool IsNumeric => type == "numeric";
        public int CorrectOption => Mathf.RoundToInt(answer);

        public bool CheckNumeric(string typed, out float value)
        {
            value = 0f;
            if (string.IsNullOrWhiteSpace(typed))
                return false;
            string s = typed.Trim().Replace(',', '.').Replace(" ", "");
            if (!string.IsNullOrEmpty(unit) && s.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
                s = s.Substring(0, s.Length - unit.Length);
            if (!float.TryParse(s, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out value))
                return false;
            float allowed = Mathf.Max(Mathf.Abs(answer) * tolerance, 1e-4f * Mathf.Max(1f, Mathf.Abs(answer)));
            return Mathf.Abs(value - answer) <= allowed;
        }

        public string AnswerText => IsNumeric
            ? $"{answer:0.####}{(string.IsNullOrEmpty(unit) ? "" : " " + unit)}"
            : options != null && CorrectOption >= 0 && CorrectOption < options.Length ? options[CorrectOption] : "?";
    }

    [Serializable]
    public class QuizCourse
    {
        public string code;
        public string title;
        public string[] topics;
        public QuizQuestion[] questions;

        public string Label => $"{code}  {title}";
    }

    /// <summary>How a quiz is drawn and graded.</summary>
    public struct QuizRules
    {
        public int count;
        public int passAt;
        public int gradeAAt;
        public int minDifficulty;
        public int maxDifficulty;
        public float timeLimit;   // seconds, 0 = untimed
        public bool hard;

        /// <summary>Each chapter gate is harder than the one before; Hard swaps in exam-level questions.</summary>
        public static QuizRules ForChapter(int chapter, bool hard)
        {
            var r = chapter <= 1
                ? new QuizRules { count = 5, passAt = 3, gradeAAt = 5, minDifficulty = 1, maxDifficulty = 1 }
                : new QuizRules { count = 7, passAt = 5, gradeAAt = 7, minDifficulty = 1, maxDifficulty = 2, timeLimit = 420f };
            if (hard)
            {
                r.minDifficulty = Mathf.Min(3, r.maxDifficulty + 1);
                r.maxDifficulty = 3;
                r.hard = true;
            }
            return r;
        }

        public static QuizRules Practice(int count = 10) =>
            new QuizRules { count = count, passAt = 0, gradeAAt = count, minDifficulty = 1, maxDifficulty = 3 };
    }

    /// <summary>Loads every course bank from Resources/Quiz and draws questions from it.</summary>
    public static class QuizBank
    {
        static List<QuizCourse> courses;
        static Dictionary<string, QuizQuestion> byId;

        public static IReadOnlyList<QuizCourse> Courses
        {
            get
            {
                if (courses == null) Load();
                return courses;
            }
        }

        public static QuizCourse Get(string code) => Courses.FirstOrDefault(c => c.code == code);

        public static QuizQuestion Find(string id)
        {
            if (courses == null) Load();
            return id != null && byId.TryGetValue(id, out var q) ? q : null;
        }

        static void Load()
        {
            courses = new List<QuizCourse>();
            byId = new Dictionary<string, QuizQuestion>();
            foreach (var asset in Resources.LoadAll<TextAsset>("Quiz"))
            {
                try
                {
                    var c = JsonUtility.FromJson<QuizCourse>(asset.text);
                    if (c?.questions == null || c.questions.Length == 0) continue;
                    foreach (var q in c.questions)
                    {
                        q.course = c.code;
                        if (q.id != null) byId[q.id] = q;
                    }
                    courses.Add(c);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[MEGATRONUS] Quiz bank {asset.name} unreadable: {e.Message}");
                }
            }
            // The course of this semester first, then by code.
            courses.Sort((a, b) => a.code == "EMEN3010" ? -1 : b.code == "EMEN3010" ? 1 : string.CompareOrdinal(a.code, b.code));
        }

        /// <summary>Random draw, widening the difficulty band if the course is too thin for the rules.</summary>
        public static List<QuizQuestion> Draw(string courseCode, QuizRules rules, string topic = null)
        {
            IEnumerable<QuizQuestion> pool = courseCode == null
                ? Courses.SelectMany(c => c.questions)
                : Get(courseCode)?.questions ?? Array.Empty<QuizQuestion>();
            if (!string.IsNullOrEmpty(topic))
                pool = pool.Where(q => q.topic == topic);
            var all = pool.ToList();

            int lo = rules.minDifficulty, hi = rules.maxDifficulty;
            var band = all.Where(q => q.difficulty >= lo && q.difficulty <= hi).ToList();
            while (band.Count < rules.count && (lo > 1 || hi < 3))
            {
                lo = Mathf.Max(1, lo - 1);
                hi = Mathf.Min(3, hi + 1);
                band = all.Where(q => q.difficulty >= lo && q.difficulty <= hi).ToList();
            }
            Shuffle(band);
            return band.Take(rules.count).ToList();
        }

        public static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int k = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[k]) = (list[k], list[i]);
            }
        }
    }
}

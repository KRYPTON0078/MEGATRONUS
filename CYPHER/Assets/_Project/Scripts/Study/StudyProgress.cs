using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Cypher.Study
{
    /// <summary>
    /// Persistent study record: Leitner box per question (1 = just missed, 5 = mastered) and
    /// per-topic accuracy. Every answered question - story gate or Study Terminal - is recorded,
    /// so the game keeps a real revision history for the exams.
    /// </summary>
    public static class StudyProgress
    {
        [Serializable]
        class Card
        {
            public string id;
            public int box = 1;
            public int seen;
            public int correct;
            public long dueTicks;
        }

        [Serializable]
        class Save
        {
            public List<Card> cards = new List<Card>();
            public int studySeconds;
        }

        // Days until a card is due again, indexed by box.
        static readonly int[] IntervalDays = { 0, 0, 1, 3, 7, 16 };

        static Save data;
        static Dictionary<string, Card> map;

        static string FilePath => Path.Combine(Application.persistentDataPath, "study_progress.json");

        static void Ensure()
        {
            if (data != null) return;
            try
            {
                data = File.Exists(FilePath) ? JsonUtility.FromJson<Save>(File.ReadAllText(FilePath)) : new Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MEGATRONUS] Study progress unreadable, starting fresh: " + e.Message);
                data = new Save();
            }
            data ??= new Save();
            map = data.cards.ToDictionary(c => c.id, c => c);
        }

        public static void Record(QuizQuestion q, bool wasCorrect)
        {
            if (q?.id == null) return;
            Ensure();
            if (!map.TryGetValue(q.id, out var c))
            {
                c = new Card { id = q.id };
                map[q.id] = c;
                data.cards.Add(c);
            }
            c.seen++;
            if (wasCorrect)
            {
                c.correct++;
                c.box = Mathf.Min(5, c.box + 1);
            }
            else
            {
                c.box = 1;
            }
            c.dueTicks = DateTime.UtcNow.AddDays(IntervalDays[c.box]).Ticks;
            Persist();
        }

        public static void AddStudyTime(float seconds)
        {
            Ensure();
            data.studySeconds += Mathf.RoundToInt(seconds);
        }

        public static int StudyMinutes
        {
            get { Ensure(); return data.studySeconds / 60; }
        }

        static void Persist()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(data)); }
            catch (Exception e) { Debug.LogWarning("[MEGATRONUS] Could not save study progress: " + e.Message); }
        }

        public static void Flush() { if (data != null) Persist(); }

        /// <summary>Questions answered wrong at least once that are due again (box 1-4), oldest first.</summary>
        public static List<QuizQuestion> DueReview(string courseCode, int max)
        {
            Ensure();
            long now = DateTime.UtcNow.Ticks;
            return data.cards
                .Where(c => c.box < 5 && c.seen > c.correct && c.dueTicks <= now)
                .OrderBy(c => c.box).ThenBy(c => c.dueTicks)
                .Select(c => QuizBank.Find(c.id))
                .Where(q => q != null && (courseCode == null || q.course == courseCode))
                .Take(max)
                .ToList();
        }

        public static int DueCount(string courseCode) => DueReview(courseCode, int.MaxValue).Count;

        /// <summary>Mastery 0..1 for a topic: average Leitner level over all its questions (unseen = 0).</summary>
        public static float Mastery(QuizCourse course, string topic)
        {
            Ensure();
            var qs = course.questions.Where(q => topic == null || q.topic == topic).ToList();
            if (qs.Count == 0) return 0f;
            float sum = 0f;
            foreach (var q in qs)
                if (map.TryGetValue(q.id, out var c))
                    sum += (c.box - 1) / 4f * 0.85f + (c.seen > 0 ? 0.15f * c.correct / c.seen : 0f);
            return sum / qs.Count;
        }

        public static (int seen, int correct) Totals(string courseCode)
        {
            Ensure();
            int seen = 0, correct = 0;
            foreach (var c in data.cards)
            {
                var q = QuizBank.Find(c.id);
                if (q == null || (courseCode != null && q.course != courseCode)) continue;
                seen += c.seen;
                correct += c.correct;
            }
            return (seen, correct);
        }
    }
}

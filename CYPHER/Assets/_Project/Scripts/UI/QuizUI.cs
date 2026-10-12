using System.Collections.Generic;
using UnityEngine;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Interactive FST engineering quiz: 5 random questions from a real
    /// general-engineering bank, 4 options each. Studying at the library first
    /// crosses out one wrong option per question. Grade drives Resonance /
    /// Estado de Aco through ExamManager, then unlocks the night.
    /// </summary>
    public class QuizUI : MonoBehaviour
    {
        struct Question
        {
            public string Text;
            public string[] Options;
            public int Correct;

            public Question(string text, string a, string b, string c, string d, int correct)
            {
                Text = text;
                Options = new[] { a, b, c, d };
                Correct = correct;
            }
        }

        static readonly Question[] Bank =
        {
            new Question("Ohm's law: the voltage across a resistor equals...",
                "V = I / R", "V = I x R", "V = R / I", "V = I^2 + R", 1),
            new Question("The SI unit of force is the...",
                "Joule", "Pascal", "Newton", "Watt", 2),
            new Question("Newton's third law states that...",
                "F = m x a", "Energy is conserved", "Objects at rest stay at rest", "Every action has an equal and opposite reaction", 3),
            new Question("Electrical power dissipated by a resistor is...",
                "P = V x I", "P = V / I", "P = I / V", "P = V + I", 0),
            new Question("The derivative of position with respect to time is...",
                "Acceleration", "Velocity", "Jerk", "Momentum", 1),
            new Question("Which material property measures stiffness (resistance to elastic deformation)?",
                "Hardness", "Toughness", "Young's modulus", "Ductility", 2),
            new Question("The first law of thermodynamics is a statement of...",
                "Entropy always increasing", "Conservation of energy", "Heat flowing cold to hot", "Absolute zero being unreachable", 1),
            new Question("The SI unit of frequency is the...",
                "Hertz", "Henry", "Farad", "Tesla", 0),
            new Question("In a series circuit, which quantity is the same through every component?",
                "Voltage", "Resistance", "Current", "Power", 2),
            new Question("Concrete is strong in ______ but weak in ______.",
                "tension / compression", "compression / tension", "shear / torsion", "bending / shear", 1),
            new Question("Integrating acceleration over time gives the change in...",
                "Position", "Jerk", "Velocity", "Force", 2),
            new Question("Kirchhoff's current law: at any circuit node, the sum of currents...",
                "equals the supply voltage", "is zero", "equals total resistance", "doubles at each branch", 1),
            new Question("Which of these is NOT an SI base unit?",
                "Metre", "Kelvin", "Ampere", "Volt", 3),
            new Question("The efficiency of a machine is defined as...",
                "useful output / total input", "total input / useful output", "output - input", "input x output", 0),
        };

        [SerializeField] ExamManager exam;

        bool visible;
        List<int> picked;
        int current;
        int hiddenOption;      // index crossed out by the study hint (-1 = none)
        int feedbackFor = -1;  // option index the player just clicked
        float feedbackUntil;
        bool feedbackCorrect;
        int correctCount;
        bool finished;

        void Awake()
        {
            if (exam == null)
                exam = FindAnyObjectByType<ExamManager>();
            if (exam == null)
                exam = gameObject.AddComponent<ExamManager>();
        }

        public void Open()
        {
            if (visible || finished)
                return;

            visible = true;
            correctCount = 0;
            current = 0;
            exam.ResetExam();

            picked = new List<int>();
            var pool = new List<int>();
            for (int i = 0; i < Bank.Length; i++) pool.Add(i);
            for (int i = 0; i < 5; i++)
            {
                int k = Random.Range(0, pool.Count);
                picked.Add(pool[k]);
                pool.RemoveAt(k);
            }

            PrepareQuestion();
            Time.timeScale = 0f; // exam room freeze
        }

        void PrepareQuestion()
        {
            feedbackFor = -1;
            hiddenOption = -1;
            var mm = MissionManager.Instance;
            if (mm != null && mm.StudiedForQuiz)
            {
                // Cross out one random wrong option.
                var q = Bank[picked[current]];
                do { hiddenOption = Random.Range(0, 4); } while (hiddenOption == q.Correct);
            }
        }

        public bool IsOpen => visible;

        void Update()
        {
            if (!visible || feedbackFor >= 0)
                return;
            for (int i = 0; i < 4; i++)
                if ((Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) && i != hiddenOption)
                {
                    Answer(i);
                    return;
                }
        }

        void Answer(int option)
        {
            var q = Bank[picked[current]];
            feedbackFor = option;
            feedbackCorrect = option == q.Correct;
            feedbackUntil = Time.unscaledTime + 0.9f;

            if (feedbackCorrect)
            {
                correctCount++;
                exam.AnswerCorrectly();
            }
            else
            {
                exam.AnswerWrong();
            }
        }

        void AdvanceOrFinish()
        {
            current++;
            if (current < picked.Count)
            {
                PrepareQuestion();
                return;
            }

            visible = false;
            Time.timeScale = 1f;
            var grade = exam.FinalizeExam();
            var mm = MissionManager.Instance;
            finished = mm == null ? grade != ExamGrade.Fail : mm.CompleteQuiz(grade);
        }

        void OnGUI()
        {
            if (!visible)
                return;

            // Feedback pause between questions.
            if (feedbackFor >= 0 && Time.unscaledTime >= feedbackUntil)
                AdvanceOrFinish();
            if (!visible)
                return;

            float w = 560f, h = 360f;
            float x = (Screen.width - w) * 0.5f, y = (Screen.height - h) * 0.5f;

            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(x, y, w, h), $"FST ENGINEERING QUIZ - Question {current + 1}/5", "window");
            var q = Bank[picked[current]];

            var qStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, fontStyle = FontStyle.Bold };
            GUILayout.Space(6);
            GUILayout.Label(q.Text, qStyle);
            GUILayout.Space(10);

            for (int i = 0; i < q.Options.Length; i++)
            {
                if (i == hiddenOption)
                {
                    GUI.enabled = false;
                    GUILayout.Button($"~~ {q.Options[i]} ~~  (struck out by Z.X.)", GUILayout.Height(38));
                    GUI.enabled = true;
                    continue;
                }

                if (feedbackFor >= 0)
                {
                    var prev = GUI.backgroundColor;
                    if (i == q.Correct)
                        GUI.backgroundColor = Color.green;
                    else if (i == feedbackFor)
                        GUI.backgroundColor = Color.red;
                    GUI.enabled = false;
                    GUILayout.Button(q.Options[i], GUILayout.Height(38));
                    GUI.enabled = true;
                    GUI.backgroundColor = prev;
                }
                else if (GUILayout.Button($"{i + 1})  {q.Options[i]}", GUILayout.Height(38)))
                {
                    Answer(i);
                }
            }

            GUILayout.Space(8);
            if (feedbackFor >= 0)
            {
                var fb = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = feedbackCorrect ? Color.green : new Color(1f, 0.4f, 0.4f) }
                };
                GUILayout.Label(feedbackCorrect ? "Correct." : "Wrong.", fb);
            }
            else
            {
                GUILayout.Label($"Score so far: {correctCount}   |   3/5 to pass   |   5/5 = Grade A = Estado de Aco tonight   |   keys 1-4");
            }
            GUILayout.EndArea();
        }
    }
}

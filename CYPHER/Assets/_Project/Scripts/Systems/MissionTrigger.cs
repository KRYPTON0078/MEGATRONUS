using UnityEngine;
using Cypher.UI;

namespace Cypher.Systems
{
    public enum MissionTriggerKind { Enroll, Study, Quiz }

    /// <summary>
    /// Day-mission trigger zone. Registers itself as the objective marker while
    /// its step is active; handles the enroll dialogue, the library study
    /// interaction, and opening the quiz.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MissionTrigger : MonoBehaviour
    {
        [SerializeField] MissionTriggerKind kind;

        bool playerInside;
        bool dialogueOpen;
        int dialogueLine;
        float studyHold;

        static readonly string[] EnrollDialogue =
        {
            "Admissions officer: Name and faculty?",
            "Krypton: Krypton. FST - Engineering.",
            "Admissions officer: ...Krypton. Huh. We had another one with that surname. Years ago. Withdrew.",
            "Krypton: He didn't withdraw.",
            "Admissions officer: ...The quiz filters out half of every intake, kid. Don't make me file two of these.",
            "Krypton: Then I'll be the other half. Where do I study?",
            "Admissions officer: Central Library, north axis. Enrolled. And Krypton - be indoors by 22:00. The curfew isn't a suggestion.",
        };

        public void SetKind(MissionTriggerKind k) => kind = k;

        Ch1Step MyStep => kind switch
        {
            MissionTriggerKind.Enroll => Ch1Step.Enroll,
            MissionTriggerKind.Study => Ch1Step.Study,
            _ => Ch1Step.Quiz
        };

        bool IsActiveStep => MissionManager.Instance != null && MissionManager.Instance.Step == MyStep;

        void Update()
        {
            if (!IsActiveStep)
                return;

            MissionManager.Instance.SetTarget(transform.position);

            if (!playerInside)
                return;

            switch (kind)
            {
                case MissionTriggerKind.Enroll:
                    if (!dialogueOpen)
                    {
                        dialogueOpen = true;
                        dialogueLine = 0;
                    }
                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        dialogueLine++;
                        if (dialogueLine >= EnrollDialogue.Length)
                        {
                            dialogueOpen = false;
                            MissionManager.Instance.ShowBanner("ENROLLED - FST ENGINEERING",
                                "Now study for the quiz at the Central Library.", 4f, new Color(0.3f, 1f, 1f));
                            MissionManager.Instance.SetStep(Ch1Step.Study);
                        }
                    }
                    break;

                case MissionTriggerKind.Study:
                    if (Input.GetKey(KeyCode.E))
                    {
                        studyHold += Time.deltaTime;
                        if (studyHold >= 2.5f)
                        {
                            MissionManager.Instance.MarkStudied();
                            MissionManager.Instance.ShowBanner("STUDIED: ENGINEERING FUNDAMENTALS",
                                "Quiz hint unlocked - one wrong option will be crossed out per question. Head to FST (E11).",
                                5f, new Color(0.6f, 0.85f, 1f));
                            MissionManager.Instance.SetStep(Ch1Step.Quiz);
                        }
                    }
                    else
                    {
                        studyHold = 0f;
                    }
                    break;

                case MissionTriggerKind.Quiz:
                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        var quiz = FindAnyObjectByType<QuizUI>();
                        if (quiz != null)
                            quiz.Open();
                    }
                    break;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Cypher.Player.KryptonController>() != null)
                playerInside = true;
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<Cypher.Player.KryptonController>() != null)
            {
                playerInside = false;
                dialogueOpen = false;
                studyHold = 0f;
            }
        }

        void OnGUI()
        {
            if (!IsActiveStep || !playerInside)
                return;

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            if (kind == MissionTriggerKind.Enroll && dialogueOpen && dialogueLine < EnrollDialogue.Length)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(Screen.width * 0.5f - 360f, Screen.height - 150f, 720f, 96f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(Screen.width * 0.5f - 340f, Screen.height - 142f, 680f, 60f), EnrollDialogue[dialogueLine], style);
                GUI.Label(new Rect(Screen.width * 0.5f - 340f, Screen.height - 84f, 680f, 24f), "[E] continue", style);
            }
            else if (kind == MissionTriggerKind.Study)
            {
                string label = studyHold > 0f
                    ? $"Studying... {Mathf.Clamp01(studyHold / 2.5f) * 100f:0}%"
                    : "[Hold E] Study engineering fundamentals";
                GUI.Label(new Rect(Screen.width * 0.5f - 200f, Screen.height - 120f, 400f, 30f), label, style);
            }
            else if (kind == MissionTriggerKind.Quiz)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 200f, Screen.height - 120f, 400f, 30f), "[E] Sit the FST engineering quiz", style);
            }
        }
    }
}

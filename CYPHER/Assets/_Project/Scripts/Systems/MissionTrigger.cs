using UnityEngine;
using Cypher.Story;
using Cypher.UI;
using Cypher.InputSys;

namespace Cypher.Systems
{
    public enum MissionTriggerKind { Enroll, Study, Quiz }

    /// <summary>
    /// Day-mission trigger zone. N6 enroll auto-starts registration inside the office;
    /// Library quiz opens the UM Moodle course picker on [E] (auto-opens once on enter).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MissionTrigger : MonoBehaviour
    {
        [SerializeField] MissionTriggerKind kind;
        [SerializeField] int chapter = 1;

        bool playerInside;
        bool enrollStarted;
        bool quizAutoOpened;

        public void SetKind(MissionTriggerKind k) => kind = k;
        public void SetChapter(int ch) => chapter = ch;

        bool IsActiveStep
        {
            get
            {
                var mm = MissionManager.Instance;
                if (mm == null || mm.Chapter != chapter) return false;
                return kind switch
                {
                    MissionTriggerKind.Enroll => mm.Step == Ch1Step.Enroll,
                    MissionTriggerKind.Quiz => mm.Step == Ch1Step.Study || mm.Step == Ch1Step.Quiz,
                    _ => false,
                };
            }
        }

        void Update()
        {
            if (!IsActiveStep)
                return;

            var mm = MissionManager.Instance;
            mm.SetTarget(transform.position);

            if (!playerInside)
                return;

            switch (kind)
            {
                case MissionTriggerKind.Enroll:
                    if (!enrollStarted)
                    {
                        enrollStarted = true;
                        // Immediate registration at the N6 desk / Library loan desk.
                        DialogueDirector.Say(mm.Chapter == 2 ? "lib" : "enroll", OnEnrolled);
                    }
                    break;

                case MissionTriggerKind.Quiz:
                    if (mm.Step == Ch1Step.Study)
                        mm.SetStep(Ch1Step.Quiz);
                    if (!quizAutoOpened)
                    {
                        quizAutoOpened = true;
                        FindAnyObjectByType<QuizUI>()?.Open();
                    }
                    else if (GameInput.InteractDown)
                        FindAnyObjectByType<QuizUI>()?.Open();
                    break;
            }
        }

        static void OnEnrolled()
        {
            var mm = MissionManager.Instance;
            if (mm == null || mm.Step != Ch1Step.Enroll)
                return;
            if (mm.Chapter == 2)
                mm.ShowBanner("LOAN RECORD: VOLUME ZERO", "Three years overdue. Study room 3-17 locks at dusk.",
                    4f, new Color(0.3f, 1f, 1f));
            else
                mm.ShowBanner("ENROLLED", "Student number recycled. Head to the Library (E2) for your Moodle quiz.",
                    4f, new Color(0.3f, 1f, 1f));
            mm.SetStep(Ch1Step.Study);
            mm.Invoke(nameof(MissionManager.StartStudyCall), 2.5f);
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
                quizAutoOpened = false;
            }
        }

        void OnGUI()
        {
            if (!IsActiveStep || !playerInside || kind != MissionTriggerKind.Quiz)
                return;
            var quiz = FindAnyObjectByType<QuizUI>();
            if (quiz != null && quiz.IsOpen)
                return;

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.4f, 1f, 1f) }
            };
            GUI.Label(new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.62f, 500f, 30f),
                MissionManager.Instance.QuizPrompt, style);
        }
    }
}

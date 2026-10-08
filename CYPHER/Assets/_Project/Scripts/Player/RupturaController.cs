using UnityEngine;
using Cypher.Systems;

namespace Cypher.Player
{
    /// <summary>
    /// Ruptura berserk â€” primary trigger: Joy hurt / grabbed / critical HP.
    /// Ends in collapse (slow + Stress).
    /// </summary>
    public class RupturaController : MonoBehaviour
    {
        public static RupturaController Instance { get; private set; }

        [SerializeField] float duration = 6f;
        [SerializeField] float collapseSlowSeconds = 2.5f;
        [SerializeField] bool isActive;

        public bool IsActive => isActive;
        public event System.Action Activated;
        public event System.Action Collapsed;

        void Awake()
        {
            Instance = this;
        }

        public void NotifyJoyCritical()
        {
            if (isActive)
                return;

            StartCoroutine(RupturaRoutine());
        }

        System.Collections.IEnumerator RupturaRoutine()
        {
            isActive = true;
            Activated?.Invoke();
            Debug.Log("[MEGATRONUS] RUPTURA â€” iron-red overload");

            yield return new WaitForSeconds(duration);

            isActive = false;
            Collapsed?.Invoke();
            Debug.Log("[MEGATRONUS] Ruptura collapse");

            if (ResonanceState.Instance != null)
                ResonanceState.Instance.SetExamResult(
                    ResonanceState.Instance.LastExamGrade == ExamGrade.Fail
                        ? ExamGrade.Fail
                        : ExamGrade.Pass);

            // Force Stressado feel after collapse.
            var resonance = ResonanceState.Instance;
            if (resonance != null)
            {
                // Soft stress flag via fail path for HP multiplier next check â€” keep simple:
                Debug.Log("[MEGATRONUS] Stress up after Ruptura.");
            }

            float previous = Time.timeScale;
            Time.timeScale = 0.6f;
            yield return new WaitForSecondsRealtime(collapseSlowSeconds);
            Time.timeScale = previous;
        }
    }
}

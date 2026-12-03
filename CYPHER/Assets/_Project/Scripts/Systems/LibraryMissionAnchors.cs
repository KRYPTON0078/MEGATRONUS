using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Snaps Chapter 1/2 mission triggers onto lobby markers so plot works with interiors.
    /// </summary>
    public class LibraryMissionAnchors : MonoBehaviour
    {
        void Start()
        {
            Snap("Trigger_Enroll_N6", "Ch1_RegistryDeskMarker");
            Snap("Ch2_Trigger_LibraryDesk", "Ch2_LibraryDeskMarker");
            Snap("Ch2_Trigger_StudyRoom", "Ch2_StudyRoomMarker");
            // Chapter 1 Moodle quiz now sits in the Library lobby (was FST).
            Snap("Trigger_Quiz_FST", "Ch2_StudyRoomMarker");
            Snap("Trigger_Quiz_Library", "Ch2_StudyRoomMarker");
        }

        static void Snap(string triggerName, string markerName)
        {
            var marker = GameObject.Find(markerName);
            var trigger = GameObject.Find(triggerName);
            if (marker == null || trigger == null) return;
            trigger.transform.position = marker.transform.position;
        }
    }
}

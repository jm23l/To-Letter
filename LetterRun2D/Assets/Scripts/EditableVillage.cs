using UnityEngine;
using UnityEngine.SceneManagement;

namespace LetterRun2D
{
    public sealed class EditableVillage : MonoBehaviour
    {
        public Transform[] mailboxes = new Transform[4];

        public static EditableVillage InScene(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var village = root.GetComponentInChildren<EditableVillage>(true);
                if (village != null) return village;
            }
            return null;
        }
    }
}

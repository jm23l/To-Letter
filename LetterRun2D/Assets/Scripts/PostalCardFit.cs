using UnityEngine;
namespace LetterRun2D
{
    public sealed class PostalCardFit:MonoBehaviour
    {
        void LateUpdate(){var available=((RectTransform)transform.parent).rect.size;transform.localScale=Vector3.one*Mathf.Clamp(Mathf.Min((available.x-24)/420,(available.y-24)/670),.1f,1);}
    }
}

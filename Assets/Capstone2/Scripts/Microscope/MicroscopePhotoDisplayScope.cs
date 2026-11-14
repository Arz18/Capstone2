using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    /// <summary>Applies photo-only exposure without changing camera post-processing or scene lighting.</summary>
    [DisallowMultipleComponent]
    public sealed class MicroscopePhotoDisplayScope : MonoBehaviour
    {
        public RawImage image;
        public Material photoMaterial;

        private void OnEnable()
        {
            if (image != null && photoMaterial != null) image.material = photoMaterial;
        }

    }
}

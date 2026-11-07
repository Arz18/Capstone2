using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    public sealed class MicroscopeImageViewer : MonoBehaviour
    {
        public RawImage image;
        public AspectRatioFitter aspect;
        public Text status;
        public Text details;
        public bool HasImage => image != null && image.enabled && image.texture != null;
        private Texture2D ownedTexture;

        public void Show(SampleData sample)
        {
            if (image != null) image.texture = null;
            // Se libera únicamente la imagen cargada por este visor; nunca un asset asignado por otro sistema.
            if (ownedTexture != null) { Resources.UnloadAsset(ownedTexture); ownedTexture = null; }
            var texture = sample != null ? sample.microscopyImage : null;
            if (texture == null && sample != null && !string.IsNullOrWhiteSpace(sample.imageResourcePath))
            {
                ownedTexture = Resources.Load<Texture2D>(sample.imageResourcePath);
                texture = ownedTexture;
            }
            if (image != null) { image.texture = texture; image.enabled = texture != null; }
            if (aspect != null && texture != null && texture.height > 0)
                aspect.aspectRatio = ownedTexture != null && sample.originalImageAspectRatio > 0
                    ? sample.originalImageAspectRatio : (float)texture.width / texture.height;
            if (status != null) status.text = texture != null
                ? sample.id
                : "Imagen microscópica pendiente de incorporar";
            if (details != null) details.text = sample == null ? "" : FormatDetails(sample);
        }
        public static string FormatDetails(SampleData sample)
        {
            return "PARTÍCULAS EN LA MUESTRA\n" + sample.sampleParticles
                + "\n\nFECHA DE LA MUESTRA\n" + sample.sampleDate
                + "\n\nEFECTOS EN LA SALUD\n" + sample.documentedHealthEffects;
        }
        public void Clear() => Show(null);
        private void OnDestroy() { if (ownedTexture != null) Resources.UnloadAsset(ownedTexture); }
    }
}

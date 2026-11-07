using UnityEngine;

namespace Capstone2
{
    [CreateAssetMenu(menuName = "Capstone 2/Muestra", fileName = "Sample")]
    public sealed class SampleData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string sampleParticles;
        public string sampleDate;
        [TextArea] public string listEntry;
        public string category;
        [TextArea] public string description;
        public string scientificSource;
        public Texture2D microscopyImage;
        [Tooltip("Ruta dentro de Resources, sin extensión. Permite cargar solo la imagen seleccionada.")]
        public string imageResourcePath;
        public float originalImageAspectRatio;
        public bool HasImageSource => microscopyImage != null || !string.IsNullOrWhiteSpace(imageResourcePath);
        public GameObject particleModel;
        public bool modelCorrespondenceVerified;
        [TextArea] public string environmentalInformation;
        [TextArea] public string documentedHealthEffects;
        public string validationStatus = "Identificación y procedencia pendientes de validar";
        public string credits;
        public string updatedDate;
        public string originalImageFile;
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Capstone2
{
    // Vive fuera de los módulos: un botón que oculta su panel no corta el sonido.
    public sealed class InteractionAudio : MonoBehaviour
    {
        private static InteractionAudio instance;
        private AudioSource source;
        private AudioClip buttonPress;
        private AudioClip modelChange;
        private AudioClip arSelection;
        private float nextButtonScan;
        private int lastButtonFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap() => EnsureInstance();

        private static InteractionAudio EnsureInstance()
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<InteractionAudio>();
                if (instance == null) instance = new GameObject("Sonidos de interacción").AddComponent<InteractionAudio>();
            }
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 0.24f;
            source.priority = 100;
            source.dopplerLevel = 0f;
            buttonPress = Resources.Load<AudioClip>("Audio/ButtonPress");
            modelChange = Resources.Load<AudioClip>("Audio/ModelChange");
            arSelection = Resources.Load<AudioClip>("Audio/ARSelection");
            AttachButtonSounds();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachButtonSounds();

        private void Update()
        {
            // Incluye paneles inicialmente inactivos y botones creados más adelante.
            if (Time.unscaledTime >= nextButtonScan) AttachButtonSounds();
        }

        private void AttachButtonSounds()
        {
            nextButtonScan = Time.unscaledTime + 1f;
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (button.GetComponent<ButtonPressAudio>() == null) button.gameObject.AddComponent<ButtonPressAudio>();
        }

        public static void PlayButton()
        {
            if (!Application.isPlaying) return;
            var audio = EnsureInstance();
            if (audio.lastButtonFrame == Time.frameCount) return;
            audio.lastButtonFrame = Time.frameCount;
            audio.Play(audio.buttonPress, 0.65f);
        }

        public static void PlayModelChange()
        {
            if (!Application.isPlaying) return;
            var audio = EnsureInstance();
            audio.Play(audio.modelChange, 0.8f);
        }

        public static void PlayARSelection()
        {
            if (!Application.isPlaying) return;
            var audio = EnsureInstance();
            audio.Play(audio.arSelection, 0.75f);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null && source != null) source.PlayOneShot(clip, volume);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }
    }
}

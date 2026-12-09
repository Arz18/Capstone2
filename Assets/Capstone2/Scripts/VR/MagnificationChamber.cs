using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Capstone2
{
    // Cámara de magnificación: presenta una partícula ampliada sobre el pedestal central,
    // la hace agarrable y reproduce el efecto de "aumento" cada vez que se carga una nueva.
    public sealed class MagnificationChamber : MonoBehaviour
    {
        [Header("Presentación")]
        public Transform turntable;
        public float turntableSpeed = 12f;
        public float growDuration = 1.1f;
        [Tooltip("Grosor mínimo del collider de agarre, para partículas muy planas como las hifas.")]
        public float minGrabThickness = 0.15f;

        [Header("Efectos")]
        public Transform[] hologramRings;
        public float ringSpeed = 22f;
        public Light focusLight;
        public float flashIntensity = 18f;
        public ParticleSystem materializeBurst;
        public Renderer beam;
        public Color beamIdle = new Color(0.35f, 0.75f, 1f, 0.08f);
        public Color beamFlash = new Color(0.55f, 0.9f, 1f, 0.55f);

        [Header("Inicio")]
        [Tooltip("Carga la primera partícula al iniciar para que la cámara nunca esté vacía.")]
        public bool showFirstOnStart = true;

        private float baseIntensity;
        private bool held;
        private Coroutine materializing;
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public bool IsHeld => held;

        private void Awake()
        {
            if (focusLight != null) baseIntensity = focusLight.intensity;
            block = new MaterialPropertyBlock();
            SetBeam(beamIdle);
        }

        private void Start()
        {
            if (!showFirstOnStart) return;
            var viewer = GetComponent<ParticleModelViewer>();
            if (viewer != null && !viewer.HasModel) viewer.Open();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (turntable != null && !held) turntable.Rotate(0f, turntableSpeed * dt, 0f, Space.World);
            if (hologramRings == null) return;
            for (int i = 0; i < hologramRings.Length; i++)
                if (hologramRings[i] != null) hologramRings[i].Rotate(0f, (i % 2 == 0 ? 1f : -1.4f) * ringSpeed * dt, 0f, Space.Self);
        }

        // Envuelve el modelo ya escalado y centrado en un "asa" agarrable y lo materializa.
        public GameObject Present(GameObject model, bool preserveOrientation = false)
        {
            if (model == null) return null;
            var parent = model.transform.parent;
            var handle = new GameObject("Partícula ampliada");
            handle.transform.SetParent(parent, false);
            handle.transform.localPosition = Vector3.zero;
            handle.transform.localRotation = Quaternion.identity;
            model.transform.SetParent(handle.transform, true);
            if (!preserveOrientation) StandUpIfFlat(handle.transform, model);

            var collider = handle.AddComponent<BoxCollider>();
            FitCollider(handle.transform, model, collider);

            var body = handle.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var grab = handle.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;
            grab.useDynamicAttach = true;
            grab.retainTransformParent = true;
            grab.farAttachMode = InteractableFarAttachMode.Far;
            grab.interactionLayers = InteractionLayerMask.GetMask("Default");

            var back = handle.AddComponent<ParticleGrabReturn>();
            back.chamber = this;

            if (materializing != null) StopCoroutine(materializing);
            materializing = StartCoroutine(Materialize(handle.transform));
            return handle;
        }

        internal void SetHeld(bool value) => held = value;

        // Las partículas planas que llegan "acostadas" se ponen de pie para verlas de frente a la altura de los ojos.
        private void StandUpIfFlat(Transform handle, GameObject model)
        {
            var b = LocalBounds(handle, model);
            if (b.size == Vector3.zero) return;
            float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (b.size.y > 0.35f * largest || b.size.y > Mathf.Min(b.size.x, b.size.z)) return;
            var center = handle.TransformPoint(b.center);
            model.transform.RotateAround(center, handle.right, 90f);
        }

        private static Bounds LocalBounds(Transform handle, GameObject model)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = handle.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(local, Vector3.zero); any = true; }
                    else b.Encapsulate(local);
                }
            }
            return b;
        }

        private void FitCollider(Transform handle, GameObject model, BoxCollider box)
        {
            var b = LocalBounds(handle, model);
            if (b.size == Vector3.zero) { box.size = Vector3.one * 0.3f; return; }
            var size = b.size;
            size.x = Mathf.Max(size.x, minGrabThickness);
            size.y = Mathf.Max(size.y, minGrabThickness);
            size.z = Mathf.Max(size.z, minGrabThickness);
            box.center = b.center;
            box.size = size;
        }

        private IEnumerator Materialize(Transform handle)
        {
            if (materializeBurst != null) { materializeBurst.Clear(); materializeBurst.Play(); }
            const float start = 0.02f;
            float t = 0f;
            handle.localScale = Vector3.one * start;
            while (t < growDuration)
            {
                if (handle == null) break;
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / growDuration);
                float eased = 1f - Mathf.Pow(1f - k, 3f);
                handle.localScale = Vector3.one * Mathf.Lerp(start, 1f, eased);
                if (focusLight != null) focusLight.intensity = Mathf.Lerp(flashIntensity, baseIntensity, k);
                SetBeam(Color.Lerp(beamFlash, beamIdle, k));
                yield return null;
            }
            if (handle != null) handle.localScale = Vector3.one;
            if (focusLight != null) focusLight.intensity = baseIntensity;
            SetBeam(beamIdle);
            materializing = null;
        }

        private void SetBeam(Color color)
        {
            if (beam == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            beam.GetPropertyBlock(block);
            block.SetColor(BaseColor, color);
            beam.SetPropertyBlock(block);
        }
    }
}

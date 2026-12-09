using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Capstone2
{
    // La selección flotante y el agarre se registran por separado: elegir una partícula
    // la presenta primero, y un segundo agarre permite examinarla con las manos.
    public sealed class MixedRealityParticle : MonoBehaviour
    {
        public ParticleModelEntry Entry { get; private set; }
        public XRSimpleInteractable Selector { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public bool IsPresented { get; private set; }
        public bool IsHeld => Grab != null && Grab.isSelected;

        private MixedRealityExperience owner;
        private BoxCollider grabCollider;
        private GameObject selectorObject;
        private Transform label;
        private Text labelText;
        private Vector3 motionCenter;
        private Vector3 motionForward;
        private Vector3 motionRight;
        private Vector3 floatingPosition;
        private Vector3 driftTarget;
        private Vector3 driftVelocity;
        private Vector3 spinAxis;
        private Vector3 targetSpinAxis;
        private float spinMultiplier;
        private float directionTimeLeft;
        private float baseScale;
        private float transitionTime;
        private Vector3 transitionFrom;
        private Quaternion rotationFrom;
        private Vector3 focusPosition;
        private Quaternion focusRotation;
        private bool returning;
        private bool shuttingDown;
        private bool keepHorizontalOrientation;

        public void Initialize(MixedRealityExperience experience, ParticleModelEntry entry, Vector3 center,
            Vector3 forward, float angle, float height, float phase)
        {
            owner = experience;
            Entry = entry;
            // El ácaro conserva su postura natural; el catálogo puede solicitarla
            // también para otras partículas, como el agregado plano del Sahara.
            keepHorizontalOrientation = entry.keepHorizontalInAR || entry.prefab.name == "base_basic_pbr";
            motionCenter = center;
            motionForward = forward;
            motionRight = Vector3.Cross(Vector3.up, forward).normalized;
            float initialAngle = (angle + Random.Range(-9f, 9f)) * Mathf.Deg2Rad;
            float initialRadius = owner.orbitRadius * Random.Range(0.87f, 1.12f);
            floatingPosition = center + (motionForward * Mathf.Cos(initialAngle) + motionRight * Mathf.Sin(initialAngle)) * initialRadius
                + Vector3.up * (height + Random.Range(-0.07f, 0.07f));
            spinAxis = keepHorizontalOrientation ? Vector3.up : Random.onUnitSphere;
            targetSpinAxis = spinAxis;
            spinMultiplier = Random.Range(0.55f, 1.2f);
            ChooseDriftTarget();

            var model = Instantiate(entry.prefab, transform);
            model.name = entry.displayName;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = keepHorizontalOrientation
                ? entry.prefab.transform.localRotation : Quaternion.identity;
            model.transform.localRotation *= Quaternion.Euler(entry.arModelEulerAngles);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.useGravity = false;
                body.detectCollisions = false;
            }
            foreach (var interactable in model.GetComponentsInChildren<XRBaseInteractable>(true)) interactable.enabled = false;
            foreach (var spin in model.GetComponentsInChildren<SimpleSpin>(true)) spin.enabled = false;

            Bounds bounds = LocalBounds(model);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest > 0.0001f) model.transform.localScale *= owner.floatingSize / largest;
            bounds = LocalBounds(model);
            model.transform.localPosition -= bounds.center;
            if (!keepHorizontalOrientation && bounds.size.y < Mathf.Min(bounds.size.x, bounds.size.z)
                && bounds.size.y < owner.floatingSize * 0.35f)
            {
                model.transform.Rotate(90f, 0f, 0f, Space.Self);
                bounds = LocalBounds(model);
                model.transform.localPosition -= bounds.center;
            }
            bounds = LocalBounds(model);

            var bodyRoot = gameObject.AddComponent<Rigidbody>();
            bodyRoot.isKinematic = true;
            bodyRoot.useGravity = false;
            grabCollider = gameObject.AddComponent<BoxCollider>();
            grabCollider.center = bounds.center;
            grabCollider.size = new Vector3(Mathf.Max(bounds.size.x, 0.22f), Mathf.Max(bounds.size.y, 0.22f), Mathf.Max(bounds.size.z, 0.16f));
            grabCollider.enabled = false;
            Grab = gameObject.AddComponent<XRGrabInteractable>();
            Grab.enabled = false;
            Grab.colliders.Clear();
            Grab.colliders.Add(grabCollider);
            Grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            Grab.throwOnDetach = false;
            Grab.useDynamicAttach = true;
            Grab.retainTransformParent = true;
            Grab.farAttachMode = InteractableFarAttachMode.Far;
            Grab.interactionLayers = InteractionLayerMask.GetMask("Default");
            Grab.selectEntered.AddListener(OnGrabbed);
            Grab.selectExited.AddListener(OnReleased);

            selectorObject = new GameObject("Seleccionar partícula");
            selectorObject.transform.SetParent(transform, false);
            var selectCollider = selectorObject.AddComponent<BoxCollider>();
            selectCollider.center = grabCollider.center;
            selectCollider.size = grabCollider.size;
            Selector = selectorObject.AddComponent<XRSimpleInteractable>();
            Selector.colliders.Clear();
            Selector.colliders.Add(selectCollider);
            Selector.interactionLayers = InteractionLayerMask.GetMask("Default");
            Selector.selectEntered.AddListener(OnSelected);
            CreateLabel();

            baseScale = 1f;
            transform.position = floatingPosition;
            transform.rotation = keepHorizontalOrientation
                ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) : Random.rotation;
        }

        public void Select()
        {
            if (owner != null) owner.SelectParticle(this);
        }

        private void OnSelected(SelectEnterEventArgs args) => Select();

        internal void Present(Vector3 position, Quaternion rotation)
        {
            IsPresented = true;
            returning = false;
            focusPosition = position;
            focusRotation = rotation;
            BeginTransition();
            // El manager cancela la selección del objetivo al desregistrarlo.
            // Así el gatillo que lo eligió no arrastra el modelo desde su órbita.
            Selector.enabled = false;
            selectorObject.SetActive(false);
            if (label != null) label.gameObject.SetActive(false);
        }

        internal void ReturnToOrbit()
        {
            if (!IsPresented) return;
            returning = true;
            IsPresented = false;
            CancelGrab();
            Grab.enabled = false;
            grabCollider.enabled = false;
            BeginTransition();
            if (keepHorizontalOrientation) focusRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        internal void Shutdown()
        {
            shuttingDown = true;
            CancelGrab();
            if (Selector != null) Selector.enabled = false;
            if (Grab != null) Grab.enabled = false;
        }

        private void CancelGrab()
        {
            if (Grab != null && Grab.interactionManager != null && Grab.isSelected)
                Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)Grab);
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            transitionTime = owner.approachDuration;
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            if (shuttingDown || !IsPresented || Grab.isSelected) return;
            // XRI restituye el padre al soltar; el siguiente LateUpdate inicia el retorno.
            BeginTransition();
        }

        private void BeginTransition()
        {
            transitionFrom = transform.position;
            rotationFrom = transform.rotation;
            baseScale = transform.localScale.x;
            transitionTime = 0f;
        }

        private void LateUpdate()
        {
            if (owner == null || shuttingDown || !owner.IsActive) return;
            float dt = Time.deltaTime;
            if (IsHeld) return;
            bool hovered = Selector != null && Selector.enabled && Selector.isHovered;
            if (!hovered && !IsPresented && !returning) AdvanceDrift(dt);

            if (IsPresented)
            {
                transitionTime += dt;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionTime / Mathf.Max(0.1f, owner.approachDuration)));
                transform.position = Vector3.Lerp(transitionFrom, focusPosition, t);
                focusRotation *= Quaternion.Euler(0f, owner.inspectionSpinSpeed * dt, 0f);
                transform.rotation = Quaternion.Slerp(rotationFrom, focusRotation, t);
                transform.localScale = Vector3.one * Mathf.Lerp(baseScale, owner.inspectionSize / owner.floatingSize, t);
                if (t >= 1f && !Grab.enabled)
                {
                    grabCollider.enabled = true;
                    Grab.enabled = true;
                }
            }
            else if (returning)
            {
                transitionTime += dt;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionTime / Mathf.Max(0.1f, owner.approachDuration)));
                transform.position = Vector3.Lerp(transitionFrom, floatingPosition, t);
                transform.localScale = Vector3.one * Mathf.Lerp(baseScale, 1f, t);
                if (keepHorizontalOrientation) transform.rotation = Quaternion.Slerp(rotationFrom, focusRotation, t);
                if (t >= 1f)
                {
                    returning = false;
                    selectorObject.SetActive(true);
                    Selector.enabled = true;
                    if (label != null) label.gameObject.SetActive(true);
                }
            }
            else if (!hovered)
            {
                transform.position = floatingPosition;
                spinAxis = Vector3.Slerp(spinAxis, targetSpinAxis, dt * 0.2f).normalized;
                transform.Rotate(spinAxis, owner.floatingSpinSpeed * spinMultiplier * dt, Space.World);
            }

            if (label != null && label.gameObject.activeSelf && owner.playerCamera != null)
            {
                // El nombre no hereda el giro del modelo.
                label.position = transform.position + Vector3.down * (owner.floatingSize * 0.6f + 0.06f);
                label.rotation = Quaternion.LookRotation(label.position - owner.playerCamera.transform.position);
                labelText.text = Entry.displayName + (hovered ? "\nSeleccionar" : "");
            }
        }

        private void AdvanceDrift(float dt)
        {
            // Cada partícula cambia de rumbo a su propio ritmo. El suavizado conserva
            // una velocidad baja, y el volumen acotado evita atravesar al usuario.
            directionTimeLeft -= dt;
            if (directionTimeLeft <= 0f || (floatingPosition - driftTarget).sqrMagnitude < 0.008f)
                ChooseDriftTarget();
            Vector3 separation = Vector3.zero;
            float spacing = Mathf.Max(0.36f, owner.floatingSize * 1.35f);
            foreach (var other in owner.Particles)
            {
                if (other == null || other == this || other.Entry == null || other.IsPresented) continue;
                Vector3 offset = floatingPosition - other.transform.position;
                float distance = offset.magnitude;
                if (distance > 0.001f && distance < spacing)
                    separation += offset / distance * (spacing - distance);
            }
            floatingPosition = Vector3.SmoothDamp(floatingPosition, driftTarget + separation,
                ref driftVelocity, 2.5f, Mathf.Max(0f, owner.orbitSpeed) * 0.04f, dt);
            Vector3 radial = Vector3.ProjectOnPlane(floatingPosition - motionCenter, Vector3.up);
            float radius = radial.magnitude;
            if (radius > 0.001f)
            {
                float limited = Mathf.Clamp(radius, InnerRadius(), OuterRadius());
                floatingPosition += radial * (limited / radius - 1f);
            }
            floatingPosition.y = Mathf.Clamp(floatingPosition.y, motionCenter.y - 0.42f, motionCenter.y + 0.38f);
        }

        private float InnerRadius() => Mathf.Max(0.8f, owner.orbitRadius * 0.72f);
        private float OuterRadius() => Mathf.Max(InnerRadius() + 0.2f, owner.orbitRadius * 1.2f);

        private void ChooseDriftTarget()
        {
            Vector3 radial = floatingPosition - motionCenter;
            float angle = Mathf.Atan2(Vector3.Dot(radial, motionRight), Vector3.Dot(radial, motionForward));
            float bestClearance = -1f;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                // Rumbo local aleatorio: también puede retroceder, acercarse o alejarse.
                // Limitar el cambio angular evita rutas que corten por el centro.
                float heading = angle + Random.Range(-65f, 65f) * Mathf.Deg2Rad;
                Vector3 candidate = motionCenter
                    + (motionForward * Mathf.Cos(heading) + motionRight * Mathf.Sin(heading)) * Random.Range(InnerRadius(), OuterRadius())
                    + Vector3.up * Random.Range(-0.38f, 0.34f);
                float clearance = float.MaxValue;
                foreach (var other in owner.Particles)
                {
                    if (other == null || other == this || other.Entry == null || other.IsPresented) continue;
                    clearance = Mathf.Min(clearance, (candidate - other.transform.position).sqrMagnitude);
                }
                if (clearance > bestClearance) { bestClearance = clearance; driftTarget = candidate; }
            }
            directionTimeLeft = Random.Range(6f, 13f);
            targetSpinAxis = keepHorizontalOrientation ? Vector3.up : Random.onUnitSphere;
        }

        private Bounds LocalBounds(GameObject model)
        {
            bool found = false;
            var result = new Bounds(Vector3.zero, Vector3.one * 0.2f);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var b = renderer.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var world = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1,
                        (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = transform.InverseTransformPoint(world);
                    if (!found) { result = new Bounds(local, Vector3.zero); found = true; }
                    else result.Encapsulate(local);
                }
            }
            return result;
        }

        private void CreateLabel()
        {
            var canvasObject = new GameObject("Nombre de partícula", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = owner.playerCamera;
            label = canvasObject.transform;
            label.localScale = Vector3.one * 0.0012f;
            canvasObject.GetComponent<RectTransform>().sizeDelta = new Vector2(430f, 100f);
            var textObject = new GameObject("Nombre", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(label, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            labelText = textObject.GetComponent<Text>();
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelText.fontSize = 29;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = Color.white;
            labelText.raycastTarget = false;
            var shadow = textObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.01f, 0.03f, 0.08f, 0.95f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }

        private void OnDisable()
        {
            if (Grab != null && !shuttingDown) CancelGrab();
        }
    }
}

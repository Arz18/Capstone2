using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Capstone2
{
    /// <summary>
    /// Coordinates temporary camera post-processing suppression for scientific
    /// photographs and passthrough. The last owner restores the original state.
    /// </summary>
    public static class CameraPostProcessingSuppression
    {
        private sealed class CameraState
        {
            public UniversalAdditionalCameraData data;
            public bool originalPostProcessing;
            public readonly HashSet<int> owners = new HashSet<int>();
        }

        private static readonly Dictionary<Camera, CameraState> cameras = new Dictionary<Camera, CameraState>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            // Also handles entering Play Mode with domain reload disabled.
            foreach (var state in cameras.Values)
                if (state.data != null) state.data.renderPostProcessing = state.originalPostProcessing;
            cameras.Clear();
        }

        public static bool Acquire(Camera camera, Object owner)
        {
            if (camera == null || owner == null) return false;
            if (!cameras.TryGetValue(camera, out var state))
            {
                var data = camera.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) return false;
                state = new CameraState { data = data, originalPostProcessing = data.renderPostProcessing };
                cameras.Add(camera, state);
            }
            state.owners.Add(owner.GetInstanceID());
            if (state.data != null) state.data.renderPostProcessing = false;
            return true;
        }

        public static void Release(Camera camera, Object owner)
        {
            // Destroyed Unity objects still carry the key needed to release a lease.
            if (ReferenceEquals(camera, null) || ReferenceEquals(owner, null)
                || !cameras.TryGetValue(camera, out var state) || !state.owners.Remove(owner.GetInstanceID())) return;
            if (state.owners.Count > 0)
            {
                if (state.data != null) state.data.renderPostProcessing = false;
                return;
            }
            if (state.data != null) state.data.renderPostProcessing = state.originalPostProcessing;
            cameras.Remove(camera);
        }
    }
}

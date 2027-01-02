using System;
using UnityEngine;

namespace OccultNews.SceneGate
{
    /// <summary>Drives a <see cref="SceneGateFlow"/> every frame. Use this from game code to gate progress.</summary>
    public sealed class SceneGateController : MonoBehaviour
    {
        NsdkSceneSource nsdk;

        public SceneGateFlow Flow { get; private set; }
        /// <summary>Set only where NSDK cannot run outside a phone, such as the editor.</summary>
        public SimulatedSceneSource Simulation { get; private set; }

        public static SceneGateController Create(GameObject host, float minCoverage, float holdSeconds)
        {
            var gate = host.AddComponent<SceneGateController>();
            ISceneSource source;
            if (NsdkSceneSource.IsAvailable || IsPhone)
                source = gate.nsdk = new NsdkSceneSource();
            else
                source = gate.Simulation = new SimulatedSceneSource();
            gate.Flow = new SceneGateFlow(source, new SceneDetector(Mathf.Clamp(minCoverage, 0.01f, 1f), holdSeconds));
            return gate;
        }

        static bool IsPhone
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>Runs <paramref name="proceed"/> once the required place has been found.</summary>
        public void Require(SceneRequirement requirement, Action proceed)
        {
            ClearSimulation();
            Flow.Begin(requirement, proceed);
        }

        public void ClearSimulation()
        {
            if (Simulation != null) Simulation.Shown = SceneChannel.None;
        }

        /// <summary>Holds the search still, for example while asking whether to give up.</summary>
        public bool Paused { get; set; }

        public void Cancel() => Flow?.Cancel();

        void Update()
        {
            // A pause in the background should not count as time spent searching.
            if (Paused) return;
            Flow?.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.25f));
        }

        void OnDestroy()
        {
            Flow?.Cancel();
            nsdk?.Dispose();
        }
    }
}

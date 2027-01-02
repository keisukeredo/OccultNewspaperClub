using OccultNews.Application;
using OccultNews.SceneGate;

namespace OccultNews
{
    /// <summary>Lets the use cases drive the Unity scene gate without referencing the controller type.</summary>
    public sealed class SceneGateAdapter : IPlaceGate
    {
        readonly SceneGateController gate;

        public SceneGateAdapter(SceneGateController gate)
        {
            this.gate = gate;
        }

        public SceneGateFlow Flow => gate.Flow;
        public SimulatedSceneSource Simulation => gate.Simulation;
        public bool Paused
        {
            get => gate.Paused;
            set => gate.Paused = value;
        }

        public void ClearSimulation() => gate.ClearSimulation();
        public void Cancel() => gate.Cancel();
    }
}

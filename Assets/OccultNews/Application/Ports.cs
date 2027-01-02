using OccultNews.SceneGate;

namespace OccultNews.Application
{
    /// <summary>Keeps the notebook. The prototype has no disk save, so the store holds it in memory.</summary>
    public interface INotebookStore
    {
        NotebookState Load();
        void Save(NotebookState notebook);
    }

    /// <summary>Starts and stops looking for today's place. AR and the editor stand-in both sit behind this.</summary>
    public interface IPlaceGate
    {
        SceneGateFlow Flow { get; }
        SimulatedSceneSource Simulation { get; }
        bool Paused { get; set; }
        void ClearSimulation();
        void Cancel();
    }

    /// <summary>Turns pointer movement into notebook look. Unity events stay outside this port.</summary>
    public interface ILookInput
    {
        void Drag(float deltaX, float deltaY);
        bool SwipedDown(float deltaX, float deltaY);
        bool SwipedPage(float deltaX, float deltaY, out int direction);
    }
}

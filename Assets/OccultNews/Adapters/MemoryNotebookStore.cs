using OccultNews.Application;

namespace OccultNews.Adapters
{
    /// <summary>Holds the notebook for the current run. There is no disk save yet.</summary>
    public sealed class MemoryNotebookStore : INotebookStore
    {
        NotebookState notebook;

        public NotebookState Load() => notebook ?? (notebook = NotebookState.Fresh());

        public void Save(NotebookState next) => notebook = next ?? NotebookState.Fresh();
    }
}

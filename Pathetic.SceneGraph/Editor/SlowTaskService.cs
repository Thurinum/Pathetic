namespace Pathetic.SceneGraph.Editor;

public sealed class SlowTaskService
{
    private readonly List<SlowTask> _tasks = [];
    private readonly List<SlowTask> _expiredTasks = [];

    public IReadOnlyList<SlowTask> Tasks => _tasks;
    public delegate void SlowTaskResult(SlowTask task, bool cancelled);
    public event SlowTaskResult? TaskFinished;

    public void AddTask(SlowTask task)
    {
        _tasks.Add(task);
    }

    public void UpdateTasks()
    {
        foreach (SlowTask task in _tasks)
        {
            task.Update();
            
            if (task.IsComplete || task.IsCancelled)
            {
                TaskFinished?.Invoke(task, task.IsCancelled);
                _expiredTasks.Add(task);
            }
        }

        foreach (SlowTask task in _expiredTasks)
        {
            _tasks.Remove(task);
        }
        _expiredTasks.Clear();
    }
}

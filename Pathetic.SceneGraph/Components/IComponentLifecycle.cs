namespace Pathetic.SceneGraph.Components;

public interface IComponentLifecycle
{
    void Setup();
    void LateSetup();
    void Update(float deltaTime);
    void LateUpdate(float deltaTime);
    void Cleanup();
}

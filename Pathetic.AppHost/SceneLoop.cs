using System.Diagnostics;
using NeoVeldrid;
using Pathetic.Input;
using Pathetic.Renderer;
using Pathetic.Renderer.Primitives;
using Pathetic.SceneGraph.Components;
using Pathetic.SceneGraph.Scenes;

namespace Pathetic.AppHost;

public sealed class SceneLoop(
    SceneManager sceneService,
    RenderWindow window,
    RenderGraphHost rdg,
    InputSystem input,
    RenderSceneBuilder sceneBuilder)
{
    private long _lastTimestamp;
    private float _deltaTime;
    
    public void Run(Scene scene, Action<Scene, float, InputSnapshot>? drawUi = null)
    {
        window.Initialize();
        rdg.Initialize();

        _lastTimestamp = Stopwatch.GetTimestamp();
        
        while (window.Exists)
        {
            var inputSnapshot = window.PumpEvents();
            
            if (!window.Exists)
                break;
            
            UpdateDeltaTime();

            // attempting to render when not presenting causes NeoVeldrid to spam rebuild swapchain and leak memory
            if (!window.CanRender)
            {
                // when not presenting, poll at an arbitrary rate to avoid wasting cpu cycles
                Thread.Sleep(16);
                continue;
            }

            window.BeginFrame();
            {
                sceneService.FlushSetup(scene);
                input.Update(_deltaTime);
                UpdateComponents(scene);
                LateUpdateComponents(scene);
                sceneBuilder.Apply(scene);
            
                rdg.Render(_deltaTime);

                drawUi?.Invoke(scene, _deltaTime, inputSnapshot);
                
                sceneService.FlushDestroyed(scene);
            }
            window.EndFrame();
        }
        
        if (window.IsHeadless)
            window.SaveHeadlessOutput();

        DestroyComponents(scene);
    }

    private void UpdateDeltaTime()
    {
        _deltaTime = (float)Stopwatch.GetElapsedTime(_lastTimestamp).TotalSeconds;
        _lastTimestamp = Stopwatch.GetTimestamp();
    }
    
    private void UpdateComponents(Scene scene)
    {
        for (int i = 0; i < scene.Objects.Count; i++)
        {
            var obj = scene.Objects[i];
            foreach (Component component in obj.Components)
            {
                if (!component.IsFullySetup)
                    continue;
                
                ((IComponentLifecycle)component).Update(_deltaTime);
            }
        }   
    }
    
    private void LateUpdateComponents(Scene scene)
    {
        for (int i = 0; i < scene.Objects.Count; i++)
        {
            var obj = scene.Objects[i];
            foreach (Component component in obj.Components)
            {
                if (!component.IsFullySetup)
                    continue;
                
                ((IComponentLifecycle)component).LateUpdate(_deltaTime);
            }
        }   
    }

    private void DestroyComponents(Scene scene)
    {
        foreach (var obj in scene.Objects)
        {
            sceneService.DestroyLater(scene, obj);
        }

        sceneService.FlushDestroyed(scene);
    }
}

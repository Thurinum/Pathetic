using System.Diagnostics;
using Pathetic.Input;
using Pathetic.Renderer;
using Pathetic.SceneGraph.Components;

namespace Pathetic.SceneGraph.Scenes;

public sealed class SceneLoop(SceneManager sceneService, RenderWindow window, ImGuiHost gui, RenderGraphHost rdg, InputSystem input)
{
    private long _lastTimestamp;
    private float _deltaTime;
    
    public void Run(Scene scene)
    {
        window.Initialize();
        gui.Initialize();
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
            
                rdg.Render(_deltaTime);
        
                if (!window.IsHeadless)
                {
                    gui.Begin(_deltaTime, inputSnapshot);
                    GUIComponents(scene);
                    gui.End();
                }
                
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

    private void GUIComponents(Scene scene)
    {
        for (int i = 0; i < scene.Objects.Count; i++)
        {
            var obj = scene.Objects[i];
            foreach (Component component in obj.Components)
            {
                if (!component.IsFullySetup)
                    continue;
                
                ((IComponentLifecycle)component).GUI();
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

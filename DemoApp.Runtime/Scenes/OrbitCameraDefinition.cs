using System.Numerics;

namespace DemoApp.Scenes;

public readonly record struct OrbitCameraDefinition(Vector3 Target, float Distance, float AzimuthDegrees = 0, float ElevationDegrees = 0);

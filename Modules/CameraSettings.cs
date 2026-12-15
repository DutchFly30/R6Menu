using SiegeThrowback.Models;

namespace SiegeThrowback.Modules;

public sealed class CameraSettings : ObservableObject
{
    private double _cameraFov = 90.0;
    private double _cameraSensitivity = 1.0;
    private double _cameraSmoothing = 4.0;
    private double _cameraDistance = 2.5;
    private bool _thirdPersonCamera;
    private bool _freeCamera;
    private bool _spectatorCamera;

    public double CameraFov { get => _cameraFov; set => SetField(ref _cameraFov, value); }
    public double CameraSensitivity { get => _cameraSensitivity; set => SetField(ref _cameraSensitivity, value); }
    public double CameraSmoothing { get => _cameraSmoothing; set => SetField(ref _cameraSmoothing, value); }
    public double CameraDistance { get => _cameraDistance; set => SetField(ref _cameraDistance, value); }
    public bool ThirdPersonCamera { get => _thirdPersonCamera; set => SetField(ref _thirdPersonCamera, value); }
    public bool FreeCamera { get => _freeCamera; set => SetField(ref _freeCamera, value); }
    public bool SpectatorCamera { get => _spectatorCamera; set => SetField(ref _spectatorCamera, value); }

    public void ResetToDefaults()
    {
        CameraFov = 90.0;
        CameraSensitivity = 1.0;
        CameraSmoothing = 4.0;
        CameraDistance = 2.5;
        ThirdPersonCamera = false;
        FreeCamera = false;
        SpectatorCamera = false;
    }
}

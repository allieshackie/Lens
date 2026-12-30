using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : MonoBehaviour
{
    [SerializeField] private CinemachineCamera _overShouldCamera;
    [SerializeField] private CinemachineCamera _adsCamera;
    [SerializeField] private Transform _cameraTarget;

    [SerializeField] private float _lookDampening = 0.08f;

    private Player_Controls _playerControls;
    private bool _mouseCaptured = true;

    private float _yawVelocity;

    private PlayerAttack _playerAttack;
    private CinemachineOrbitalFollow _shoulderOrbit;

    void Awake()
    {
        _playerControls = new Player_Controls();
    }

    void OnEnable()
    {
        _playerControls.Player.DebugReleaseMouse.performed += OnToggleMouse;

        _playerControls.Player.Enable();        
    }

    void OnDisable()
    {
        _playerControls.Player.DebugReleaseMouse.performed -= OnToggleMouse;

        _playerControls.Player.Disable();    
    }


    void Start()
    {
        _playerAttack = GetComponent<PlayerAttack>();
        _shoulderOrbit = _overShouldCamera.GetCinemachineComponent(CinemachineCore.Stage.Body) as CinemachineOrbitalFollow;
        _adsCamera.Target.TrackingTarget = _cameraTarget;

        // Hack for now to hide cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        RotatePlayer();

        // Cinemachine has the "Recenter" checkbox ticked now, which auto recenters the camera
        // but we want to cancel that while we're actively rotating so we're not fighting it
        if (_shoulderOrbit != null && _shoulderOrbit.HorizontalAxis.Recentering.Enabled
            && (_playerAttack.IsADSActive() || _playerControls.Player.Movement.IsPressed()))
        {
            _shoulderOrbit.HorizontalAxis.CancelRecentering();
        }
    }

    private void LateUpdate()
    {
        // Keep the ADS rig aligned with the shoulder view before Cinemachine evaluates the blend.
        _cameraTarget.rotation = _overShouldCamera.transform.rotation;
    }

    private void RotatePlayer()
    {
        if (!_mouseCaptured)
        {
            return;
        }

        if (_playerAttack.IsADSActive())
        {
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, _overShouldCamera.transform.eulerAngles.y, ref _yawVelocity, _lookDampening);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }

    private void OnToggleMouse(InputAction.CallbackContext context)
    {
        _mouseCaptured = !_mouseCaptured;
        if (_mouseCaptured)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void OnCameraADSEnter()
    {
        _adsCamera.Priority = 20;
    }

    public void OnCameraADSExit()
    {
        _adsCamera.Priority = 5;
    }

}

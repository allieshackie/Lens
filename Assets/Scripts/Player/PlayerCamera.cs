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

    private float _currentPitch;
    private float _yawVelocity;
    private float _pitchVelocity;

    private PlayerAttack _playerAttack;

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
        _currentPitch = Mathf.DeltaAngle(0f, _overShouldCamera.transform.eulerAngles.x);
        _playerAttack = GetComponent<PlayerAttack>();
        _adsCamera.Target.TrackingTarget = _cameraTarget;

        // Hack for now to hide cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        RotatePlayer();
    }

    private void LateUpdate()
    {
        // Rotate the camera target so that the ads cam transition doesn't jitter when we rotate the player to 
        // face the look direction
        _cameraTarget.rotation = Quaternion.Euler(_currentPitch, _overShouldCamera.transform.eulerAngles.y, 0f);
    }

    private void RotatePlayer()
    {
        if (!_mouseCaptured)
        {
            return;
        }

        float targetPitch = _overShouldCamera.transform.eulerAngles.x;
        _currentPitch = Mathf.SmoothDampAngle(_currentPitch, targetPitch, ref _pitchVelocity, _lookDampening);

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

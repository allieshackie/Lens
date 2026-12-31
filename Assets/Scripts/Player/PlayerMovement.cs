using System.Collections;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 5.0f;
    [SerializeField] private float _sprintSpeed = 5.0f;
    [SerializeField] private float _adsSpeed = 3.0f;
    [SerializeField] private float _gravity = -9.81f;
    [SerializeField] private Transform _cameraTransform;

    // Visuals
    [SerializeField] private Animator _animator;

    private CharacterController _controller;
    private Vector2 _moveVector;
    private Vector3 _playerVelocity;
    private Player_Controls _playerControls;
    private PlayerAttack _playerAttack;


    // Testing, do not touch.
    private Coroutine _RotatePlayer_coroutine = null;

    private bool _isSprinting = false;

    void Awake()
    {
        _playerControls = new Player_Controls();
    }

    void OnEnable()
    {
        _playerControls.Player.Movement.performed += OnMove;
        _playerControls.Player.Movement.canceled += OnMove;

        _playerControls.Player.Sprint.performed += OnSprint;
        _playerControls.Player.Sprint.canceled += OnSprintCancelled;

        _playerControls.Player.Enable();        
    }

    void OnDisable()
    {
        _playerControls.Player.Movement.performed -= OnMove;
        _playerControls.Player.Movement.canceled -= OnMove;

        _playerControls.Player.Sprint.performed -= OnSprint;
        _playerControls.Player.Sprint.canceled -= OnSprintCancelled;

        _playerControls.Player.Disable();    
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        _moveVector = context.action.ReadValue<Vector2>();
    }

    private void OnSprint(InputAction.CallbackContext context)
    {
        _isSprinting = true;
    }

    private void OnSprintCancelled(InputAction.CallbackContext context) 
    {
        _isSprinting = false;
    }

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        _playerAttack = GetComponent<PlayerAttack>();

        // Hack for now to hide cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        MovePlayer();
        RotatePlayer();
    }

    private void MovePlayer()
    {
        Quaternion cameraYaw = Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f);
        Vector3 move = cameraYaw * new Vector3(_moveVector.x, 0f, _moveVector.y);
        _playerVelocity.y += _gravity * Time.deltaTime;
        if (_controller.isGrounded)
        {
            _playerVelocity.y = -0.2f;
        }

        // TODO: Add lerping when going from _moveSpeed, to _sprintSpeed.
        float speed = _playerAttack.IsADSActive() ? _adsSpeed : _isSprinting ? _sprintSpeed : _moveSpeed ;
        _controller.Move((move * speed + _playerVelocity) * Time.deltaTime);

        Vector3 velocity = _controller.velocity;
        float animVelocity = Mathf.Clamp(new Vector2(velocity.x, velocity.z).magnitude, 0f, speed);
        _animator.SetFloat("Velocity", animVelocity);
    }

    private void RotatePlayer()
    {
        if (!_playerAttack.IsADSActive())
        {
            Quaternion cameraYaw = Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f);
            Vector3 moveDir = cameraYaw * new Vector3(_moveVector.x, 0f, _moveVector.y);
            moveDir.y = 0;
            if (moveDir != Vector3.zero) 
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), Time.deltaTime * 6.5f);
            }
           /* if (_RotatePlayer_coroutine == null)
            {
                _RotatePlayer_coroutine = StartCoroutine(SlerpRotation(move));
            }
            else
            {
                StopCoroutine(_RotatePlayer_coroutine);
                _RotatePlayer_coroutine = StartCoroutine(SlerpRotation(move));
            }
           */
        }
    }

    private IEnumerator SlerpRotation(Vector2 moveDir)
    {
        float time = 0;

        while (time < 0.15f)
        {
            //move
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), time * 5f);
            time += Time.deltaTime;
            yield return null;
        }
    }
}

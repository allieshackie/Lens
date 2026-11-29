using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 5.0f;
    [SerializeField] private float _sprintSpeed = 5.0f;
    [SerializeField] private float _adsSpeed = 3.0f;
    [SerializeField] private float _gravity = -9.81f;

    // Visuals
    [SerializeField] private Animator _animator;

    private CharacterController _controller;
    private Vector2 _moveVector;
    private Vector3 _playerVelocity;
    private Player_Controls _playerControls;
    private PlayerAttack _playerAttack;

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
    }

    private void MovePlayer()
    {
        Vector3 move = transform.right * _moveVector.x + transform.forward * _moveVector.y;
        _playerVelocity.y += _gravity * Time.deltaTime;
        if (_controller.isGrounded)
        {
            _playerVelocity.y = -0.2f;
        }

        // TODO: Add lerping when going from _moveSpeed, to _sprintSpeed.
        float speed = _playerAttack.IsADSActive() ? _adsSpeed : _isSprinting ? _sprintSpeed : _moveSpeed ;
        _controller.Move((move * speed + _playerVelocity) * Time.deltaTime);

        if (!_playerAttack.IsADSActive())
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), Time.deltaTime * 2f);
        }

        Vector3 velocity = _controller.velocity;
        float animVelocity = Mathf.Clamp(new Vector2(velocity.x, velocity.z).magnitude, 0f, speed);
        _animator.SetFloat("Velocity", animVelocity);
    }
}

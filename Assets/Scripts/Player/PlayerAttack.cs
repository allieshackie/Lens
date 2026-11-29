using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
     [SerializeField] private Camera _camera;
    [SerializeField] private Transform _gunTransform;
    [SerializeField] private float _maxShootRange = 100f;
    [SerializeField] private float _gunDamage = 1f;
    [SerializeField] private Transform _aimTarget;

    [SerializeField] private ParticleSystem _bulletCasing;
    [SerializeField] private Light _muzzleFlash;
    [SerializeField] private Rig _aimRig;

     [SerializeField] private Animator _animator;

    private Player_Controls _playerControls;
    private bool _adsActive = false;
    private Reticle _reticle;
    private PlayerCamera _playerCamera;

    void Awake()
    {
        _playerControls = new Player_Controls();
    }

    void OnEnable()
    {
        _playerControls.Player.Attack.performed += OnShoot;
        _playerControls.Player.RClick.performed += OnADSEnter;
        _playerControls.Player.RClick.canceled += OnADSExit;

        _playerControls.Player.Enable();   
    }

    void OnDisable()
    {
        _playerControls.Player.Attack.performed -= OnShoot;
        _playerControls.Player.RClick.performed -= OnADSEnter;
        _playerControls.Player.RClick.canceled -= OnADSExit;

        _playerControls.Player.Disable();    
    }

    void Start()
    {
        _reticle = FindAnyObjectByType<Reticle>();
        _playerCamera = GetComponent<PlayerCamera>();
    }

    private void OnShoot(InputAction.CallbackContext context)
    {
        if (!_adsActive)
        {
            return;
        }
        Ray cameraRay = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(cameraRay, out RaycastHit cameraHit, _maxShootRange))
        {
            Enemy enemy = cameraHit.collider.GetComponent<Enemy>();
            if (enemy)
            {
                Debug.Log("Enemy hit");
                enemy.TakeHit(); // TODO: Should change on hit to take in gun dmg
            }

            Debug.DrawLine(_gunTransform.position, cameraHit.point, Color.red, 1.5f);
        }
        else
        {
            Debug.DrawLine(_gunTransform.position, cameraRay.GetPoint(_maxShootRange), Color.yellow, 1.5f);
        }

        _animator.SetTrigger("Shoot");
        _bulletCasing.Emit(1);
        StartCoroutine(FlashSequence());
    }

    private void OnADSEnter(InputAction.CallbackContext context)
    {

        _adsActive = true;
        _animator.SetBool("IsAiming", true);
        _aimRig.weight = 1;

        _reticle.SetADS(true);
        _playerCamera.OnCameraADSEnter();
    }

    private void OnADSExit(InputAction.CallbackContext context)
    {
        _adsActive = false;
        _animator.SetBool("IsAiming", false);
        _aimRig.weight = 0;

        _reticle.SetADS(false);
        _playerCamera.OnCameraADSExit();
    }

    public bool IsADSActive()
    {
        return _adsActive;
    }

    private IEnumerator FlashSequence()
    {
        _muzzleFlash.enabled = true;
        yield return new WaitForSeconds(0.125f);
        _muzzleFlash.enabled = false;

    }
}

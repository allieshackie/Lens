using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
     [SerializeField] private Camera _camera;
    [SerializeField] private Transform _gunTransform;
    [SerializeField] private float _maxShootRange = 100f;
    [SerializeField] private Transform _aimTarget;

    [SerializeField] private ParticleSystem _bulletCasing;
    [SerializeField] private Light _muzzleFlash;
    [SerializeField] private Rig _aimRig;

    [SerializeField] private Animator _animator;

    [SerializeField] private int _startingAmmo = 12;
    [SerializeField] private int _maxAmmo = 100;
    [SerializeField] private int _clipSize = 6;
    [SerializeField] private float _reloadTime = 1f;
 
    private Player_Controls _playerControls;
    private bool _adsActive = false;
    private Reticle _reticle;
    private PlayerCamera _playerCamera;
    private int _currentClip = 0;
    private int _currentAmmo = 0;

    private bool _reloading = false;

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
        _currentAmmo = Math.Clamp(_startingAmmo, 0, _maxAmmo);

        StartCoroutine(Reload(true));
    }

    private void OnShoot(InputAction.CallbackContext context)
    {
        if (!_adsActive || _reloading || _currentClip == 0)
        {
            return;
        }

        _animator.SetTrigger("Shoot"); // triggers shoot animation
    }

    // callback triggered from the animation event
    public void OnPlayerShoot()
    {
        OnShoot();
    }

    // shooting logic
    private void OnShoot() {
        Ray cameraRay = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(cameraRay, out RaycastHit cameraHit, _maxShootRange))
        {
            Enemy enemy = cameraHit.collider.GetComponentInParent<Enemy>();
            if (enemy)
            {
                enemy.TakeHit(cameraHit.collider);
            }

            Debug.DrawLine(_gunTransform.position, cameraHit.point, Color.red, 1.5f);
        }
        else
        {
            Debug.DrawLine(_gunTransform.position, cameraRay.GetPoint(_maxShootRange), Color.yellow, 1.5f);
        }

        _bulletCasing.Emit(1);
        StartCoroutine(FlashSequence());

        _currentClip -= 1;
        _reticle.SetDebugText($"Clip: {_currentClip}");

        if (_currentClip == 0)
        {
            StartCoroutine(Reload());
        }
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

    private IEnumerator Reload(bool firstReload = false)
    {
        _reloading = true;
        _reticle.SetDebugText($"Reloading");
        int reloadedAmmo = _clipSize - _currentClip;
        if (reloadedAmmo > _currentAmmo)
        {
            // if the amount to reload is more than the current total we have
            reloadedAmmo = _currentAmmo;
        }
        _currentAmmo -= reloadedAmmo;
        _currentClip = reloadedAmmo;

        if (!firstReload)
        {
            yield return new WaitForSeconds(_reloadTime);
        }
        else
        {
            yield return new WaitForSeconds(0);
        }

        _reticle.SetDebugText($"Clip: {_currentClip}");
        _reloading = false;
    }
    
    public bool AddAmmo(int amount)
    {
        if (_currentAmmo >= _maxAmmo)
        {
            return false;
        }

        // if the pickup will give you too much ammo, only pickup the amount until you hit max
        _currentAmmo += Mathf.Min(amount, _maxAmmo - _currentAmmo);
        return true;
    }
}

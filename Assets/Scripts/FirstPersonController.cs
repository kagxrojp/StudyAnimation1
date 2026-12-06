using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class FirstPersonController : MonoBehaviour
{
    [SerializeField] private float _speed = 5f;
    [SerializeField] private float _jumpSpeed = 6f;
    [SerializeField] private float _gravity = -20f;
    [SerializeField] private float _mouseSensitivity = 0.1f;
    [SerializeField] private float _maxLookAngle = 80f;  // насколько можно поднять или опустить взгляд
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _crouchHeight = 1.3f;
    [SerializeField] private float _crouchSpeed = 2f;
    [SerializeField] private float _cameraDistance = 3.2f;

    private const float GroundedVelocity = -2f;  // небольшая скорость вниз, чтобы персонаж плотно стоял на полу
    private const float MovingThreshold = 0.1f;
    private const float CameraRadius = 0.19f;
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Grounded = Animator.StringToHash("Grounded");
    private static readonly int Crouch = Animator.StringToHash("Crouch");
    private static readonly int Jump = Animator.StringToHash("Jump");
    private static readonly int Dance = Animator.StringToHash("Dance");

    private CharacterController _controller;
    private InputAction _moveAction;
    private InputAction _lookAction;
    private InputAction _jumpAction;
    private InputAction _crouchAction;
    private InputAction _danceAction;
    private InputAction _switchViewAction;
    private Renderer[] _characterRenderers;
    private readonly RaycastHit[] _cameraHits = new RaycastHit[16];
    private readonly Collider[] _ceilingHits = new Collider[8];
    private float _standingHeight;
    private float _standingEyeHeight;
    private float _eyeHeight;
    private Vector3 _standingCenter;
    private Quaternion _facing;
    private Quaternion _targetFacing;
    private float _speedMultiplier = 1f;
    private float _danceRequestedUntil = float.NegativeInfinity;
    private bool _crouched;
    private bool _firstPerson;
    private float _verticalVelocity;
    private float _pitch = 12f;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _standingHeight = _controller.height;
        _standingCenter = _controller.center;
        _standingEyeHeight = _cameraTransform.localPosition.y;
        _facing = _targetFacing = transform.rotation;
        _characterRenderers = _animator.GetComponentsInChildren<Renderer>();
        PositionCamera(true);
    }

    private void Start()
    {
        _moveAction = InputSystem.actions.FindAction("Move");
        _lookAction = InputSystem.actions.FindAction("Look");
        _jumpAction = InputSystem.actions.FindAction("Jump");
        _crouchAction = InputSystem.actions.FindAction("Crouch");
        _danceAction = InputSystem.actions.FindAction("Dance");
        _switchViewAction = InputSystem.actions.FindAction("SwitchView");

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        Vector2 look = _lookAction.ReadValue<Vector2>() * _mouseSensitivity;
        transform.Rotate(0, look.x, 0);
        _pitch = Mathf.Clamp(_pitch - look.y, -_maxLookAngle, _maxLookAngle);
        if (_switchViewAction.WasPressedThisFrame())
        {
            _firstPerson = !_firstPerson;
        }

        UpdateCrouch();
        Vector2 input = Vector2.ClampMagnitude(_moveAction.ReadValue<Vector2>(), 1f);
        Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;
        float moveAmount = input.magnitude;
        Vector3 velocity = moveDirection * (_crouched ? _crouchSpeed : _speed) * _speedMultiplier;

        if (_controller.isGrounded)
        {
            _verticalVelocity = GroundedVelocity;
            if (!_crouched && _jumpAction.WasPressedThisFrame())
            {
                _verticalVelocity = _jumpSpeed;
                _animator.SetTrigger(Jump);
            }
        }

        if (_firstPerson || moveAmount >= MovingThreshold)
        {
            _targetFacing = Quaternion.LookRotation(_firstPerson ? transform.forward : moveDirection);
        }
        _facing = Quaternion.RotateTowards(_facing, _targetFacing, 900f * Time.deltaTime);
        _animator.transform.rotation = _facing;

        _verticalVelocity += _gravity * Time.deltaTime;
        velocity.y = _verticalVelocity;
        _controller.Move(velocity * Time.deltaTime);
        _animator.SetFloat(Speed, moveAmount);
        _animator.SetBool(Grounded, _controller.isGrounded);
        _animator.SetBool(Crouch, _crouched);
        UpdateDance(moveAmount);

        if (transform.position.y < -15f)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private void LateUpdate()
    {
        PositionCamera(false);
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        _speedMultiplier = multiplier;
    }

    private void UpdateDance(float moveAmount)
    {
        if (_crouched || moveAmount >= MovingThreshold)
        {
            _danceRequestedUntil = float.NegativeInfinity;
            return;
        }

        if (_danceAction.WasPressedThisFrame())
        {
            _danceRequestedUntil = Time.time + 0.2f;
        }
        if (Time.time > _danceRequestedUntil || !_controller.isGrounded)
        {
            return;
        }

        _danceRequestedUntil = float.NegativeInfinity;
        if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Dance
            || _animator.GetNextAnimatorStateInfo(0).shortNameHash == Dance)
        {
            return;
        }

        _animator.SetTrigger(Dance);
        if (!_firstPerson)
        {
            _targetFacing = Quaternion.LookRotation(-transform.forward);
        }
    }

    private void UpdateCrouch()
    {
        bool requested = _crouchAction.IsPressed();
        if (requested == _crouched || (!requested && !CanStand()))
        {
            return;
        }

        _crouched = requested;
        float height = requested ? _crouchHeight : _standingHeight;
        _controller.height = height;
        _controller.center = _standingCenter + Vector3.up * (height - _standingHeight) * 0.5f;
    }

    private bool CanStand()
    {
        float radius = _controller.radius - _controller.skinWidth;
        Vector3 crouchTop = transform.TransformPoint(_controller.center
            + Vector3.up * (_controller.height * 0.5f - _controller.radius));
        Vector3 standingTop = transform.TransformPoint(_standingCenter
            + Vector3.up * (_standingHeight * 0.5f - _controller.radius));
        int count = Physics.OverlapCapsuleNonAlloc(crouchTop, standingTop, radius, _ceilingHits,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (_ceilingHits[i] != _controller)
            {
                return false;
            }
        }
        return true;
    }

    private void PositionCamera(bool immediately)
    {
        Quaternion look = transform.rotation * Quaternion.Euler(_pitch, 0f, 0f);
        float targetHeight = _standingEyeHeight + _controller.height - _standingHeight;
        _eyeHeight = immediately ? targetHeight : Mathf.MoveTowards(_eyeHeight, targetHeight, 5f * Time.deltaTime);
        Vector3 pivot = transform.position + Vector3.up * _eyeHeight;
        float distance = 0f;
        if (!_firstPerson)
        {
            Vector3 behind = look * Vector3.back;
            distance = _cameraDistance;
            int count = Physics.SphereCastNonAlloc(pivot, CameraRadius, behind, _cameraHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_cameraHits[i].collider != _controller)
                {
                    distance = Mathf.Min(distance, Mathf.Max(0f, _cameraHits[i].distance - 0.06f));
                }
            }
            pivot += behind * distance;
        }

        _cameraTransform.SetPositionAndRotation(pivot, look);
        foreach (var renderer in _characterRenderers)
        {
            renderer.forceRenderingOff = distance < 0.7f;
        }
    }
}

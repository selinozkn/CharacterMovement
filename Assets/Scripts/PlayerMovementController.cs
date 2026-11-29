using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovementController : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private CharacterController _controller; // CharacterController referansı
    [SerializeField] private Joystick _joystick;             // Joystick referansı
    [SerializeField] private Animator _animator;             // Animator referansı
    [SerializeField] private Camera _movementCamera;         // Sadece YÖN hesabı için okunur, asla hareket ettirilmez. Boşsa Camera.main kullanılır.

    [Header("Hareket")]
    [SerializeField] private float _walkSpeed = 4f;          // Yürüme hızı
    [SerializeField] private float _sprintSpeed = 7f;        // Koşma hızı
    [SerializeField] private float _turnSpeed = 10f;         // Karakterin dönüş yumuşaklığı (büyük = daha hızlı döner)
    [SerializeField] private float _jumpHeight = 1f;       // Zıplama yüksekliği
    [SerializeField] private float _gravity = -9.81f;        // Yerçekimi

    [Header("Zemin Kontrolü")]
    [SerializeField] private Transform _groundCheck;         // Boş obje; script ayaklara otomatik yerleştirir
    [SerializeField] private float _groundDistance = 0.25f;  // Kontrol küresinin yarıçapı
    [SerializeField] private LayerMask _groundMask;          // Zemin layer'ı

    [Header("Otomatik Ayar")]
    [Tooltip("Açıkken oyun başında modelin boyu ölçülür; kapsül ve başlangıç yüksekliği buna göre ayarlanır.")]
    [SerializeField] private bool _autoFitToModel = true;

    private Vector2 _moveInput;
    private Vector3 _verticalVelocity;
    private bool _isGrounded;
    private bool _isReady;

    private void Reset()
    {
        _controller = GetComponent<CharacterController>();
        _animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        if (_controller == null) _controller = GetComponent<CharacterController>();
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        if (_movementCamera == null) _movementCamera = Camera.main;

        _isReady = !_autoFitToModel;
    }

    private IEnumerator Start()
    {
        if (!_autoFitToModel) yield break;

        // İlk kare çizilsin ki animasyon uygulanmış olsun ve model sınırları doğru gelsin
        yield return new WaitForEndOfFrame();
        FitControllerToModel();
        _isReady = true;
    }

    // Modelin gerçek boyunu ölçer, kapsülü ona uydurur ve karakteri zemine oturtur.
    private void FitControllerToModel()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        float pivotY = transform.position.y;
        float bottom = bounds.min.y - pivotY; // Ayakların pivot'a göre konumu (genelde negatif)
        float top = bounds.max.y - pivotY;
        float height = top - bottom;
        float radius = Mathf.Clamp(height * 0.2f, 0.1f, 0.4f);

        _controller.enabled = false;

        _controller.height = height;
        _controller.radius = radius;
        _controller.center = new Vector3(0f, (top + bottom) * 0.5f, 0f);

        // Altındaki zemini bul ve kapsülün alt ucunu zemine oturt
        Vector3 origin = transform.position + Vector3.up * 10f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 100f, _groundMask, QueryTriggerInteraction.Ignore))
        {
            Vector3 pos = transform.position;
            pos.y = hit.point.y - bottom + _controller.skinWidth;
            transform.position = pos;
        }

        // Zemin kontrol noktası ayakların hizasına
        if (_groundCheck != null)
        {
            _groundCheck.position = new Vector3(transform.position.x, transform.position.y + bottom, transform.position.z);
        }

        _verticalVelocity = Vector3.zero;
        _controller.enabled = true;
    }

    private void Update()
    {
        if (!_isReady) return;

        HandleGroundCheck();
        ReadJoystickInput();

        Vector3 moveDirection = GetCameraRelativeDirection();

        RotateTowardsMovement(moveDirection);
        Move(moveDirection);
        UpdateAnimations();
    }

    private void ReadJoystickInput()
    {
        if (_joystick == null) return;
        _moveInput.x = _joystick.Horizontal;
        _moveInput.y = _joystick.Vertical;
    }

    private void HandleGroundCheck()
    {
        Vector3 checkPosition = _groundCheck != null ? _groundCheck.position : transform.position;
        _isGrounded = Physics.CheckSphere(checkPosition, _groundDistance, _groundMask, QueryTriggerInteraction.Ignore);

        if (_isGrounded && _verticalVelocity.y < 0f)
        {
            _verticalVelocity.y = -2f; // Zemine yapışık tutar
        }
    }

    // Joystick girdisini kameranın baktığı yöne göre dünya yönüne çevirir.
    // Kamera sabit durur ve karakteri takip etmez; sadece yönü okunur.
    private Vector3 GetCameraRelativeDirection()
    {
        Vector3 input = new Vector3(_moveInput.x, 0f, _moveInput.y);
        if (input.sqrMagnitude < 0.0001f) return Vector3.zero;

        Vector3 camForward = Vector3.forward;
        Vector3 camRight = Vector3.right;

        if (_movementCamera != null)
        {
            camForward = _movementCamera.transform.forward;
            camRight = _movementCamera.transform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();
        }

        Vector3 dir = camRight * input.x + camForward * input.z;
        return Vector3.ClampMagnitude(dir, 1f);
    }

    // Karakteri joystick'i çevirdiğin yöne döndürür.
    private void RotateTowardsMovement(Vector3 moveDirection)
    {
        if (moveDirection.sqrMagnitude < 0.01f) return; // Joystick bırakıldıysa dönme

        Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _turnSpeed * Time.deltaTime);
    }

    // Yatay hareket + yerçekimi tek bir Move çağrısında uygulanır.
    private void Move(Vector3 moveDirection)
    {
        bool isSprinting = _moveInput.magnitude > 0.85f;
        float currentSpeed = isSprinting ? _sprintSpeed : _walkSpeed;

        _verticalVelocity.y += _gravity * Time.deltaTime;

        Vector3 velocity = moveDirection * currentSpeed + _verticalVelocity;
        _controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateAnimations()
    {
        if (_animator == null) return;

        float targetSpeed = _isGrounded ? Mathf.Clamp01(_moveInput.magnitude) : 0f;
        _animator.SetFloat("speed", targetSpeed, 0.1f, Time.deltaTime);
        _animator.SetBool("isJumping", !_isGrounded);
    }

    public void Jump()
    {
        if (!_isGrounded) return;

        _verticalVelocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
        if (_animator != null) _animator.SetBool("isJumping", true);
    }
}
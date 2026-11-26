using System.Xml.Serialization;
using UnityEngine;


[RequireComponent(typeof(CharacterController))] //Yanlışlıkla yazılmış class ismi olursa düzeltilir
public class PlayerMovementController : MonoBehaviour
{
    [SerializeField] private CharacterController _controller; //CharacterController referansı
    [SerializeField] private Joystick _joystick; //Joystick referansı
    [SerializeField] private Animator _animator; //Animator referansı

    [SerializeField] private float _walkSpeed = 4f; //Yürüme hızı
    [SerializeField] private float _sprintSpeed = 7f; //Koşma hızı
    [SerializeField] private float _jumpHeight = 1.5f; //Zıplama yüksekliği
    [SerializeField] private float _gravity = -9.81f; //Yerçekimi kuvveti

    [SerializeField] private Transform _groundCheck; //Zemin kontrolü için Transform referansı
    [SerializeField] private float _groundDistance = 0.25f; //Karakterin tabanından zemine olan mesafe
    [SerializeField] private LayerMask _groundMask; //Zemin LayerMask'ı

    private Vector2 _moveInput; //Joystick input değerlerini tutacak vektör
    private Vector3 _verticalVelocity; //Karakterin düşey hızını tutacak vektör
    private bool _isGrounded; //Karakterin zeminde olup olmadığını kontrol edecek boolean

    private void Reset()
    {
        _controller = GetComponent<CharacterController>(); //CharacterController referansını otomatik olarak alır, yani bu script eklendiğinde CharacterController componentini otomatik olarak bulur.
        _animator = GetComponentInChildren<Animator>(); //Animator referansını otomatik olarak alır, yani bu script eklendiğinde Animator componentini otomatik olarak bulur.
    }

    private void Awake()
    {
        if (_controller == null) //CharacterController referansı null ise, yani inspector'da atanmadıysa
        {
            _controller = GetComponent<CharacterController>(); //GetComponent ile otomatik olarak alır
        }
        if(_animator == null) //Animator referansı null ise, yani inspector'da atanmadıysa
        {
            _animator = GetComponentInChildren<Animator>(); //GetComponentInChildren ile otomatik olarak alır
        }
    }

    private void Update()
    {
        HandleGroundCheck();

        ReadJoystickInput();

        HandleHorizontalMovement();

        HandleGravity();

        UpdateAnimations();
    }

    private void ReadJoystickInput()
    {
        if (_joystick != null) //Joystick referansı null değilse
        {
            _moveInput.x = _joystick.Horizontal; //Joystick'ın yatay input değerini _moveInput.x'e atar
            _moveInput.y = _joystick.Vertical; //Joystick'ın dikey input değerini _moveInput.y'e atar
        }
    }

    private void HandleGroundCheck()
    {
        Vector3 checkPosition = _groundCheck != null ? _groundCheck.position : transform.position; //_groundCheck referansı null değilse, checkPosition'ı _groundCheck.position olarak ayarlar. Eğer _groundCheck null ise, checkPosition'ı karakterin kendi pozisyonu olarak ayarlar.

        _isGrounded = Physics.CheckSphere(checkPosition, _groundDistance, _groundMask); //CheckSphere ile karakterin tabanından zemine olan mesafeyi kontrol eder ve _isGrounded boolean'ını günceller. checkposition: kontrol edilecek nokta, _groundDistance: kontrol edilecek yarıçap, _groundMask: hangi layer'lar ile kontrol edileceği
        if (_isGrounded && _verticalVelocity.y < 0) //Karakter zemindeyse ve düşey hızı negatifse, yani karakter düşüyorsa
        {
            _verticalVelocity.y = -2f; //Düşey hızı sıfırlar ve karakterin zemine yapışmasını sağlar, rampa gibi eğimli yüzeylerde karakterin havada gibi görünmesini engeller.
        }
    }

    private void HandleHorizontalMovement()
    {
        Vector3 moveDirection = (transform.right * _moveInput.x + transform.forward * _moveInput.y); //Karakterin sağ ve ileri yönlerini kullanarak hareket yönünü hesaplar. transform.right: karakterin sağ yönü, transform.forward: karakterin ileri yönü, _moveInput.x: joystick'ın yatay input değeri, _moveInput.y: joystick'ın dikey input değeri

        bool isSprinting = _moveInput.magnitude > 0.85f; //Joystick input değerinin büyüklüğü 0.85'ten büyükse, karakter sprint yapıyor demektir. _moveInput.magnitude: joystick input vektörünün büyüklüğü

        float currentSpeed = isSprinting ? _sprintSpeed : _walkSpeed; //Eğer karakter sprint yapıyorsa, currentSpeed'i _sprintSpeed olarak ayarlar. Yapmıyorsa, currentSpeed'i _walkSpeed olarak ayarlar.

        _controller.Move(moveDirection * (currentSpeed * Time.deltaTime)); //CharacterController.Move ile karakteri hareket ettirir. moveDirection: hareket yönü, currentSpeed: hareket hızı, Time.deltaTime: frame süresi
    }

    private void HandleGravity()
    {
        _verticalVelocity.y += _gravity * Time.deltaTime; //Düşey hızı günceller. _gravity: yerçekimi kuvveti, Time.deltaTime: frame süresi
        _controller.Move(_verticalVelocity * Time.deltaTime); //CharacterController.Move ile karakterin düşey hareketini uygular. _verticalVelocity: düşey hız vektörü, Time.deltaTime: frame süresi
    }

    private void UpdateAnimations()
    {
        if (_animator == null) return; //Animator componenti yoksa bu fonksiyonu çalıştırma

        float targetSpeed = _isGrounded ? Mathf.Clamp01(_moveInput.magnitude) : 0f; //Karakter zemindeyse, targetSpeed'i joystick input büyüklüğüne göre ayarla, eğer değilse targetSpeed'i 0 yap. Mathf.Clamp01: 0 ile 1 arasında bir değer döndürür, yani joystick input büyüklüğü 1'i geçemez.

        _animator.SetFloat("speed", targetSpeed, 0.1f, Time.deltaTime); //Animator'da speed parametresini targetSpeed'e ayarlar, 0.1f: smoothTime, Time.deltaTime: frame süresi
        _animator.SetBool("isJumping", !_isGrounded); //Animator'da isJumping parametresini karakterin zeminde olup olmamasına göre ayarlar. Eğer karakter zemindeyse, isJumping false olur, eğer değilse true olur.
    }

    public void Jump()
    {
        if (_isGrounded) //Karakter zemindeyse
        {
            _verticalVelocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity); //Zıplama yüksekliği (_jumpHeight) ve yerçekimi kuvvetini ( gravity) kullanarak karakterin zıplamasını sağlar. Mathf.Sqrt: karekök hesaplar
            if(_animator != null)
            {
                _animator.SetBool("isJumping", true); //Animator'da isJumping parametresini true yapar, böylece zıplama animasyonu oynatılır
            }
        }

    }

}

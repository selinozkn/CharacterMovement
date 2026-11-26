using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class TouchCameraController : MonoBehaviour
{
    [SerializeField] private Transform _playerBody; //Player Transform referansı
    [SerializeField] private Transform _cameraBody; //Kamera Transform referansı
    [SerializeField] private float _touchSensitivity = 0.15f; //Touch input hassasiyeti

    [SerializeField] private float _upperLookLimit = 80f; //Yukarı bakma limiti
    [SerializeField] private float _lowerLookLimit = -80f; //Aşağı bakma limiti

    private float _cameraVerticalRotation = 0f; //Kameranın dikey rotasyonu
    private int _cameraFingerId = -1; //Kamerayı kontrol eden parmağın ID'si, -1 ise hiçbir parmak kontrol etmiyor demektir

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable(); //Enhanced Touch desteğini etkinleştirir, bu sayede dokunmatik ekran inputlarını kullanabiliriz
    }
    private void OnDisable()
    {
        EnhancedTouchSupport.Disable(); //Enhanced Touch desteğini devre dışı bırakır, bu sayede dokunmatik ekran inputlarını kullanamayız
    }

    private void Update()
    {
        if (Touchscreen.current != null) //Dokunmatik ekran mevcut ise
        {
            HandleTouchScreenLook();
        }

#if UNITY_EDITOR
        HandleMouseLook();
#endif
    }

    private void HandleTouchScreenLook()
    {
        var acticaTouches = Touch.activeTouches; //Aktif dokunmatik ekran inputlarını alır

        if (acticaTouches.Count == 0) //Eğer parmak ekrana basmıyorsa
        {
            _cameraFingerId = -1; //Parmağın ID'sini -1 yapar
            return;
        }

        foreach (var touch in acticaTouches) //Ekrana basan parmakları tek tek kontrol eder
        {
            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began) //Ekrana dokunulduysa
            {
                if (touch.screenPosition.x > (Screen.width / 2) && !EventSystem.current.IsPointerOverGameObject(touch.touchId)) //Eğer parmak ekranın sağ yarısında ise ve UI elementlerinin üzerinde değilse
                {
                    if (_cameraFingerId == -1) //Eğer kamerayı kontrol eden parmak yoksa
                    {
                        _cameraFingerId = touch.touchId; //Kamerayı kontrol eden parmağın ID'sini dokunmatik ekran inputunun ID'si ile değiştir
                    }
                }
            }
            else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved) //Ekrana dokunulduktan sonra parmak hareket ettiyse
            {
                if (touch.touchId == _cameraFingerId) //Kamerayı kontrol eden parmak ile dokunmatik ekran inputunun ID'si aynı ise
                {
                    RotateView(touch.delta.x, touch.delta.y); //Parmağın hareketini kullanarak kamerayı döndür, touch.delta: parmağın hareket miktarı

                }
            }
            else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended) //Ekrana dokunma bırakıldıysa
            {
                if (touch.touchId == _cameraFingerId) //Kamerayı kontrol eden parmak ile dokunmatik ekran inputunun ID'si aynı ise
                {
                    _cameraFingerId = -1; //Parmağın ID'sini -1 yap
                }
            }

        }
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null) return; //Eğer mouse mevcut değilse, fonksiyondan çık

        if (Mouse.current.leftButton.isPressed && !EventSystem.current.IsPointerOverGameObject()) //Eğer mouse'un sol tuşuna basılı ise ve UI elementlerinin üzerinde değilse
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue(); //Mouse'un hareket miktarını al
            RotateView(mouseDelta.x, mouseDelta.y); //Mouse'un hareketini kullanarak kamerayı döndür
        }
        else if (Mouse.current.rightButton.isPressed && !EventSystem.current.IsPointerOverGameObject()) //Eğer mouse'un sağ tuşuna basılı ise ve UI elementlerinin üzerinde değilse
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue(); //Mouse'un hareket miktarını al
            RotateView(mouseDelta.x, mouseDelta.y); //Mouse'un hareketini kullanarak kamerayı döndür
        }
    }

    private void RotateView(float deltaX, float deltaY)
    {
        if (_playerBody != null) //Player varsa
        {
            _playerBody.Rotate(Vector3.up * (deltaX * _touchSensitivity)); //Player'ı yatay eksende döndür, deltaX: parmağın yatay hareket miktarı, _touchSensitivity: touch input hassasiyeti
        }

        _cameraVerticalRotation -= deltaY * _touchSensitivity; //Kamerayı dikey eksende döndür

        _cameraVerticalRotation = Mathf.Clamp(_cameraVerticalRotation, _lowerLookLimit, _upperLookLimit); //Kameranın dikey rotasyonunu alt ve üst limitler arasında sınırla

        if (_cameraBody != null) //Kamera varsa
        {
            _cameraBody.localRotation = Quaternion.Euler(_cameraVerticalRotation, 0f, 0f); //Kamerayı dikey eksende döndür, Quaternion.Euler: Euler açılarını kullanarak rotasyon oluşturur
        }
    }

}

using UnityEngine;
using UnityEngine.InputSystem;

// 관람객이 화면을 누르면 빛이 퍼지고 음이 울린다. 작물은 굴러가고, 빈 땅에는 꽃이 핀다.
// 운영자 키:
//   Ctrl을 누른 채 작물을 클릭: 그 작물 삭제
//   Delete 키: 가장 최근에 나온 작물 삭제
//   F1: 상태 표시와 마우스 커서 켜고 끄기
public class FarmInput : MonoBehaviour
{
    public FarmServer server;
    public GameObject rippleEffect; // 누른 곳에 퍼지는 빛
    public GameObject bloomEffect;  // 빈 땅에 피는 꽃과 튀는 흙
    public AudioSource sound;
    public AudioClip[] chimes; // 왼쪽부터 오른쪽으로 낮은 음에서 높은 음
    public float chimeVolume = 0.5f;

    Camera mainCamera;
    bool showStatus;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint flags);
#endif

    void Awake()
    {
        mainCamera = Camera.main;
    }

    void Start()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        SetThreadExecutionState(0x80000000 | 0x00000002); // 전시 중에 모니터가 꺼지지 않게 (ES_CONTINUOUS | ES_DISPLAY_REQUIRED)
#endif
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool deleting = keyboard != null && keyboard.ctrlKey.isPressed;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Press(Mouse.current.position.ReadValue(), deleting);
        }
        // 전시용 터치 화면에서는 여러 명이 동시에 누를 수 있다.
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.wasPressedThisFrame)
                {
                    Press(touch.position.ReadValue(), deleting);
                }
            }
        }

        if (keyboard != null && keyboard.deleteKey.wasPressedThisFrame)
        {
            server.DeleteNewest();
        }
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
        {
            showStatus = !showStatus;
        }
        Cursor.visible = showStatus || Application.isEditor;
    }

    public void Press(Vector2 screenPoint, bool deleting)
    {
        // 에디터의 다른 창이나 옆 모니터를 눌러도 마우스 입력은 들어온다.
        if (!mainCamera.pixelRect.Contains(screenPoint))
        {
            return;
        }
        Ray ray = mainCamera.ScreenPointToRay(screenPoint);
        bool touched = Physics.Raycast(ray, out RaycastHit hit, 100f); // 작물이나 밭
        Crop crop = touched ? CropAt(hit.point) : null;
        if (deleting)
        {
            if (crop != null)
            {
                server.Delete(crop.id);
            }
            return;
        }

        // 어디를 눌러도 같은 크기로 맨 앞에 보이게 카메라에서 같은 거리에 띄운다.
        Destroy(Instantiate(rippleEffect, ray.GetPoint(6f), mainCamera.transform.rotation), 3f);
        float x = mainCamera.ScreenToViewportPoint(screenPoint).x;
        sound.panStereo = (x - 0.5f) * 1.4f;
        sound.PlayOneShot(chimes[Mathf.Clamp((int)(x * chimes.Length), 0, chimes.Length - 1)], chimeVolume);

        if (crop != null)
        {
            crop.Push(hit.point);
        }
        else if (touched && hit.point.z < Field.Back + 0.8f)
        {
            Destroy(Instantiate(bloomEffect, hit.point, Quaternion.identity), 8f);
        }
    }

    // 손가락은 마우스보다 부정확해서, 작물 바로 옆을 눌러도 그 작물로 본다.
    static Crop CropAt(Vector3 point)
    {
        Crop nearest = null;
        foreach (var near in Physics.OverlapSphere(point, 0.15f))
        {
            Crop crop = near.GetComponentInParent<Crop>();
            if (crop != null && (nearest == null || Vector3.Distance(crop.transform.position, point) < Vector3.Distance(nearest.transform.position, point)))
            {
                nearest = crop;
            }
        }
        return nearest;
    }

    void OnGUI()
    {
        if (!showStatus)
        {
            return;
        }
        var style = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.UpperLeft, padding = new RectOffset(16, 16, 12, 12) };
        string text = server.StatusText() + "\n\nCtrl+클릭 그 작물 삭제   Delete 최근 작물 삭제   F1 닫기";
        GUI.Box(new Rect(20f, 20f, 820f, 250f), text, style);
    }
}

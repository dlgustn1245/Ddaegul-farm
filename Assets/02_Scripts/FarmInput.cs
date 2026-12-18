using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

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

    void Press(Vector2 screenPoint, bool deleting)
    {
        Vector2 point = mainCamera.ScreenToWorldPoint(screenPoint);
        Crop crop = server.CropAt(point);
        if (deleting)
        {
            if (crop != null)
            {
                server.Delete(crop.id);
            }
            return;
        }

        Destroy(Instantiate(rippleEffect, point, Quaternion.identity), 3f);
        int note = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(Crop.Left, Crop.Right, point.x) * chimes.Length), 0, chimes.Length - 1);
        sound.panStereo = point.x / Crop.Right * 0.7f;
        sound.PlayOneShot(chimes[note], chimeVolume);

        if (crop != null)
        {
            crop.Push(point);
        }
        else if (point.y < Crop.Back && point.y > Crop.Front - 0.8f)
        {
            // 꽃도 작물처럼 앞쪽일수록 크고 앞에 그린다.
            GameObject bloom = Instantiate(bloomEffect, point, Quaternion.identity);
            bloom.transform.localScale = Vector3.one * Crop.SizeAt(point.y);
            bloom.GetComponent<SortingGroup>().sortingOrder = Mathf.RoundToInt(-point.y * 100f);
            Destroy(bloom, 8f);
        }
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

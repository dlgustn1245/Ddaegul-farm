using UnityEngine;
using UnityEngine.InputSystem;

// 관람객이 작물을 누르면 굴러간다. 운영자는 키보드로 그림을 지운다.
//   Ctrl을 누른 채 작물을 클릭: 그 작물 삭제
//   Delete 키: 가장 최근에 나온 작물 삭제
public class FarmInput : MonoBehaviour
{
    public FarmServer server;

    Camera mainCamera;

    void Awake()
    {
        mainCamera = Camera.main;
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
    }

    void Press(Vector2 screenPoint, bool deleting)
    {
        Vector2 point = mainCamera.ScreenToWorldPoint(screenPoint);
        Crop crop = server.CropAt(point);
        if (crop == null)
        {
            return;
        }
        if (deleting)
        {
            server.Delete(crop.id);
        }
        else
        {
            crop.Push(point);
        }
    }
}

using UnityEngine;

// 구름이 오른쪽으로 천천히 흘러가고, 화면 밖으로 나가면 왼쪽 끝에서 다시 들어온다.
public class Cloud : MonoBehaviour
{
    public float speed = 0.2f;

    SpriteRenderer spriteRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        Camera view = Camera.main;
        float edge = view.orthographicSize * view.aspect; // 화면 비율이 바뀌어도 가장자리를 맞춘다
        float half = spriteRenderer.bounds.extents.x;

        Vector3 position = transform.position;
        position.x += speed * Time.deltaTime;
        if (position.x - half > edge)
        {
            position.x = -edge - half;
        }
        transform.position = position;
    }
}

using UnityEngine;

// 구름이 오른쪽으로 천천히 흘러가고, 화면 밖으로 나가면 왼쪽 끝에서 다시 들어온다.
public class Cloud : MonoBehaviour
{
    public float speed = 0.2f;
    public float edge = 23f; // 구름이 있는 거리에서 화면 밖이 되는 x

    void Update()
    {
        Vector3 position = transform.position;
        position.x += speed * Time.deltaTime;
        if (position.x > edge)
        {
            position.x = -edge;
        }
        transform.position = position;
    }
}
